using System.Security.Cryptography;
using System.Text;
using Isp.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace Isp.Infrastructure.Security;

public sealed class AesFieldEncryptor : IFieldEncryptor
{
    private const int IvSize = 16;
    private readonly byte[] _key;

    public AesFieldEncryptor(IOptions<SecuritySettings> options)
    {
        var raw = options.Value.FieldEncryptionKey;
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new InvalidOperationException("Security:FieldEncryptionKey must be configured.");
        }

        _key = DeriveKey256(raw);
    }

    public string Encrypt(string plainText)
    {
        using var aes = Aes.Create();
        aes.KeySize = 256;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = _key;
        aes.GenerateIV();

        using var encryptor = aes.CreateEncryptor();
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

        var combined = new byte[IvSize + cipherBytes.Length];
        Buffer.BlockCopy(aes.IV, 0, combined, 0, IvSize);
        Buffer.BlockCopy(cipherBytes, 0, combined, IvSize, cipherBytes.Length);
        return Convert.ToBase64String(combined);
    }

    public string Decrypt(string cipherText)
    {
        if (string.IsNullOrEmpty(cipherText))
        {
            return string.Empty;
        }

        var combined = Convert.FromBase64String(cipherText);
        using var aes = Aes.Create();
        aes.KeySize = 256;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = _key;

        var iv = new byte[IvSize];
        Buffer.BlockCopy(combined, 0, iv, 0, IvSize);
        aes.IV = iv;

        using var decryptor = aes.CreateDecryptor();
        var plainBytes = decryptor.TransformFinalBlock(combined, IvSize, combined.Length - IvSize);
        return Encoding.UTF8.GetString(plainBytes);
    }

    // Normalization ensures blind-index lookups match regardless of email casing or whitespace.
    public string ComputeHash(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static byte[] DeriveKey256(string secret) => SHA256.HashData(Encoding.UTF8.GetBytes(secret));

    public static byte[] DeriveKey512(string secret) => SHA512.HashData(Encoding.UTF8.GetBytes(secret));
}
