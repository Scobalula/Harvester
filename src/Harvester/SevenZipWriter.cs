using System.Diagnostics;
using System.Text;

namespace Harvester;

internal sealed class SevenZipWriter(string directory, string output, IProgress<int> progress)
{
    private const string ProgramName = "7za.exe";

    private readonly string _listPath = output + ".txt";
    private long _total;
    private long _written;

    public void Write(IReadOnlyList<string> paths, CancellationToken cancellationToken)
    {
        var groups = paths.ToLookup(PackageBuilder.IsCompressed);
        _total     = GetLength(paths);
        try
        {
            File.Delete(output);
            Add(groups[false].ToList(), "-mx9", cancellationToken);
            Add(groups[true].ToList(), "-mx0", cancellationToken);
        }
        finally
        {
            File.Delete(_listPath);
            File.Delete(output + ".tmp");
        }
    }

    private void Add(IReadOnlyList<string> paths, string level, CancellationToken cancellationToken)
    {
        if (paths.Count == 0)
        {
            return;
        }

        File.WriteAllLines(_listPath, paths.Select(path => Path.GetRelativePath(directory, path)));

        string[] arguments = ["a", "-t7z", level, "-sse", "-spd", "-scsUTF-8", "-sccUTF-8", "-bso0", "-bsp1", output, "@" + _listPath];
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
        long length            = GetLength(paths);
        while (process.StandardOutput.ReadLine() is string line)
        {
            if (int.TryParse(line.Split('%')[0], out int percentage))
            {
                progress.Report((int)((_written * 100 + length * percentage) / _total));
            }
        }

        process.WaitForExit();
        cancellationToken.ThrowIfCancellationRequested();
        if (process.ExitCode != 0)
        {
            throw new IOException($"7-Zip could not build the pack. {errors.Result.Trim()}");
        }

        _written += length;
    }

    private static long GetLength(IEnumerable<string> paths)
    {
        return paths.Sum(path => new FileInfo(path).Length);
    }

    private static string FindProgram()
    {
        string directories = (string)AppContext.GetData("NATIVE_DLL_SEARCH_DIRECTORIES")!;
        return directories.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries).Append(AppContext.BaseDirectory).Select(folder => Path.Combine(folder, ProgramName)).First(File.Exists);
    }
}
