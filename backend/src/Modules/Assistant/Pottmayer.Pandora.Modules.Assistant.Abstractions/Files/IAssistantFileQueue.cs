namespace Pottmayer.Pandora.Modules.Assistant.Abstractions.Files;

/// <summary>
/// A module's queue for files the user shares with the assistant bot (a bank receipt, a boleto): the file
/// is parked there, unassigned, and the user files it under one of the module's items later, in the app.
/// The caption picks the queue by one of its <see cref="Keywords"/>. The assistant's model never sees the
/// file; a module may read it with the user's AI provider when the user turned that on (Finances receipts).
/// </summary>
public interface IAssistantFileQueue
{
    /// <summary>The queue's name in the replies (e.g. <c>Finances</c>).</summary>
    string Name { get; }

    /// <summary>
    /// Caption words that send a file here, lowercase and without accents (<c>financeiro</c>,
    /// <c>comprovante</c>). The first few are shown as examples when a caption matches no queue.
    /// </summary>
    IReadOnlyList<string> Keywords { get; }

    /// <summary>Parks the file, or says why the module refused it or what it read from it.</summary>
    Task<EnqueueResult> EnqueueAsync(SharedFile file, CancellationToken ct = default);
}
