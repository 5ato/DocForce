namespace DocForce.Application.DTOs.Community;

public record CommunitySearchListItem(
    Guid Id,
    string Name,
    Guid OwnerId,
    int MembersCount);

public record CommunityCreateRequest(
    string Name);

public record CommunityChangeRequest(
    string Name);

public record CommunityDTO(
    Guid Id,
    string Name,
    Guid OwnerId);
