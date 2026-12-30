using System.Diagnostics;
using System.Text;

namespace Harvester;

internal sealed class SevenZipWriter(string directory, string output, IProgress<int> progress)
{
    private const string ProgramName = "7za.exe";

    private readonly string _listPath = output + ".txt";

    public void Write(IReadOnlyList<string> paths, CancellationToken cancellationToken)
    {
        try
        {
            File.Delete(output);
            File.WriteAllLines(_listPath, paths.Select(path => Path.GetRelativePath(directory, path)));
            Run(cancellationToken);
        }
        finally
        {
            File.Delete(_listPath);
        }
    }

    private void Run(CancellationToken cancellationToken)
    {
        string[] arguments = ["a", "-t7z", "-mx9", "-sse", "-spd", "-scsUTF-8", "-sccUTF-8", "-bso0", "-bsp1", output, "@" + _listPath];
        var start = new ProcessStartInfo(FindProgram(), arguments)
        {
            WorkingDirectory       = directory,
            CreateNoWindow         = true,
            KillOnParentExit       = true,
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            StandardErrorEncoding  = Encoding.UTF8
        };

        using var process      = Process.Start(start)!;
        using var registration = cancellationToken.Register(process.Kill);
        var errors             = process.StandardError.ReadToEndAsync(CancellationToken.None);
        while (process.StandardOutput.ReadLine() is string line)
        {
            if (int.TryParse(line.Split('%')[0], out int percentage))
            {
                progress.Report(percentage);
            }
        }

        process.WaitForExit();
        cancellationToken.ThrowIfCancellationRequested();
        if (process.ExitCode != 0)
        {
            throw new IOException($"7-Zip could not build the pack. {errors.Result.Trim()}");
        }
    }

    private static string FindProgram()
    {
        string directories = (string)AppContext.GetData("NATIVE_DLL_SEARCH_DIRECTORIES")!;
        return directories.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries).Append(AppContext.BaseDirectory).Select(folder => Path.Combine(folder, ProgramName)).First(File.Exists);
    }
}
