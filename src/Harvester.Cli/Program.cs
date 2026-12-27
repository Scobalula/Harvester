using Harvester.Cli;
using Spectre.Console;
using Spectre.Console.Cli;

var app = new CommandApp();
app.Configure(config =>
{
    config.SetApplicationName("harvester");
    config.UseStrictParsing();
    config.SetExceptionHandler((error, _) => WriteError(error));

    config.AddCommand<ExportCommand>("export")
        .WithDescription("Export custom assets and everything they use as a pack.")
        .WithExample("export", "re9_lickers.zpkg", "soundalias,re9_lickers.csv", @"D:\Packs\re9_lickers")
        .WithExample("export", "xmodel,c_licker_re9_1", @"D:\Packs\licker_model");

    config.AddCommand<ListCommand>("list")
        .WithDescription("List the custom content assets use, without exporting it.")
        .WithExample("list", "xmodel,c_licker_re9_1")
        .WithExample("list", "ignore,zm_common", "aitype,spawner_zm_re9_lickers", "--verbose");
});

return app.Run(args);

static int WriteError(Exception error)
{
    var console = AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(Console.Error) });
    if (error is CommandAppException { Pretty: { } message })
    {
        console.Write(message);
    }
    else if (error is IOException or InvalidDataException or FormatException or ArgumentException or UnauthorizedAccessException or System.Data.Common.DbException or CommandAppException)
    {
        console.Markup("[red]Error:[/] ");
        Console.Error.WriteLine(error.Message);
    }
    else
    {
        console.WriteException(error);
    }

    return 1;
}
