namespace DocForce.Infrastructure.Options;

public class InvitationOption
{
    public const string Section = "Invitation";
    public string SecretKey { get; set; } = string.Empty;
}
