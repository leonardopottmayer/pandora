using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.AbortImportFile;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CloseStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RetryImportFile;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetImportFile;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetImportFiles;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetImportRows;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetInvestmentsSummary;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Mcp;

/// <summary>The user's bank file imports (OFX, CSV), as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class ImportTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "finances_list_imports", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the imported files, newest first.")]
    [RequiresPermission(FinancesPermissions.Imports.Read)]
    public async Task<IReadOnlyList<ImportFileDto>> ListAsync(int skip = 0, int take = 20, CancellationToken ct = default) =>
        (await sender.Send(new GetImportFilesQuery(new GetImportFilesInput(UserId, new ImportFileFilter(skip, take))), ct)).Unwrap();

    [McpServerTool(Name = "finances_get_import", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("One imported file and its status.")]
    [RequiresPermission(FinancesPermissions.Imports.Read)]
    public async Task<ImportFileDto> GetAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetImportFileQuery(new GetImportFileInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_list_import_rows", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The rows read from an imported file and what became of each.")]
    [RequiresPermission(FinancesPermissions.Imports.Read)]
    public async Task<IReadOnlyList<ImportRowDto>> ListRowsAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetImportRowsQuery(new GetImportRowsInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_abort_import", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Stops an import that is still being processed.")]
    [RequiresPermission(FinancesPermissions.Imports.Run)]
    public async Task<bool> AbortAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new AbortImportFileCommand(new AbortImportFileInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_retry_import", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Processes a failed import again.")]
    [RequiresPermission(FinancesPermissions.Imports.Run)]
    public async Task<bool> RetryAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new RetryImportFileCommand(new RetryImportFileInput(UserId, id)), ct)).Unwrap();
}
