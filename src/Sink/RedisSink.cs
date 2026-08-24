using StackExchange.Redis;

namespace Maple2.File.Ingest.Sink;

public class RedisSink : IMetadataSink {
    private const string ChecksumKey = "ingest:checksum";

    private readonly ConnectionMultiplexer redis;
    private readonly IDatabase db;
    private readonly IServer server;

    public RedisSink(string host, int port, string? password) {
        var options = new ConfigurationOptions {
            EndPoints = { { host, port } },
            AbortOnConnectFail = true,
        };
        if (!string.IsNullOrEmpty(password)) {
            options.Password = password;
        }

        redis = ConnectionMultiplexer.Connect(options);
        db = redis.GetDatabase();
        server = redis.GetServer(redis.GetEndPoints()[0]);
    }

    public async Task<bool> IsUnchangedAsync(string set, uint checksum) {
        RedisValue stored = await db.HashGetAsync(ChecksumKey, set);
        return stored.HasValue && (uint) (long) stored == checksum;
    }

    public async Task WriteAsync(string set, IEnumerable<KeyValuePair<string, byte[]>> entries, uint checksum) {
        // SE.Redis pipelines commands automatically; issuing them without
        // awaiting each one gives us the same effect as an explicit pipeline.
        List<Task> tasks = new();
        foreach ((string id, byte[] value) in entries) {
            tasks.Add(db.StringSetAsync($"{set}:{id}", value));
        }

        await Task.WhenAll(tasks);
        await db.HashSetAsync(ChecksumKey, set, (long) checksum);
    }

    public async Task DropSetAsync(string set) {
        List<Task> deletes = new();
        foreach (RedisKey key in server.Keys(db.Database, $"{set}:*", 10_000)) {
            deletes.Add(db.KeyDeleteAsync(key));
        }

        await Task.WhenAll(deletes);
        await db.HashDeleteAsync(ChecksumKey, set);
    }

    public void Dispose() => redis.Dispose();
}
