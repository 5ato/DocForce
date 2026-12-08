using DocForce.Application.DTOs.Common;
using DocForce.Application.DTOs.Invitation;

namespace DocForce.Application.Interfaces.Services;

public interface IReadInvitationService
{
    Task<PagedResult<InvitationDTO>> GetInvitationsInCommunity(Guid communityId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<DetailInvitationDTO?> GetDetailInvitation(Guid id, CancellationToken cancellationToken = default);
}
