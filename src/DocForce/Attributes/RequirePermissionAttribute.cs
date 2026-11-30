using DocForce.API.PolicyProviders;
using Microsoft.AspNetCore.Authorization;

namespace DocForce.API.Attributes;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public class RequirePermissionAttribute : AuthorizeAttribute
{
    public string PermissionName { get; set; }

    public RequirePermissionAttribute(string permissionName)
    {
        PermissionName = permissionName;
        Policy = PermissionPolicyProvider.Prefix + permissionName;
    }
}
