using Spectre.Console;

namespace Harvester.Cli;

internal static class BuildReport
{
    public static void Build(PackageBuilder builder, PackageFormat format, CancellationToken cancellationToken)
    {
        var info    = AnsiConsole.Status().Start("Building...", _ => builder.Build(format, new Progress<int>(), cancellationToken));
        string path = builder.GetOutputPath(format);
        double size = new FileInfo(path).Length / 1048576.0;
        AnsiConsole.MarkupLineInterpolated($"[green]{info.Name}[/] {info.Version}");
        Console.WriteLine($"  Built {path} ({size:F1} MB)");
    }
}
