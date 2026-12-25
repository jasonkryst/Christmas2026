using System.Text.RegularExpressions;

namespace NorthPole.Api.Startup;

/// <summary>
/// Bound from "Analytics" (env: Analytics__GoogleMeasurementId, set from GA_MEASUREMENT_ID in docker-compose).
/// Empty = no analytics: no Google script is loaded and the CSP stays self-only.
/// </summary>
public sealed partial class AnalyticsOptions
{
    public string? GoogleMeasurementId { get; set; }

    /// <summary>The ID if it looks like a GA4 measurement ID (G-XXXXXXX), else null. It ends up in a script URL, so nothing else gets through.</summary>
    public string? ValidMeasurementId =>
        GoogleMeasurementId?.Trim() is { } id && MeasurementIdPattern().IsMatch(id) ? id : null;

    [GeneratedRegex("^G-[A-Z0-9]{4,20}$")]
    private static partial Regex MeasurementIdPattern();
}
