using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Identity.Presentation.Requests;

public sealed record PasskeySignInRequest(string CeremonyId, JsonElement Response);
