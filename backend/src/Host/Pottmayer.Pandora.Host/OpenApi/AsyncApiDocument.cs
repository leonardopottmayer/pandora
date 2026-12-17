using System.Reflection;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Pottmayer.Tars.Messaging.Abstractions;
using Pottmayer.Tars.Messaging.Broker.AsyncApi;
using Pottmayer.Tars.Messaging.Broker.Formats;

namespace Pottmayer.Pandora.Host.OpenApi;

/// <summary>
/// The AsyncAPI 3.0 document of Pandora's integration events (Tars <see cref="IntegrationEventAsyncApi"/>): every
/// event in the contracts assemblies is sent, and every event some module handles is also received. In-process today
/// (the outbox), the document is the contract a module extracted onto a broker would keep.
/// </summary>
internal static class AsyncApiDocument
{
    public static JsonObject Build(IServiceProvider services)
    {
        var events = OutboxRegistration.ContractAssemblies
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IIntegrationEvent).IsAssignableFrom(t))
            .OrderBy(t => t.FullName)
            .ToList();

        var handled = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => a.GetName().Name?.StartsWith("Pottmayer.Pandora.", StringComparison.Ordinal) == true)
            .SelectMany(Types)
            .SelectMany(t => t.GetInterfaces())
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IIntegrationEventHandler<>))
            .Select(i => i.GetGenericArguments()[0])
            .ToHashSet();

        return IntegrationEventAsyncApi.Document(
            "Pandora",
            typeof(AsyncApiDocument).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0",
            publishes: events,
            consumes: events.Where(handled.Contains),
            services.GetService<IOptions<IntegrationEventFormatConfiguration>>()?.Value);
    }

    private static IEnumerable<Type> Types(Assembly assembly)
    {
        try { return assembly.GetTypes(); }
        catch (ReflectionTypeLoadException e) { return e.Types.OfType<Type>(); }
    }
}
