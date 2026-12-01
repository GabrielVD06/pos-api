using Microsoft.AspNetCore.Authorization;
using Pos.Application.Authorization;

namespace Pos.Api.Authorization;

/// <summary>Catalog products (configure) or payments checkout (sell/redeem context).</summary>
public sealed class RequireTiqueterasAccessAttribute : AuthorizeAttribute
{
    public RequireTiqueterasAccessAttribute()
    {
        Policy = FeatureAuthorizationPolicies.TiqueterasAccess;
    }
}
