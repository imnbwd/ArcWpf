namespace ArcWpf.Showcase;

internal static class DemoData
{
    public static IReadOnlyList<DemoRow> Rows { get; } = Array.AsReadOnly(new[]
    {
        new DemoRow("Window chrome", "Ready"),
        new DemoRow("Theme palettes", "Ready"),
        new DemoRow("Reusable controls", "Ready")
    });
}

public sealed record DemoRow(string Name, string Status);
