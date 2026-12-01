namespace Isp.Infrastructure.Security;

public sealed class SecuritySettings
{
    public const string SectionName = "Security";

    public string Issuer { get; init; } = "Isp.API";
    public string Audience { get; init; } = "Isp.Client";
    public string SigningKey { get; init; } = string.Empty;
    public string EncryptionKey { get; init; } = string.Empty;
    public string FieldEncryptionKey { get; init; } = string.Empty;
    public int ExpirationMinutes { get; init; } = 480;
    public string BusinessTimeZone { get; init; } = "America/Guayaquil";
}
