using DocForce.API.Authorization;
using DocForce.API.PolicyProviders;
using Microsoft.AspNetCore.Authorization;

namespace DocForce.API.Attributes;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public class RequirePermissionAttribute : AuthorizeAttribute
{
    public string PermissionName { get; set; }

    public RequirePermissionAttribute(string permissionName, ResourceScope scope)
    {
        PermissionName = permissionName;
        Policy = $"{PermissionPolicyProvider.Prefix}{scope}:{permissionName}";
    }
}
