using SteamKit2;
using SteamKit2.CDN;

namespace Harvester.Catalogue;

internal sealed class DepotDownloads : IDisposable
{
    private readonly Client _client;
    private readonly SteamContent _content;
    private readonly InstalledDepot _depot;
    private readonly Server[] _servers;
    private readonly byte[] _key;
    private int _index;
    private string? _token;

    public DepotDownloads(SteamClient client, InstalledDepot depot, Server[] servers, byte[] key)
    {
        _client  = new Client(client);
        _content = client.GetHandler<SteamContent>()!;
        _depot   = depot;
        _servers = servers;
        _key     = key;

        Client.RequestTimeout      = TimeSpan.FromSeconds(30);
        Client.ResponseBodyTimeout = TimeSpan.FromMinutes(3);
    }

    public async Task<DepotManifest> ManifestAsync()
    {
        Console.WriteLine("Requesting manifest access...");
        ulong code = await _content.GetManifestRequestCode(_depot.Id, InstalledDepot.AppId, _depot.Manifest);
        if (code == 0)
        {
            throw new IOException($"Steam denied manifest {_depot.Manifest} for depot {_depot.Id}.");
        }

        Console.WriteLine($"Downloading manifest {_depot.Manifest}...");
        return await RequestAsync(server => _client.DownloadManifestAsync(_depot.Id, _depot.Manifest, code, server, _key, null, _token));
    }

    public async Task<byte[]> FileAsync(DepotManifest.FileData file)
    {
        Console.WriteLine($"Downloading original {file.FileName}...");
        var bytes = new byte[checked((int)file.TotalSize)];
        foreach (var chunk in file.Chunks)
        {
            var buffer = new byte[chunk.UncompressedLength];
            int length = await RequestAsync(server => _client.DownloadDepotChunkAsync(_depot.Id, chunk, server, buffer, _key, null, _token));
            buffer.AsSpan(0, length).CopyTo(bytes.AsSpan(checked((int)chunk.Offset)));
        }

        return bytes;
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    private async Task<T> RequestAsync<T>(Func<Server, Task<T>> download)
    {
        for (int attempt = 1; ; attempt++)
        {
            var server = _servers[_index];
            try
            {
                return await download(server);
            }
            catch (SteamKitWebRequestException error) when (error.StatusCode == System.Net.HttpStatusCode.Forbidden && _token == null && attempt < 4)
            {
                var auth = await _content.GetCDNAuthToken(InstalledDepot.AppId, _depot.Id, server.Host!);
                if (auth.Result != EResult.OK)
                {
                    throw new IOException($"Content server authorization failed ({auth.Result}).", error);
                }

                _token = auth.Token;
            }
            catch (Exception error) when (error is OperationCanceledException or HttpRequestException or SteamKitWebRequestException or TimeoutException)
            {
                if (attempt >= 4)
                {
                    throw new IOException($"Depot {_depot.Id} download failed on {server.Host} after {attempt} attempts. {error.Message}", error);
                }

                _index = (_index + 1) % _servers.Length;
                _token = null;
                Console.WriteLine($"Transfer from {server.Host} failed. Retrying on {_servers[_index].Host}...");
            }
        }
    }
}
