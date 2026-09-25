using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Text;

namespace Maple2.File.Ingest.Etf;

/// <summary>
/// Marker type for atoms (e.g. field names, :true/:false/:nil).
/// </summary>
public readonly struct Atom : IEquatable<Atom> {
    public readonly string Name;

    public Atom(string name) {
        Name = name;
    }

    public bool Equals(Atom other) => Name == other.Name;
    public override bool Equals(object? obj) => obj is Atom other && Equals(other);
    public override int GetHashCode() => Name.GetHashCode();
    public override string ToString() => $":{Name}";

    public static implicit operator Atom(string name) => new(name);
}

/// <summary>
/// Order-preserving map used to produce deterministic encodings (stable checksums).
/// </summary>
public sealed class EtfMap : IEnumerable<KeyValuePair<object, object?>> {
    private readonly List<KeyValuePair<object, object?>> entries = new();

    public void Add(object key, object? value) => entries.Add(new KeyValuePair<object, object?>(key, value));

    public IEnumerator<KeyValuePair<object, object?>> GetEnumerator() => entries.GetEnumerator();
    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// Fixed-size tuple, encoded as SMALL_TUPLE_EXT/LARGE_TUPLE_EXT
/// (decodes to {..} on the Elixir side).
/// </summary>
public sealed class EtfTuple {
    public readonly object?[] Items;

    public EtfTuple(params object?[] items) {
        Items = items;
    }
}

/// <summary>
/// Serializes values to Erlang External Term Format (ETF, version 131),
/// byte-compatible with :erlang.term_to_binary/1 so that ms2ex can decode
/// Redis values with :erlang.binary_to_term/1.
///
/// Supported mappings:
///   null            -> :nil
///   bool            -> :true / :false
///   Atom            -> atom
///   int/long        -> SMALL_INTEGER_EXT / INTEGER_EXT / SMALL_BIG_EXT
///   double/float    -> NEW_FLOAT_EXT
///   string          -> BINARY_EXT (UTF-8)
///   byte[]          -> BINARY_EXT
///   EtfMap / IDictionary -> SMALL_MAP_EXT / LARGE_MAP_EXT
///   IList / IEnumerable  -> LIST_EXT (+NIL tail), empty -> NIL
/// </summary>
public static class EtfWriter {
    private const byte VERSION = 131;
    private const byte COMPRESSED = 80; // 'P'
    private const byte SMALL_TUPLE_EXT = 104;
    private const byte LARGE_TUPLE_EXT = 105;
    private const byte NEW_FLOAT_EXT = 70;
    private const byte LARGE_BIG_EXT = 111;
    private const byte LARGE_MAP_EXT = 69;
    private const byte NIL_EXT = 106;
    private const byte SMALL_INTEGER_EXT = 97;
    private const byte INTEGER_EXT = 98;
    private const byte SMALL_BIGNUM_EXT = 110;
    private const byte BINARY_EXT = 109;
    private const byte SMALL_MAP_EXT = 116;
    private const byte LIST_EXT = 108;
    private const byte ATOM_UTF8_EXT = 118;
    private const byte SMALL_ATOM_UTF8_EXT = 119;

    /// <summary>Encode a single term.</summary>
    public static byte[] Encode(object? value, bool compress = false) {
        using var stream = new MemoryStream();
        stream.WriteByte(VERSION);
        EncodeValue(stream, value);

        if (!compress) {
            return stream.ToArray();
        }

        // Equivalent of term_to_binary(term, [:compressed]):
        // 131 | 'P' | uncompressed-size:uint32 | zlib-deflated body
        byte[] body = stream.ToArray()[1..];
        using var outStream = new MemoryStream();
        outStream.WriteByte(VERSION);
        outStream.WriteByte(COMPRESSED);
        Span<byte> sizeBuf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(sizeBuf, (uint) body.Length);
        outStream.Write(sizeBuf);
        using (var zlib = new ZLibStream(outStream, CompressionLevel.Optimal, leaveOpen: true)) {
            zlib.Write(body);
        }

        return outStream.ToArray();
    }

    private static void EncodeValue(MemoryStream stream, object? value) {
        switch (value) {
            case null:
                WriteAtom(stream, "nil");
                break;
            case bool b:
                WriteAtom(stream, b ? "true" : "false");
                break;
            case Atom atom:
                WriteAtom(stream, atom.Name);
                break;
            case byte or sbyte or ushort or short or int or uint:
                WriteInteger(stream, Convert.ToInt64(value));
                break;
            case long l:
                WriteInteger(stream, l);
                break;
            case ulong ul:
                WriteUInteger(stream, ul);
                break;
            case BigInteger bigInt:
                WriteBigInteger(stream, bigInt);
                break;
            case double d:
                WriteDouble(stream, d);
                break;
            case float f:
                WriteDouble(stream, f);
                break;
            case decimal dec:
                WriteDouble(stream, (double) dec);
                break;
            case string s:
                WriteBinary(stream, Encoding.UTF8.GetBytes(s));
                break;
            case byte[] bytes:
                WriteBinary(stream, bytes);
                break;
            case ArraySegment<byte> segment:
                WriteBinary(stream, segment.Array.AsSpan(segment.Offset, segment.Count).ToArray());
                break;
            case System.Collections.IDictionary map:
                WriteMap(stream, map);
                break;
            case EtfTuple tuple:
                if (tuple.Items.Length <= byte.MaxValue) {
                    stream.WriteByte(SMALL_TUPLE_EXT);
                    stream.WriteByte((byte) tuple.Items.Length);
                } else {
                    stream.WriteByte(LARGE_TUPLE_EXT);
                    WriteUInt32BE(stream, (uint) tuple.Items.Length);
                }

                foreach (object? item in tuple.Items) {
                    EncodeValue(stream, item);
                }

                break;
            case EtfMap orderedMap:
                WriteMapPairs(stream, orderedMap.Select(pair => (pair.Key, pair.Value)));
                break;
            case System.Collections.IEnumerable enumerable:
                WriteList(stream, enumerable.Cast<object?>());
                break;
            default:
                throw new NotSupportedException($"Cannot encode type {value.GetType()} to ETF");
        }
    }

