using SteamKit2;
using SteamKit2.Authentication;
using SteamKit2.CDN;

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
        var content = _client.GetHandler<SteamContent>()!;
        var key = await _client.GetHandler<SteamApps>()!.GetDepotDecryptionKey(depot.Id, InstalledDepot.AppId);
        if (key.Result != EResult.OK)
        {
            throw new IOException($"Cannot access depot {depot.Id} ({key.Result}).");
        }

        var servers = await content.GetServersForSteamPipe();
        var server = servers.FirstOrDefault(item => item.Type is "CDN" or "SteamCache" && !item.UseAsProxy && (item.AllowedAppIds.Length == 0 || item.AllowedAppIds.Contains(InstalledDepot.AppId)));
        if (server?.Host == null)
        {
            throw new IOException("Steam returned no usable content server.");
        }

        ulong code = await content.GetManifestRequestCode(depot.Id, InstalledDepot.AppId, depot.Manifest);
        if (code == 0)
        {
            throw new IOException($"Steam denied manifest {depot.Manifest} for depot {depot.Id}.");
        }

        using var client = new Client(_client);
        string? token = null;
        DepotManifest manifest;
        try
        {
            manifest = await client.DownloadManifestAsync(depot.Id, depot.Manifest, code, server, key.DepotKey);
        }
        catch (SteamKitWebRequestException error) when (error.StatusCode == System.Net.HttpStatusCode.Forbidden)
        {
            var auth = await content.GetCDNAuthToken(InstalledDepot.AppId, depot.Id, server.Host);
            if (auth.Result != EResult.OK)
            {
                throw new IOException($"Content server authorization failed ({auth.Result}).", error);
            }

            token = auth.Token;
            manifest = await client.DownloadManifestAsync(depot.Id, depot.Manifest, code, server, key.DepotKey, null, token);
        }


        if (manifest.ManifestGID != depot.Manifest || manifest.DepotID != depot.Id || manifest.FilenamesEncrypted || manifest.Files is not { Count: > 0 })
        {
            throw new InvalidDataException($"Invalid Steam manifest for depot {depot.Id}.");
        }

        foreach (var file in manifest.Files)
        {
            if (!file.Flags.HasFlag(EDepotFileFlag.Directory))
            {
                await writer.AddAsync(file.FileName, checked((long)file.TotalSize), file.FileHash, () => DownloadAsync(file));
            }
        }

        async Task<byte[]> DownloadAsync(DepotManifest.FileData file)
        {
            var bytes = new byte[checked((int)file.TotalSize)];
            foreach (var chunk in file.Chunks)
            {
                var buffer = new byte[chunk.UncompressedLength];
                int length = await client.DownloadDepotChunkAsync(depot.Id, chunk, server, buffer, key.DepotKey, null, token);
                buffer.AsSpan(0, length).CopyTo(bytes.AsSpan(checked((int)chunk.Offset)));
            }

            return bytes;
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
