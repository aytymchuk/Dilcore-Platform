using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace Dilcore.WebApi.IntegrationTests.Infrastructure;

internal static class TestSigningKeys
{
    public static RsaSecurityKey Unknown { get; } = CreateKey("unknown-test-key");

    public static RsaSecurityKey Clerk { get; } = CreateKey("clerk-test-key");

    private static RsaSecurityKey CreateKey(string keyId)
    {
        var rsa = RSA.Create(2048);
        return new RsaSecurityKey(rsa) { KeyId = keyId };
    }
}