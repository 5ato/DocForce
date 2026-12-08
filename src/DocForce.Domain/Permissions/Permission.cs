using DocForce.Domain.Common;
using DocForce.Domain.Communities;
using DocForce.Share;

namespace DocForce.Domain.Permissions;

public class Permission : AggregateRoot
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

    public static readonly Guid MemberManageId = Guid.Parse("01a24725-085d-769c-8c01-8ed62948bda1");
    public const string MemberManage = "member.manage";

    public static readonly Guid ProposalCreateId = Guid.Parse("01a251a9-05dd-7262-92f2-c202f8de2966");
    public const string ProposalCreate = "proposal.create";

    public static readonly Guid ProposalVoteId = Guid.Parse("01a25205-04d6-764e-ac29-9cc88ff2cd6e");
    public const string ProposalVote = "proposal.vote";

    public static readonly IReadOnlyList<string> DefaultPermissions = [
        DocumentCreate, DocumentDelete, DocumentUpdate, DocumentRead, GroupManage, MemberManage, ProposalCreate, ProposalVote];

    public static readonly IReadOnlyList<Guid> DefaultPermissionIds = [
        DocumentCreateId, DocumentDeleteId, DocumentUpdateId, DocumentReadId, GroupManageId, MemberManageId, ProposalCreateId, ProposalVoteId];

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
            new Permission(MemberManageId, now, now, MemberManage),
            new Permission(ProposalCreateId, now, now, ProposalCreate),
            new Permission(ProposalVoteId, now, now, ProposalVote)
        ];
    }
}

