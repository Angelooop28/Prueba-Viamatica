using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Isp.Application.Common.Interfaces;
using Isp.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Isp.Infrastructure.Security;

public sealed class JweTokenService : ITokenService
{
    private readonly SecuritySettings _settings;
    private readonly SigningCredentials _signingCredentials;
    private readonly EncryptingCredentials _encryptingCredentials;

    public JweTokenService(IOptions<SecuritySettings> options)
    {
        _settings = options.Value;
        var signingKey = new SymmetricSecurityKey(AesFieldEncryptor.DeriveKey256(_settings.SigningKey));
        var encryptionKey = new SymmetricSecurityKey(AesFieldEncryptor.DeriveKey512(_settings.EncryptionKey));

        _signingCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        // Direct JWE encryption with AES-256-CBC-HMAC-SHA512 (64-byte key = 32-byte AES-256 + 32-byte HMAC) protects claims from Base64 inspection.
        _encryptingCredentials = new EncryptingCredentials(
            encryptionKey,
            JwtConstants.DirectKeyUseAlg,
            SecurityAlgorithms.Aes256CbcHmacSha512);
    }

    public (string Token, DateTime ExpiresAt) CreateToken(User user, string roleName)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(_settings.ExpirationMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, roleName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            Subject = new ClaimsIdentity(claims),
            NotBefore = now,
            IssuedAt = now,
            Expires = expires,
            SigningCredentials = _signingCredentials,
            EncryptingCredentials = _encryptingCredentials
        };

        var handler = new JwtSecurityTokenHandler();
        var token = handler.CreateEncodedJwt(descriptor);
        return (token, expires);
    }
}
