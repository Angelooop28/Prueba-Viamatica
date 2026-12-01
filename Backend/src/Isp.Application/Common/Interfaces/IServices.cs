using Isp.Domain.Entities;

namespace Isp.Application.Common.Interfaces;

public interface ICurrentUserService
{
    int UserId { get; }
    string Username { get; }
    string Role { get; }
    bool IsInRole(string role);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

/// <summary>Cifrado AES-256 de datos personales con índice ciego (hash) para búsquedas exactas.</summary>
public interface IFieldEncryptor
{
    string Encrypt(string plainText);
    string Decrypt(string cipherText);
    string ComputeHash(string value);
}

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateToken(User user, string roleName);
}

/// <summary>Resuelve fechas de negocio en la zona horaria configurada de la empresa.</summary>
public interface IBusinessClock
{
    DateOnly Today { get; }
    (DateTime StartUtc, DateTime EndUtc) GetUtcRange(DateOnly from, DateOnly to);
}

public interface IAuditLogger
{
    void Created(string entity, object id, object? data = null);
    void Updated(string entity, object id, object? data = null);
    void Deleted(string entity, object id);
}

public interface ISecurityLogger
{
    void LoginSucceeded(string username);
    void LoginFailed(string username, string reason);
    void Logout(string username);
    void PasswordRecovered(string username);
    void Warning(string message, params object[] args);
}

public interface ISpreadsheetService
{
    IReadOnlyList<SpreadsheetRow> Read(Stream stream, string fileName);
    byte[] BuildTemplate(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> sampleRows);
}

public sealed record SpreadsheetRow(int RowNumber, IReadOnlyDictionary<string, string> Values)
{
    public string Get(params string[] columns)
    {
        foreach (var column in columns)
        {
            var normalized = NormalizeHeaderKey(column);
            if (Values.TryGetValue(normalized, out var value) && !string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return string.Empty;
    }

    // Strips underscores, hyphens, spaces, and diacritics so snake_case, camelCase, PascalCase, and Spanish headers map seamlessly.
    public static string NormalizeHeaderKey(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var decomposed = raw.Trim().Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(char.ToLowerInvariant(ch));
            }
        }

        return sb.ToString();
    }
}
