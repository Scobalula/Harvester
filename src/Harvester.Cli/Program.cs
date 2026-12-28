using Harvester.Desktop;
using Spectre.Console.Cli;

namespace Harvester.Cli;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            return App.Run();
        }

        var app = new CommandApp();
        app.Configure(config =>
        {
            config.SetApplicationName("Harvester");
            config.UseStrictParsing();
            config.SetExceptionHandler((error, _) =>
            {
                ErrorReport.Write(error);
                return 1;
            });

            config.AddCommand<ExportCommand>("export")
                .WithDescription("Export custom assets and everything they use as a pack.")
                .WithExample("export", "re9_lickers.zpkg", "soundalias,re9_lickers.csv", @"D:\Packs\re9_lickers")
                .WithExample("export", "xmodel,c_licker_re9_1", @"D:\Packs\licker_model");

            config.AddCommand<BuildCommand>("build")
                .WithDescription("Build an exported pack into one file to share.")
                .WithExample("build", @"D:\Packs\re9_lickers")
                .WithExample("build", "--zip", @"D:\Packs\re9_lickers");

            config.AddCommand<ListCommand>("list")
                .WithDescription("List the custom content assets use, without exporting it.")
                .WithExample("list", "xmodel,c_licker_re9_1")
                .WithExample("list", "ignore,zm_common", "aitype,spawner_zm_re9_lickers", "--verbose");

            config.AddCommand<LicensesCommand>("licenses")
                .WithDescription("Print the licenses of Harvester and the libraries in it.");
        });

        return app.Run(args);
    }
}
