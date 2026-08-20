namespace FiltersPOC.Api.Services;

public class FilterTrace : IFilterTrace
{
    private readonly List<string> _steps = new();

    public IReadOnlyList<string> Steps => _steps;

    public void Add(string filterType, string filterName, string phase, string? note = null)
    {
        var line = $"{filterType} | {filterName}.{phase}";
        if (!string.IsNullOrWhiteSpace(note))
        {
            line += $" ({note})";
        }

        _steps.Add(line);

        // Printed live to the console too, so you can watch the pipeline
        // run step-by-step while the request is in flight.
        Console.WriteLine($"[FilterTrace] {line}");
    }
}
