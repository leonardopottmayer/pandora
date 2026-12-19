namespace Pottmayer.Pandora.Modules.Channels.Abstractions;

/// <summary>
/// How a module reports a long process (an import read by AI) to the user: one notification in the bell
/// that changes in place, pushed live to the open tabs, and the end also on email/Telegram per the user's
/// preferences for <c>category</c>. Texts are templates of the Channels catalog, rendered in the user's
/// language; each key needs an <c>app</c> variant, and the end's key email/Telegram ones too.
/// </summary>
/// <remarks>
/// Called in-process, after the module's own work is saved, so a step reaches the screen at once. The
/// module owns the process: when it stops without an end (a restart), the module calls <see cref="FinishAsync"/>.
/// </remarks>
public interface IProcessNotifier
{
    /// <summary>Creates the process's notification (or starts it over), running and unread.</summary>
    /// <param name="processKey">Unique per user, e.g. <c>career.import:{id}</c>.</param>
    /// <param name="link">A path inside the app, e.g. <c>/carreira/caixa?import={id}</c>.</param>
    /// <param name="steps">How many steps the process has, when it knows.</param>
    Task StartAsync(
        Guid userId, string category, string processKey, string templateKey, IReadOnlyDictionary<string, string> payload,
        string? link = null, int? steps = null, CancellationToken ct = default);

    /// <summary>Replaces the latest step. Nothing is sent outside the app.</summary>
    Task StepAsync(
        Guid userId, string processKey, string templateKey, IReadOnlyDictionary<string, string> payload,
        int? step = null, CancellationToken ct = default);

    /// <summary>
    /// Ends the process, marks it unread, and sends the same template to email/Telegram with
    /// <c>{{link}}</c> as an absolute URL. A process never started is ignored.
    /// </summary>
    Task FinishAsync(
        Guid userId, string processKey, bool succeeded, string templateKey, IReadOnlyDictionary<string, string> payload,
        string? link = null, CancellationToken ct = default);
}
