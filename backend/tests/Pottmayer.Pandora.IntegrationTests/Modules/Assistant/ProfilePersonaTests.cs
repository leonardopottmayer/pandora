using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Assistant.Application.Commands.SaveProfile;
using Pottmayer.Pandora.Modules.Assistant.Application.Queries.GetProfile;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Assistant;

/// <summary>The persona and sharing columns of ast001 round-trip; a profile saved without them gets the factory values.</summary>
[Collection("Integration")]
public sealed class ProfilePersonaTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private readonly Guid _userId = Guid.NewGuid();

    public Task InitializeAsync() => factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task The_persona_is_saved_and_read_back()
    {
        await SaveAsync(new SaveProfileInput(_userId, "gemini", null, "m", true, null, "balanced"));
        var factoryPersona = await GetAsync();

        await SaveAsync(new SaveProfileInput(_userId, "gemini", null, "m", true, null, "balanced",
            AssistantName: "Jarvis", PersonaStyle: "butler", HumorLevel: 3, PersonaNotes: "me chama de chefe",
            ShareAgenda: true, ShareNotes: true, PersonaGender: "masculine", SpeechRegister: "casual", PersonaAge: 30,
            SlangNotes: "mó = muito", ExplainSlang: true));
        var custom = await GetAsync();

        Assert.Equal(("Pandora", "plain", 1, (string?)null),
            (factoryPersona.AssistantName, factoryPersona.PersonaStyle, factoryPersona.HumorLevel, factoryPersona.PersonaNotes));
        Assert.Equal(("Jarvis", "butler", 3, "me chama de chefe"),
            (custom.AssistantName, custom.PersonaStyle, custom.HumorLevel, custom.PersonaNotes));
        Assert.Equal((false, false, false), (factoryPersona.ShareAgenda, factoryPersona.ShareFinances, factoryPersona.ShareNotes));
        Assert.Equal((true, false, true), (custom.ShareAgenda, custom.ShareFinances, custom.ShareNotes));
        Assert.Equal(("feminine", "standard"), (factoryPersona.PersonaGender, factoryPersona.SpeechRegister));
        Assert.Equal(("masculine", "casual", 30, "mó = muito", true),
            (custom.PersonaGender, custom.SpeechRegister, custom.PersonaAge, custom.SlangNotes, custom.ExplainSlang));
    }

    private async Task SaveAsync(SaveProfileInput input)
    {
        using var scope = factory.Services.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new SaveProfileCommand(input), CancellationToken.None);
        Assert.True(result.IsSuccess);
    }

    private async Task<Pottmayer.Pandora.Modules.Assistant.Application.Dtos.AssistantProfileDto> GetAsync()
    {
        using var scope = factory.Services.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<ISender>()
            .Send(new GetProfileQuery(new GetProfileInput(_userId)), CancellationToken.None);
        return result.Value!;
    }
}
