using WorldAtlas.Observations.Models;

namespace WorldAtlas.Desktop.Live;

public enum LiveObservationProfile
{
    DailyMapAndStock,
    DailyMapStockAndPopulation
}

public sealed record LiveObservationProfileOption(string Label, LiveObservationProfile Profile);

internal static class LiveObservationProfileContract
{
    public static readonly IReadOnlyList<LiveObservationProfileOption> Options = Array.AsReadOnly(
    [
        new LiveObservationProfileOption("Daily map and stock · default", LiveObservationProfile.DailyMapAndStock),
        new LiveObservationProfileOption("Daily map, stock, and City population · opt-in", LiveObservationProfile.DailyMapStockAndPopulation)
    ]);

    public static LiveObservationProfileOption DefaultOption => Options[0];

    public static bool IsSupported(LiveObservationProfile profile) => profile is
        LiveObservationProfile.DailyMapAndStock or LiveObservationProfile.DailyMapStockAndPopulation;

    public static string ObservationProfileName(LiveObservationProfile profile) => profile switch
    {
        LiveObservationProfile.DailyMapAndStock => ObservationProfileNames.DailyMapAndStock,
        LiveObservationProfile.DailyMapStockAndPopulation => ObservationProfileNames.DailyMapStockAndPopulation,
        _ => throw new ArgumentOutOfRangeException(nameof(profile))
    };

    public static string[] HostArguments(LiveObservationProfile profile) => profile switch
    {
        LiveObservationProfile.DailyMapAndStock => ["serve-daily-stdio-v1"],
        LiveObservationProfile.DailyMapStockAndPopulation =>
            ["serve-daily-stdio-v1", "--observation-profile", ObservationProfileNames.DailyMapStockAndPopulation],
        _ => throw new ArgumentOutOfRangeException(nameof(profile))
    };
}
