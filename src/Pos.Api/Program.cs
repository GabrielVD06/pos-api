using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Pos.Api.Middleware;
using Pos.Application;
using Pos.Api.Authorization;
using Pos.Application.Common.Interfaces;
using Pos.Application.Common.Options;
using Pos.Infrastructure;
using Pos.Infrastructure.Identity;
using Pos.Infrastructure.Persistence;
using Pos.Infrastructure.Persistence.Seeding;
using Pos.Api.MobileSync;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSingleton<MobileSaleChannel>();
builder.Services.AddSingleton<IMobileSalePublisher>(sp => sp.GetRequiredService<MobileSaleChannel>());

var jwtSection = builder.Configuration.GetSection(JwtSettings.SectionName);
var jwtSettings = jwtSection.Get<JwtSettings>()
    ?? throw new InvalidOperationException($"Missing configuration section '{JwtSettings.SectionName}'.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings.SigningKey)
            ),
        };
    });

// Secured controllers use [RequireFeature]; public endpoints use [AllowAnonymous].
builder.Services.AddFeatureAuthorization();
builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "POS API",
        Version = "v1",
        Description = "Punto de venta para comercios"
    });

    options.AddSecurityDefinition("bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "JWT Authorization header using the Bearer scheme."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("bearer", document)] = []
    });
});

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
                      ?? ["http://localhost:5173"];
        policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
    });
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddAuthRateLimiting(builder.Configuration);

builder.Services.AddHealthChecks()
    .AddDbContextCheck<ApplicationDbContext>(tags: ["db", "ready"]);

var app = builder.Build();

// Local (local DB) seeds demo data + Swagger; dev/production skip seeding and enforce HTTPS.
var isLocal = app.Environment.IsEnvironment("local");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();

    var permissionLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    await PermissionBootstrap.EnsureAsync(db, permissionLogger, CancellationToken.None);
    await IngredientMovementTypeBootstrap.EnsureAsync(db, permissionLogger, CancellationToken.None);
    await KitchenPrinterBootstrap.EnsureAsync(db, permissionLogger, CancellationToken.None);

    if (isLocal)
    {
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var tenantContext = scope.ServiceProvider.GetRequiredService<ICurrentTenantContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        var productImages = scope.ServiceProvider.GetRequiredService<IProductImageStorage>();
        await DevelopmentDataSeeder.SeedAsync(
            db,
            passwordHasher,
            logger,
            tenantContext,
            app.Environment,
            productImages);

        // New demo tenants created above need role feature grants on this same boot.
        await PermissionBootstrap.EnsureAsync(db, permissionLogger, CancellationToken.None);

        await DevelopmentHistoricalDataSeeder.SeedAsync(db, logger, tenantContext, CancellationToken.None);
    }
}

if (isLocal)
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "POS API v1");
        options.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);
    });
}

if (!isLocal)
{
    app.UseForwardedHeaders();
    app.UseHttpsRedirection();
    app.UseHsts();
}

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();

var productImageOptions = app.Configuration.GetSection(ProductImageOptions.SectionName).Get<ProductImageOptions>()
    ?? new ProductImageOptions();
var productImageRoot = Path.IsPathRooted(productImageOptions.RootPath)
    ? productImageOptions.RootPath
    : Path.Combine(app.Environment.ContentRootPath, productImageOptions.RootPath);
Directory.CreateDirectory(productImageRoot);

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(productImageRoot),
    RequestPath = productImageOptions.PublicBasePath.TrimEnd('/'),
});

app.UseAuthorization();
app.UseWebSockets();
app.Map("/api/mobile-sync/stream", (HttpContext context, MobileSaleChannel channel, ICurrentTenantContext tenant) =>
    channel.AcceptAsync(context, tenant));
app.MapControllers();
app.MapHealthChecks("/health");
app.Run();
