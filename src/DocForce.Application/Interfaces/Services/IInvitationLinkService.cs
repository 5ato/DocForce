namespace DocForce.Application.Interfaces.Services;

public interface IInvitationLinkService
{
    string CreateToken(Guid invitationId);
    bool TryParse(string token, out Guid invitationId);
}
