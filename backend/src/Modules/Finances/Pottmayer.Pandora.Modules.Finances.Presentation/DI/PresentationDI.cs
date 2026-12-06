using Microsoft.Extensions.DependencyInjection;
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
        builder.WithTools<AccountTools>().WithTools<CardTools>().WithTools<StatementTools>()
            .WithTools<TransactionTools>().WithTools<PendingTransactionTools>().WithTools<RecurrenceTools>()
            .WithTools<CategoryTools>().WithTools<TagTools>().WithTools<AnalyticsTools>()
            .WithTools<InvestmentTools>().WithTools<AttachmentTools>().WithTools<ImportTools>();
}
