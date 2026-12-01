using Microsoft.AspNetCore.Authorization;
using Pos.Application.Authorization;

namespace Pos.Api.Authorization;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class RequireOperationalCashierContextReadAttribute : AuthorizeAttribute
{
    public RequireOperationalCashierContextReadAttribute()
    {
        Policy = FeatureAuthorizationPolicies.OperationalCashierContextRead;
    }
}
