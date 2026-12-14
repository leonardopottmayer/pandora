using System.Globalization;
using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Study.Domain.Scheduling;

/// <summary>
/// FSRS-6 (the version Anki ships), from the open-spaced-repetition reference formulas with the default
/// weights and a desired retention of 0.9. No learning steps: "again" brings the card back in 10 minutes,
/// the other ratings move it by whole days. Data keeps stability, difficulty and the last review time.
/// </summary>
public sealed class FsrsScheduler : IReviewScheduler
{
    public const string SchedulerKey = "fsrs";

    /// <summary>FSRS-6 default weights w0..w20.</summary>
    public static readonly double[] DefaultWeights =
    [
        0.212, 1.2931, 2.3065, 8.2956, 6.4133, 0.8334, 3.0194, 0.001, 1.8722, 0.1666, 0.796,
        1.4835, 0.0614, 0.2629, 1.6483, 0.6014, 1.8729, 0.5425, 0.0912, 0.0658, 0.1542,
    ];

    public const double DefaultRetention = 0.9;
    public const int DefaultMaximumInterval = 36500;
    public static readonly TimeSpan RelearnDelay = TimeSpan.FromMinutes(10);

    private const double MinStability = 0.001;

    public string Key => SchedulerKey;

    public JsonObject DefaultParameters => new()
    {
        ["weights"] = new JsonArray([.. DefaultWeights.Select(w => (JsonNode)w)]),
        ["retention"] = DefaultRetention,
        ["maximumInterval"] = DefaultMaximumInterval,
    };

    public ScheduleState Initial(DateTimeOffset now, JsonObject parameters) => new(now, []);

    public ScheduleState Next(ScheduleState current, Rating rating, DateTimeOffset reviewedAt, JsonObject parameters)
    {
        var w = Weights(parameters);
        var retention = parameters["retention"]?.GetValue<double>() ?? DefaultRetention;
        var maximum = parameters["maximumInterval"]?.GetValue<int>() ?? DefaultMaximumInterval;
        var g = (int)rating;

        double stability, difficulty;
        if (current.Data["stability"] is null)
        {
            stability = w[g - 1];
            difficulty = Math.Clamp(InitialDifficulty(w, g), 1, 10);
        }
        else
        {
            var s = current.Data["stability"]!.GetValue<double>();
            var d = current.Data["difficulty"]!.GetValue<double>();
            var last = DateTimeOffset.Parse(current.Data["lastReview"]!.GetValue<string>(), CultureInfo.InvariantCulture);
            var elapsedDays = Math.Max(0, (reviewedAt - last).TotalDays);

            if (elapsedDays < 1)
            {
                // Same-day review: the short-term formula.
                var growth = Math.Exp(w[17] * (g - 3 + w[18])) * Math.Pow(s, -w[19]);
                if (g >= 3) growth = Math.Max(growth, 1);
                stability = s * growth;
            }
            else
            {
                var r = Retrievability(w, elapsedDays, s);
                stability = g == 1 ? ForgetStability(w, d, s, r) : RecallStability(w, d, s, r, g);
            }

            difficulty = NextDifficulty(w, d, g);
        }

        stability = Math.Max(stability, MinStability);

        var dueAt = g == 1
            ? reviewedAt + RelearnDelay
            : reviewedAt.AddDays(Math.Clamp(Math.Round(Interval(w, stability, retention)), 1, maximum));

        return new ScheduleState(dueAt, new JsonObject
        {
            ["stability"] = stability,
            ["difficulty"] = difficulty,
            ["lastReview"] = reviewedAt.ToString("O", CultureInfo.InvariantCulture),
        });
    }

    /// <summary>Days until the recall chance falls to <paramref name="retention"/>.</summary>
    public static double Interval(double[] w, double stability, double retention)
    {
        var decay = -w[20];
        var factor = Math.Pow(0.9, 1 / decay) - 1;
        return stability / factor * (Math.Pow(retention, 1 / decay) - 1);
    }

    public static double Retrievability(double[] w, double elapsedDays, double stability)
    {
        var decay = -w[20];
        var factor = Math.Pow(0.9, 1 / decay) - 1;
        return Math.Pow(1 + factor * elapsedDays / stability, decay);
    }

    private static double InitialDifficulty(double[] w, int g) => w[4] - Math.Exp(w[5] * (g - 1)) + 1;

    private static double NextDifficulty(double[] w, double d, int g)
    {
        var damped = d + -w[6] * (g - 3) * (10 - d) / 9;
        // Mean reversion toward the difficulty of a first "easy".
        return Math.Clamp(w[7] * InitialDifficulty(w, 4) + (1 - w[7]) * damped, 1, 10);
    }

    private static double RecallStability(double[] w, double d, double s, double r, int g) =>
        s * (1 + Math.Exp(w[8]) * (11 - d) * Math.Pow(s, -w[9]) * (Math.Exp(w[10] * (1 - r)) - 1)
               * (g == 2 ? w[15] : 1) * (g == 4 ? w[16] : 1));

    private static double ForgetStability(double[] w, double d, double s, double r) =>
        Math.Min(
            w[11] * Math.Pow(d, -w[12]) * (Math.Pow(s + 1, w[13]) - 1) * Math.Exp(w[14] * (1 - r)),
            s / Math.Exp(w[17] * w[18]));

    private static double[] Weights(JsonObject parameters) =>
        parameters["weights"] is JsonArray { Count: 21 } array
            ? [.. array.Select(n => n!.GetValue<double>())]
            : DefaultWeights;
}
