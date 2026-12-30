namespace DECK.Models
{
    public sealed record OverloadAlertInfo(
        string MetricName,
        double CurrentPercent,
        int ThresholdPercent,
        int SustainedSeconds,
        string TopCulpritApp,
        string CulpritDetail
    );
}