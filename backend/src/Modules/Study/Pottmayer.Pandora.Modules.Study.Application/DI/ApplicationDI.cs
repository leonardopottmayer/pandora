using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Cards;
using Pottmayer.Pandora.Modules.Study.Domain.Scheduling;
using Pottmayer.Tars.Core.Mediator.DI;
using Pottmayer.Tars.FeatureFlags.DI;
using Pottmayer.Tars.Security.Authorization.DI;

namespace Pottmayer.Pandora.Modules.Study.Application.DI;

public static class ApplicationDI
{
    public static IServiceCollection AddStudyApplication(this IServiceCollection services)
    {
        // The extension points (spec §4): one registration per method, kind and grader, found by key.
        services.AddSingleton<IReviewScheduler, FsrsScheduler>();
        services.AddSingleton<ICardKind, BasicCardKind>();
        services.AddSingleton<ICardKind, MultipleChoiceCardKind>();
        services.AddSingleton<ICardKind, ShortAnswerCardKind>();
        services.AddSingleton<ICardKind, ExplainCardKind>();
        services.AddSingleton<IAnswerGrader, SelfGrader>();
        services.AddSingleton<IAnswerGrader, ExactGrader>();
        // Scoped: the ai grader uses the Assistant per request.
        services.AddScoped<IAnswerGrader, AiGrader>();
        services.AddScoped<StudyCatalog>();
        services.AddScoped<SourceReader>();
        services.AddScoped<CardInputs>();

        services.AddTarsMediator(opts =>
            opts.RegisterHandlersFromAssembly(typeof(ApplicationDI).Assembly));

        // What an administrator can switch off and grant in this module (see the Admin module).
        services.AddTarsFeatureFlagDefinitions(f => f.Add(StudyFeatures.Study));
        services.AddTarsPermissionDefinitions(p => p
            .CheckUsagesIn(typeof(ApplicationDI).Assembly)
            .Module(StudyPermissions.Module, feature: StudyFeatures.Study)
                .Resource(StudyPermissions.Topics.Resource).Crud()
                .Resource(StudyPermissions.Cards.Resource).Crud()
                .Resource(StudyPermissions.Reviews.Resource).Read().Create());

        return services;
    }
}