    private static void WriteAtom(MemoryStream stream, string name) {
        byte[] bytes = Encoding.UTF8.GetBytes(name);
        if (bytes.Length <= byte.MaxValue) {
            stream.WriteByte(SMALL_ATOM_UTF8_EXT);
            stream.WriteByte((byte) bytes.Length);
        } else {
            stream.WriteByte(ATOM_UTF8_EXT);
            WriteUInt16BE(stream, (ushort) bytes.Length);
        }

        stream.Write(bytes);
    }

    private static void WriteInteger(MemoryStream stream, long value) {
        if (value is >= 0 and <= byte.MaxValue) {
            stream.WriteByte(SMALL_INTEGER_EXT);
            stream.WriteByte((byte) value);
        } else if (value is >= int.MinValue and <= int.MaxValue) {
            stream.WriteByte(INTEGER_EXT);
            Span<byte> buf = stackalloc byte[4];
            BinaryPrimitives.WriteInt32BigEndian(buf, (int) value);
            stream.Write(buf);
        } else {
            WriteBigInteger(stream, value);
        }
    }

    private static void WriteUInteger(MemoryStream stream, ulong value) {
        if (value <= long.MaxValue) {
            WriteInteger(stream, (long) value);
        } else {
            WriteBigInteger(stream, value);
        }
    }

    private static void WriteBigInteger(MemoryStream stream, BigInteger value) {
        bool negative = value.Sign < 0;
        // Erlang stores sign byte + absolute magnitude in LSA
        // (least-significant-byte-first) order, e.g. -4294967296 ->
        // SMALL_BIGNUM_EXT, n=5, sign=1, digits=[00 00 00 00 01].
        byte[] digits = MinBytesLE(BigInteger.Abs(value));

        if (digits.Length <= byte.MaxValue) {
            stream.WriteByte(SMALL_BIGNUM_EXT);
            stream.WriteByte((byte) digits.Length);
        } else {
            stream.WriteByte(LARGE_BIG_EXT);
            WriteUInt32BE(stream, (uint) digits.Length);
        }

        stream.WriteByte(negative ? (byte) 1 : (byte) 0);

        // MinBytesLE already returns digits least-significant byte first
        stream.Write(digits);
    }

    /// <summary>Minimal-length little-endian unsigned byte representation.</summary>
    private static byte[] MinBytesLE(BigInteger value) {
        if (value.IsZero) {
            return [0];
        }

        var result = new List<byte>();
        while (!value.IsZero) {
            result.Add((byte) (value & 0xFF));
            value >>= 8;
        }

        return result.ToArray();
    }

    private static void WriteDouble(MemoryStream stream, double value) {
        stream.WriteByte(NEW_FLOAT_EXT);
        Span<byte> buf = stackalloc byte[8];
        BinaryPrimitives.WriteDoubleBigEndian(buf, value);
        stream.Write(buf);
    }

    private static void WriteBinary(MemoryStream stream, byte[] bytes) {
        stream.WriteByte(BINARY_EXT);
        WriteUInt32BE(stream, (uint) bytes.Length);
        stream.Write(bytes);
    }

    private static void WriteList(MemoryStream stream, IEnumerable<object?> items) {
        object?[] array = items.ToArray();
        if (array.Length == 0) {
            stream.WriteByte(NIL_EXT);
            return;
        }

        stream.WriteByte(LIST_EXT);
        WriteUInt32BE(stream, (uint) array.Length);
        foreach (object? item in array) {
            EncodeValue(stream, item);
        }

        stream.WriteByte(NIL_EXT); // proper list tail
    }

    private static void WriteMap(MemoryStream stream, System.Collections.IDictionary map) {
        WriteMapPairs(stream, map.Cast<System.Collections.DictionaryEntry>().Select(e => (e.Key, (object?) e.Value)));
    }

    private static void WriteMapPairs(MemoryStream stream, IEnumerable<(object key, object? value)> pairs) {
        var list = pairs.ToList();
        // Erlang maps cannot hold duplicate keys: binary_to_term rejects a
        // MAP_EXT whose keys repeat, which would crash the reader on load.
        // Source data does produce repeated keys (animation keyframes reuse
        // names), so keep the first occurrence of each key and drop the rest.
        list = list
            .Select((pair, index) => (pair, index))
            .GroupBy(entry => entry.pair.key)
            .Select(group => group.First())
            .OrderBy(entry => entry.index)
            .Select(entry => entry.pair)
            .ToList();

        // OTP 28 encodes maps as tag 116 with a uint32 arity and rejects the
        // legacy uint16 form, even without [:safe]. Match that layout since
        // ms2ex runs on modern OTP.
        stream.WriteByte(SMALL_MAP_EXT);
        WriteUInt32BE(stream, (uint) list.Count);

        foreach ((object key, object? value) in list) {
            EncodeValue(stream, key);
            EncodeValue(stream, value);
        }
    }

    private static void WriteUInt16BE(MemoryStream stream, ushort value) {
        Span<byte> buf = stackalloc byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(buf, value);
        stream.Write(buf);
    }

    private static void WriteUInt32BE(MemoryStream stream, uint value) {
        Span<byte> buf = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(buf, value);
        stream.Write(buf);
    }
}
