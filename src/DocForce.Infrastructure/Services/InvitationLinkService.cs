using DocForce.Application.Interfaces.Services;
using DocForce.Infrastructure.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Security.Cryptography;
using System.Text;

namespace DocForce.Infrastructure.Services;

public class InvitationLinkService(IOptions<InvitationOption> options) : IInvitationLinkService
{
    private readonly byte[] _key = Encoding.UTF8.GetBytes(options.Value.SecretKey);

    public string CreateToken(Guid invitationId)
    {
        var id = invitationId.ToByteArray();
        var sig = HMACSHA256.HashData(_key, id);
        return Base64UrlEncoder.Encode(id) + "." + Base64UrlEncoder.Encode(sig);
    }

    public bool TryParse(string token, out Guid invitationId)
    {
        invitationId = default;
        var parts = token.Split('.');
        if (parts.Length != 2) return false;
        try
        {
            var id = Base64UrlEncoder.DecodeBytes(parts[0]);
            var sig = Base64UrlEncoder.DecodeBytes(parts[1]);

            if (id.Length != 16) 
                return false;

            if (!CryptographicOperations.FixedTimeEquals(sig, HMACSHA256.HashData(_key, id))) 
                return false;

            invitationId = new Guid(id);
            return true;
        }
        catch (FormatException) 
        { 
            return false;
        }
    }
}
