namespace PetCareHub.Api.Auth;

public class JwtSettings
{
    public const string SectionName = "JwtSettings";

    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "PetCareHub.Api";
    public string Audience { get; set; } = "PetCareHub.Client";
    public int ExpirationMinutes { get; set; } = 480;
}
