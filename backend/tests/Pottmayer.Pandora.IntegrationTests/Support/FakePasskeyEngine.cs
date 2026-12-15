using System.Text.Json;
using System.Text.Json.Nodes;
using Pottmayer.Tars.Security.Passkeys.Abstractions;

namespace Pottmayer.Pandora.IntegrationTests.Support;

/// <summary>
/// Stands in for the WebAuthn cryptography, which needs a real device (Tars tests it with recorded ceremonies).
/// A "response" is <c>{ rawId, userHandle?, signCount?, refuse? }</c>; the Tars service still applies its own rules
/// (single-use ceremonies, unique credentials, owner, counter) on top.
/// </summary>
internal sealed class FakePasskeyEngine : IPasskeyEngine
{
    public string CreateRegistrationOptions(PasskeyUser user, IReadOnlyList<byte[]> excludeCredentialIds) =>
        new JsonObject
        {
            ["challenge"] = "registration",
            ["user"] = new JsonObject { ["id"] = Base64Url(user.Handle), ["name"] = user.Name },
            ["excludeCredentials"] = new JsonArray([.. excludeCredentialIds.Select(id => (JsonNode)new JsonObject { ["id"] = Base64Url(id) })])
        }.ToJsonString();

    public Task<PasskeyRegistration> VerifyRegistrationAsync(string optionsJson, string responseJson, CancellationToken ct = default)
    {
        var response = Read(responseJson);
        return Task.FromResult(new PasskeyRegistration(
            Bytes(response.GetProperty("rawId")), [1, 2, 3], 0, ["internal", "hybrid"], null, true, true));
    }

    public string CreateSignInOptions() => """{"challenge":"sign-in"}""";

    public Task<PasskeyAssertion> VerifySignInAsync(string optionsJson, string responseJson, StoredPasskey credential, CancellationToken ct = default)
    {
        var response = Read(responseJson);
        var handle = response.TryGetProperty("userHandle", out var h) ? Bytes(h) : credential.UserHandle;
        var count = response.TryGetProperty("signCount", out var c) ? c.GetUInt32() : 0u;
        return Task.FromResult(new PasskeyAssertion(credential.CredentialId, handle, count, true));
    }

    public static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static JsonElement Read(string json)
    {
        var response = JsonDocument.Parse(json).RootElement;
        if (response.TryGetProperty("refuse", out _)) throw new PasskeyVerificationException("Refused by the test.");
        return response;
    }

    private static byte[] Bytes(JsonElement base64Url)
    {
        var s = base64Url.GetString()!.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
    }
}
