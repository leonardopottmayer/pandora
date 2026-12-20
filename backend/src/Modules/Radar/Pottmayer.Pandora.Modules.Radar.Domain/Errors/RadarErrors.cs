using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Errors;

public static class RadarErrors
{
    public static Error NotFound =>
        Error.NotFound("Radar.NotFound", "The radar was not found.");

    public static Error InvalidRadar =>
        Error.Validation("Radar.InvalidRadar", "The name must have 1 to 60 characters and the thresholds, digest time and sizes must be in range.");

    public static Error SourceNotFound =>
        Error.NotFound("Radar.SourceNotFound", "The source was not found.");

    public static Error InvalidSource =>
        Error.Validation("Radar.InvalidSource", "The name, delivery, interval (15 minutes at least) or filters are not valid.");

    public static Error PluginNotFound =>
        Error.Validation("Radar.PluginNotFound", "No plugin can follow this. Pick one, or paste a feed, channel, profile or repository address.");

    public static Error CannotResolve =>
        Error.Validation("Radar.CannotResolve", "Could not find a feed there. Check the address.");

    public static Error AlreadyFollowed =>
        Error.Conflict("Radar.AlreadyFollowed", "This radar already follows this source.");

    public static Error TopicNotFound =>
        Error.NotFound("Radar.TopicNotFound", "The topic was not found.");

    public static Error InvalidTopic =>
        Error.Validation("Radar.InvalidTopic", "The search, language, plugins, delivery or interval (60 minutes at least) are not valid.");

    public static Error ItemNotFound =>
        Error.NotFound("Radar.ItemNotFound", "The item was not found.");

    public static Error InvalidFeedback =>
        Error.Validation("Radar.InvalidFeedback", "The feedback must be up, down or none.");
}
