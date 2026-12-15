using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Identity.Presentation.Requests;

public sealed record FinishPasskeyRegistrationRequest(string CeremonyId, JsonElement Response, string Name);
