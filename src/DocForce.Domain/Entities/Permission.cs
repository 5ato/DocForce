using DocForce.Domain.Common;
using DocForce.Domain.Errors.Domain;
using DocForce.Share;

namespace DocForce.Domain.Entities;

public class Permission : BaseAuditableEntity
{
    public static readonly Guid DocumentCreateId = Guid.Parse("01a22cdc-2610-74e3-8729-e50117d30d62");
    public const string DocumentCreate = "document.create";

    public static readonly Guid DocumentDeleteId = Guid.Parse("01a22cdc-e9d8-70e8-a8ef-6b1e6aee92c1");
    public const string DocumentDelete = "document.delete";

    public static readonly Guid DocumentUpdateId = Guid.Parse("01a22cdc-b3f5-7023-8746-d680de36ae06");
    public const string DocumentUpdate = "document.update";

    public static readonly Guid DocumentReadId = Guid.Parse("01a22cdc-cc85-7601-ba0b-0faa76a80b09");
    public const string DocumentRead = "document.read";

    public static readonly Guid GroupManageId = Guid.Parse("01a22db8-7f7c-706a-a57e-739515df5f76");
    public const string GroupManage = "group.manage";

    public static readonly IReadOnlyList<string> DefaultPermissions = [
        DocumentCreate, DocumentDelete, DocumentUpdate, DocumentRead, GroupManage];

    public static readonly IReadOnlyList<Guid> DefaultPermissionIds = [
        DocumentCreateId, DocumentDeleteId, DocumentUpdateId, DocumentReadId, GroupManageId];

    public string Name { get; } = string.Empty;

    public IList<PermissionRole> PermissionRoles { get; } = [];

    private Permission() { }

    private Permission(string name)
    {
        Id = Guid.CreateVersion7();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        Name = name;
    }

    private Permission(Guid id, DateTime createdAt, DateTime updatedAt, string name)
    {
        Id = id;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
        Name = name;
    }

    public static Result<Permission> Create(string name)
    {
        if (string.IsNullOrEmpty(name))
            return Result.Failure<Permission>(PermissionError.NameRequired());

        if (name.Length > Constants.PermissionNameMaxLength)
            return Result.Failure<Permission>(PermissionError.NameTooLong(Constants.PermissionNameMaxLength));

        return new Permission(name);
    }

    public static IList<Permission> SeedPermissions()
    {
        var now = new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc);
        return [
            new Permission(DocumentCreateId, now, now, DocumentCreate),
            new Permission(DocumentUpdateId, now, now, DocumentUpdate),
            new Permission(DocumentReadId, now, now, DocumentRead),
            new Permission(DocumentDeleteId, now, now, DocumentDelete),
            new Permission(GroupManageId, now, now, GroupManage),
        ];
    }
}
