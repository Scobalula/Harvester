using System.Data.Common;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Harvester.Cli;

internal static class ErrorReport
{
    public static void Write(Exception error)
    {
        var console = AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(Console.Error) });
        if (error is CommandAppException { Pretty: { } message })
        {
            console.Write(message);
        }
        else if (error is IOException or InvalidDataException or FormatException or ArgumentException or UnauthorizedAccessException or DbException or CommandAppException)
        {
            console.Markup("[red]Error:[/] ");
            Console.Error.WriteLine(error.Message);
        }
        else
        {
            console.WriteException(error);
        }
    }
}
