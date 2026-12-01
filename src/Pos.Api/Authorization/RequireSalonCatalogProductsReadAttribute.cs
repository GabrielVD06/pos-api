using Microsoft.AspNetCore.Authorization;
using Pos.Application.Authorization;

namespace Pos.Api.Authorization;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class RequireSalonCatalogProductsReadAttribute : AuthorizeAttribute
{
    public RequireSalonCatalogProductsReadAttribute()
    {
        Policy = FeatureAuthorizationPolicies.SalonCatalogProductsRead;
    }
}
