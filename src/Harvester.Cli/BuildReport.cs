using Spectre.Console;

namespace Harvester.Cli;

internal static class BuildReport
{
    public static void Build(PackageBuilder builder, CancellationToken cancellationToken)
    {
        var info    = AnsiConsole.Status().Start("Building...", _ => builder.Build(new Progress<int>(), cancellationToken));
        double size = new FileInfo(builder.OutputPath).Length / 1048576.0;
        AnsiConsole.MarkupLineInterpolated($"[green]{info.Name}[/] {info.Version}");
        Console.WriteLine($"  Built {builder.OutputPath} ({size:F1} MB)");
    }
}
