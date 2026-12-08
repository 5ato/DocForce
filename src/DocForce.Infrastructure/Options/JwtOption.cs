namespace DocForce.Infrastructure.Options;

public class JwtOption
{
    public const string Section = "JWT";
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int AccessTokenExpirationMinutes { get; set; }
    public int RefreshTokenExpirationDays { get; set; }
    public int CleanPeriodHours { get; set; }
    public int RevokeThreshold { get; set; }
}
