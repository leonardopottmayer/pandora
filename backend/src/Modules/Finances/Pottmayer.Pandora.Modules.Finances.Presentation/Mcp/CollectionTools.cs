using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.AddCollectionTransactions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateCollection;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.DeleteCollection;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RemoveCollectionTransactions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SetTransactionCollections;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateCollection;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCollection;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCollections;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetTransactionCollections;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Mcp;

/// <summary>The user's collections of transactions, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class CollectionTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "finances_list_collections", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the collections (boxes of transactions, such as a trip) with what each one spent and earned per currency.")]
    [RequiresPermission(FinancesPermissions.Collections.Read)]
    public async Task<IReadOnlyList<CollectionDto>> ListAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetCollectionsQuery(new GetCollectionsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_get_collection", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("One collection with its totals per currency and the spending by category. Its transactions: finances_list_transactions with collections.")]
    [RequiresPermission(FinancesPermissions.Collections.Read)]
    public async Task<CollectionDto> GetAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetCollectionQuery(new GetCollectionInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_create_collection", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates an empty collection.")]
    [RequiresPermission(FinancesPermissions.Collections.Create)]
    public async Task<CollectionDto> CreateAsync(string name, string? color = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateCollectionCommand(new CreateCollectionInput(UserId, name, color)), ct)).Unwrap();

    [McpServerTool(Name = "finances_update_collection", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames or recolors a collection.")]
    [RequiresPermission(FinancesPermissions.Collections.Update)]
    public async Task<CollectionDto> UpdateAsync(Guid id, string name, string? color = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateCollectionCommand(new UpdateCollectionInput(UserId, id, name, color)), ct)).Unwrap();

    [McpServerTool(Name = "finances_delete_collection", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a collection. Its transactions stay in the ledger.")]
    [RequiresPermission(FinancesPermissions.Collections.Delete)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteCollectionCommand(new DeleteCollectionInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_add_collection_transactions", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Puts transactions in a collection and returns how many were new to it. Each installment of a purchase is its own transaction.")]
    [RequiresPermission(FinancesPermissions.Collections.Assign)]
    public async Task<int> AddTransactionsAsync(Guid id, IReadOnlyList<Guid> transactionIds, CancellationToken ct = default) =>
        (await sender.Send(new AddCollectionTransactionsCommand(new AddCollectionTransactionsInput(UserId, id, transactionIds)), ct)).Unwrap();

    [McpServerTool(Name = "finances_remove_collection_transactions", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Takes transactions out of a collection; they stay in the ledger.")]
    [RequiresPermission(FinancesPermissions.Collections.Assign)]
    public async Task<int> RemoveTransactionsAsync(Guid id, IReadOnlyList<Guid> transactionIds, CancellationToken ct = default) =>
        (await sender.Send(new RemoveCollectionTransactionsCommand(new RemoveCollectionTransactionsInput(UserId, id, transactionIds)), ct)).Unwrap();

    [McpServerTool(Name = "finances_get_transaction_collections", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The ids of the collections one transaction is in.")]
    [RequiresPermission(FinancesPermissions.Collections.Read)]
    public async Task<IReadOnlyList<Guid>> GetForTransactionAsync(Guid transactionId, CancellationToken ct = default) =>
        (await sender.Send(new GetTransactionCollectionsQuery(new GetTransactionCollectionsInput(UserId, transactionId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_set_transaction_collections", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces the collections one transaction is in with exactly these.")]
    [RequiresPermission(FinancesPermissions.Collections.Assign)]
    public async Task<IReadOnlyList<Guid>> SetForTransactionAsync(Guid transactionId, IReadOnlyList<Guid> collectionIds, CancellationToken ct = default) =>
        (await sender.Send(new SetTransactionCollectionsCommand(new SetTransactionCollectionsInput(UserId, transactionId, collectionIds)), ct)).Unwrap();
}
