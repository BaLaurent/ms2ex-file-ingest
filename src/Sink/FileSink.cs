using IOFile = System.IO.File;
namespace Maple2.File.Ingest.Sink;

/// <summary>
/// Dry-run sink: writes ETF blobs to disk instead of Redis, one file per
/// document under {root}/{set}/{id}.etf. Never reports "unchanged".
/// </summary>
public partial class FileSink : IMetadataSink {
    private readonly string root;

    public FileSink(string root) {
        this.root = root;
        Directory.CreateDirectory(root);
    }

    public Task<bool> IsUnchangedAsync(string set, uint checksum) => Task.FromResult(false);

    public Task WriteAsync(string set, IEnumerable<KeyValuePair<string, byte[]>> entries, uint checksum) {
        string setDir = Path.Combine(root, set);
        Directory.CreateDirectory(setDir);

        foreach ((string id, byte[] value) in entries) {
            string path = Path.Combine(setDir, $"{Sanitize(id)}.etf");
            IOFile.WriteAllBytes(path, value);
        }

        return Task.CompletedTask;
    }

    public Task DropSetAsync(string set) {
        string setDir = Path.Combine(root, set);
        if (Directory.Exists(setDir)) {
            Directory.Delete(setDir, recursive: true);
        }

        return Task.CompletedTask;
    }

    private static string Sanitize(string id) => string.Join("_", id.Split(Path.GetInvalidFileNameChars()));
}

public partial class FileSink {
    public void Dispose() { }
}
