using SteamKit2;
using SteamKit2.Authentication;

namespace Harvester.Catalogue;

internal sealed class SteamSession : IAsyncDisposable
{
    private readonly SteamClient _client = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _callbacks;
    private readonly TaskCompletionSource _connected = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<EResult> _loggedOn = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public SteamSession()
    {
        var manager = new CallbackManager(_client);
        manager.Subscribe<SteamClient.ConnectedCallback>(_ => _connected.TrySetResult());
        manager.Subscribe<SteamUser.LoggedOnCallback>(result => _loggedOn.TrySetResult(result.Result));
        manager.Subscribe<SteamClient.DisconnectedCallback>(_ =>
        {
            _connected.TrySetException(new IOException("Steam connection failed."));
            _loggedOn.TrySetResult(EResult.NoConnection);
        });

        _callbacks = PumpAsync(manager);
        _client.Connect();
    }

    public async Task LoginAsync(AuthSessionDetails credentials)
    {
        await _connected.Task.WaitAsync(TimeSpan.FromSeconds(45));
        var session = await _client.Authentication.BeginAuthSessionViaCredentialsAsync(credentials);
        var account = await session.PollingWaitForResultAsync();
        Console.WriteLine("Signing in to Steam...");
        _client.GetHandler<SteamUser>()!.LogOn(new SteamUser.LogOnDetails
        {
            Username    = account.AccountName,
            AccessToken = account.RefreshToken
        });

        var result = await _loggedOn.Task.WaitAsync(TimeSpan.FromSeconds(45));
        if (result != EResult.OK)
        {
            throw new IOException($"Steam login failed ({result}).");
        }
    }

    public async Task IndexAsync(InstalledDepot depot, CatalogueWriter writer)
    {
        Console.WriteLine($"Indexing depot {depot.Id}, manifest {depot.Manifest}");
        Console.WriteLine("Requesting depot access...");
        var key = await _client.GetHandler<SteamApps>()!.GetDepotDecryptionKey(depot.Id, InstalledDepot.AppId);
        if (key.Result != EResult.OK)
        {
            throw new IOException($"Cannot access depot {depot.Id} ({key.Result}).");
        }

        Console.WriteLine("Requesting Steam content servers...");
        var servers = await _client.GetHandler<SteamContent>()!.GetServersForSteamPipe();
        var available = servers.Where(item => item.Type is "CDN" or "SteamCache" && !item.UseAsProxy && item.Host != null && (item.AllowedAppIds.Length == 0 || item.AllowedAppIds.Contains(InstalledDepot.AppId))).ToArray();
        if (available.Length == 0)
        {
            throw new IOException("Steam returned no usable content server.");
        }

        using var downloads = new DepotDownloads(_client, depot, available, key.DepotKey);
        var manifest = await downloads.ManifestAsync();
        if (manifest.ManifestGID != depot.Manifest || manifest.DepotID != depot.Id || manifest.FilenamesEncrypted || manifest.Files is not { Count: > 0 })
        {
            throw new InvalidDataException($"Invalid Steam manifest for depot {depot.Id}.");
        }

        Console.WriteLine($"Checking {manifest.Files.Count} manifest entries...");
        foreach (var file in manifest.Files)
        {
            if (!file.Flags.HasFlag(EDepotFileFlag.Directory))
            {
                await writer.AddAsync(file.FileName, checked((long)file.TotalSize), file.FileHash, () => downloads.FileAsync(file));
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        _client.Disconnect();
        _stop.Cancel();
        await _callbacks;
        _stop.Dispose();
    }

    private async Task PumpAsync(CallbackManager manager)
    {
        try
        {
            while (!_stop.IsCancellationRequested)
            {
                await manager.RunWaitCallbackAsync(_stop.Token);
            }
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested)
        {
            return;
        }
    }
}
