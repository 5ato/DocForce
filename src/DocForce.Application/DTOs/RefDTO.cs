namespace DocForce.Application.DTOs;

public sealed record UserRefDTO(Guid Id, string Username);

public sealed record RoleRefDTO(Guid Id, string Name);

public sealed record CommunityRefDTO(Guid Id, string Name);

public sealed record DocumentRefDTO(Guid Id, Guid CommunityId, string Slug);

public sealed record VersionRefDTO(Guid Id, int Version);

public sealed record ProposalRefDTO(Guid Id, string Title, string? Description);

public sealed record VoteTallyDTO(int Approved, int Pending, int Rejected);
