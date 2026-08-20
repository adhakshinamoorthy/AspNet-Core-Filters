namespace FiltersPOC.Api.Models;

/// <summary>
/// Marker interface. <see cref="Filters.ResultFilters.ResponseEnvelopeResultFilter"/>
/// checks for this to avoid wrapping an already-wrapped response a second
/// time when a cached response is replayed by the Resource filter.
/// </summary>
public interface IApiResponseEnvelope
{
}

public class ApiResponseMeta
{
    /// <summary>
    /// Every filter step that had already run by the time the response
    /// body was written. See the README's "why isn't the trace complete"
    /// section for why a few steps (the ones that run AFTER the body is
    /// sent) never make it in here - only the response header and the
    /// server console show the full, final list.
    /// </summary>
    public List<string> FilterTrace { get; set; } = new();
}

/// <summary>
/// Every successful (and most error) responses from the Orders API are
/// wrapped in this envelope by the global Result filter, so the shape of
/// every response is predictable and always carries the filter trace.
/// </summary>
public class ApiResponse : IApiResponseEnvelope
{
    public bool Success { get; set; }
    public object? Data { get; set; }
    public ApiResponseMeta Meta { get; set; } = new();
}
