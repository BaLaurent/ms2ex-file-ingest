using System.Numerics;
using Maple2.File.Ingest.Etf;

namespace Maple2.File.Ingest.Projection;

/// <summary>Shared conversions for building ETF documents.</summary>
public static partial class Doc {
    public static Atom A(string name) => new(name);

    public static EtfMap Vec(Vector3 v) {
        var map = new EtfMap();
        map.Add(A("x"), (long) v.X);
        map.Add(A("y"), (long) v.Y);
        map.Add(A("z"), (long) v.Z);
        return map;
    }

    public static EtfMap VecF(Vector3 v) {
        var map = new EtfMap();
        map.Add(A("x"), (double) v.X);
        map.Add(A("y"), (double) v.Y);
        map.Add(A("z"), (double) v.Z);
        return map;
    }

    /// <summary>Dictionary with atom keys -> EtfMap of {atom => long}.</summary>
    public static EtfMap StatMap<TStat>(IReadOnlyDictionary<TStat, long> stats, Func<TStat, string> nameOf) {
        var map = new EtfMap();
        foreach ((TStat stat, long value) in stats) {
            map.Add(A(nameOf(stat)), value);
        }

        return map;
    }

    public static EtfMap StatMapInt<TStat>(IReadOnlyDictionary<TStat, int> stats, Func<TStat, string> nameOf) {
        var map = new EtfMap();
        foreach ((TStat stat, int value) in stats) {
            map.Add(A(nameOf(stat)), (long) value);
        }

        return map;
    }

    public static EtfMap StatMap<TStat>(IReadOnlyDictionary<TStat, float> stats, Func<TStat, string> nameOf) {
        var map = new EtfMap();
        foreach ((TStat stat, float value) in stats) {
            map.Add(A(nameOf(stat)), (double) value);
        }

        return map;
    }

    public static List<object?> List<T>(IEnumerable<T> items, Func<T, object?> project) =>
        items.Select(project).ToList();

    public static EtfMap StringKeyedMap<TKey>(IEnumerable<KeyValuePair<TKey, object?>> pairs) {
        var map = new EtfMap();
        foreach ((TKey key, object? value) in pairs) {
            map.Add(key!.ToString()!, value);
        }

        return map;
    }
}
