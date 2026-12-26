using Harvester.Catalogue;
using SteamKit2.Authentication;

if (args.Length != 3 || Console.IsInputRedirected)
{
    Console.Error.WriteLine("Usage: Harvester.Catalogue <sdk> <Steam username> <output.bin> (interactive)");
    return 1;
}

try
{
    string sdk = Path.GetFullPath(args[0]);
    var depots = InstalledDepot.Read(sdk);
    string path = Path.GetFullPath(args[2]);
    if (!path.EndsWith(".bin", StringComparison.OrdinalIgnoreCase) || !Directory.Exists(Path.GetDirectoryName(path)))
    {
        throw new ArgumentException("Specify a .bin file in an existing output directory.");
    }

    string username = args[1].Trim();
    while (true)
    {
        if (username.Length == 0)
        {
            Console.Write("Steam account name: ");
            username = Console.ReadLine()?.Trim() ?? string.Empty;
            if (username.Length == 0)
            {
                return 1;
            }
        }

        string? password = ReadPassword();
        if (password == null)
        {
            return 1;
        }

        if (password.Length == 0)
        {
            Console.WriteLine("No password entered. Try again.");
            continue;
        }

        await using var steam = new SteamSession();
        try
        {
            await steam.LoginAsync(new AuthSessionDetails
            {
                Username            = username,
                Password            = password,
                IsPersistentSession = false,
                Authenticator       = new UserConsoleAuthenticator()
            });
        }
        catch (AuthenticationException error) when (error.Result == SteamKit2.EResult.InvalidPassword)
        {
            Console.WriteLine("Steam rejected the account name or password. Try again or leave the account name empty to cancel.");
            username = string.Empty;
            continue;
        }

        await CatalogueBuilder.BuildAsync(sdk, path, depots, steam.IndexAsync);
        Console.WriteLine($"Stock catalogue saved to {path}");
        return 0;
    }
}
catch (Exception error) when (error is IOException or InvalidDataException or FormatException or ArgumentException or UnauthorizedAccessException or System.Data.Common.DbException
    or AuthenticationException or SteamKit2.SteamKitWebRequestException or SteamKit2.AsyncJobFailedException or HttpRequestException or TimeoutException or OperationCanceledException)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

static string? ReadPassword()
{
    Console.Write("Steam password (hidden, Esc to cancel): ");
    var password = new System.Text.StringBuilder();
    while (true)
    {
        var key = Console.ReadKey(true);
        if (key.Key == ConsoleKey.Escape)
        {
            Console.WriteLine();
            return null;
        }

        if (key.Key == ConsoleKey.Enter)
        {
            Console.WriteLine();
            return password.ToString();
        }

        if (key.Key == ConsoleKey.Backspace && password.Length > 0)
        {
            password.Length--;
        }
        else if (!char.IsControl(key.KeyChar))
        {
            password.Append(key.KeyChar);
        }
    }
}
