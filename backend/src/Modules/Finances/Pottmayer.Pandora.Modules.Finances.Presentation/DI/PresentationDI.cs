using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Tars.Ai.Mcp;
using Pottmayer.Pandora.Modules.Finances.Presentation.Controllers;
using Pottmayer.Pandora.Modules.Finances.Presentation.Mcp;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.DI;

public static class PresentationDI
{
    public static IMvcBuilder AddFinancesPresentationPart(this IMvcBuilder builder)
    {
        builder.AddApplicationPart(typeof(AuditController).Assembly);
        return builder;
    }

    /// <summary>The module's MCP tools (docs/architecture/en/mcp-server.md).</summary>
    public static IMcpServerBuilder AddFinancesMcpTools(this IMcpServerBuilder builder) =>
        builder.WithTools<AccountTools>(TarsMcpJson.SerializerOptions).WithTools<CardTools>(TarsMcpJson.SerializerOptions).WithTools<StatementTools>(TarsMcpJson.SerializerOptions)
            .WithTools<TransactionTools>(TarsMcpJson.SerializerOptions).WithTools<PendingTransactionTools>(TarsMcpJson.SerializerOptions).WithTools<RecurrenceTools>(TarsMcpJson.SerializerOptions)
            .WithTools<CategoryTools>(TarsMcpJson.SerializerOptions).WithTools<TagTools>(TarsMcpJson.SerializerOptions).WithTools<CollectionTools>(TarsMcpJson.SerializerOptions).WithTools<AnalyticsTools>(TarsMcpJson.SerializerOptions)
            .WithTools<InvestmentTools>(TarsMcpJson.SerializerOptions).WithTools<AttachmentTools>(TarsMcpJson.SerializerOptions).WithTools<ImportTools>(TarsMcpJson.SerializerOptions)
            .WithTools<PreferenceTools>(TarsMcpJson.SerializerOptions);
}
