namespace Maple2.File.Ingest.Sink;

public interface IMetadataSink : IDisposable {
    /// <summary>Returns true if the set was previously written with the same checksum.</summary>
    Task<bool> IsUnchangedAsync(string set, uint checksum);

    /// <summary>Writes all entries for a set and records the new checksum.</summary>
    Task WriteAsync(string set, IEnumerable<KeyValuePair<string, byte[]>> entries, uint checksum);

    /// <summary>Removes all keys belonging to a set (and its checksum).</summary>
    Task DropSetAsync(string set);
}
