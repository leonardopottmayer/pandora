namespace Pottmayer.Pandora.Modules.Channels.Domain.ValueObjects;

/// <summary>Where a process shown in the bell stands. A plain notification has no state.</summary>
public static class AppNotificationState
{
    public const string Running = "running";
    public const string Done = "done";
    public const string Failed = "failed";
}
