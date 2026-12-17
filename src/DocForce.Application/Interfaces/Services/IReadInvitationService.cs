using DocForce.Application.DTOs;

namespace DocForce.Application.Interfaces.Services;

public interface IReadInvitationService
{
    Task<bool> ExistInvitation(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResult<InvitationListItemDTO>> GetInvitationsInCommunity(Guid communityId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<InvitationPreviewDTO?> GetDetailInvitation(Guid id, Guid userId, CancellationToken cancellationToken = default);
}
