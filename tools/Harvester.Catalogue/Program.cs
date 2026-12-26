using Harvester.Catalogue;
using Harvester.Stock;
using SteamKit2.Authentication;

if (args.Length != 2 || Console.IsInputRedirected)
{
    Console.Error.WriteLine("Usage: Harvester.Catalogue <sdk> <Steam username> (interactive)");
    return 1;
}

try
{
    string sdk = Path.GetFullPath(args[0]);
    var depots = InstalledDepot.Read(sdk);
    var credentials = new AuthSessionDetails
    {
        Username            = args[1],
        Password            = ReadPassword(),
        IsPersistentSession = false,
        Authenticator       = new UserConsoleAuthenticator()
    };

    await using var steam = new SteamSession();
    await steam.LoginAsync(credentials);
    string path = await CatalogueBuilder.BuildAsync(sdk, depots, steam.IndexAsync);
    Console.WriteLine($"Stock catalogue saved to {path}");
    return 0;
}
catch (Exception error) when (error is IOException or InvalidDataException or FormatException or ArgumentException or UnauthorizedAccessException or System.Data.Common.DbException
    or AuthenticationException or SteamKit2.SteamKitWebRequestException or SteamKit2.AsyncJobFailedException or HttpRequestException or TimeoutException or OperationCanceledException)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

static string ReadPassword()
{
    Console.Write("Steam password: ");
    var password = new System.Text.StringBuilder();
    while (true)
    {
        var key = Console.ReadKey(true);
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
