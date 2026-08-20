namespace FiltersPOC.Api.Services;

/// <summary>
/// A "black box flight recorder" for one HTTP request. Registered as
/// Scoped (see Program.cs), so ASP.NET Core creates a brand-new instance
/// for every request and hands the SAME instance to every filter that
/// runs during that request via dependency injection.
///
/// Every filter that runs adds one line here. That's what makes the
/// filter pipeline visible in real time - in the response header, in the
/// response body, and in the server console - instead of something you'd
/// normally only see by attaching a debugger.
/// </summary>
public interface IFilterTrace
{
    IReadOnlyList<string> Steps { get; }

    void Add(string filterType, string filterName, string phase, string? note = null);
}
