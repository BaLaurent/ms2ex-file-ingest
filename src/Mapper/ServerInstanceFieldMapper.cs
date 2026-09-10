using Maple2.File.Ingest.Etf;
using Maple2.File.IO;
using Maple2.File.Parser;
using Maple2.File.Parser.Xml.Table.Server;
using System.Text.RegularExpressions;
using static Maple2.File.Ingest.Projection.Doc;

namespace Maple2.File.Ingest.Mapper;

/// <summary>
/// Projects the instance field table (Server.m2d table/Server/InstanceField.xml)
/// into one ETF document keyed by map id. ms2ex allocates a private field
/// instance per entry for solo maps (tutorials, quest instances) and shares
/// one field per channel for every other map.
/// </summary>
public sealed class ServerInstanceFieldMapper {
    // acronym-aware snake_case (channelScale -> channel_scale), matching the
    // constants projection
    private static readonly Regex WordBoundary = new("([a-z0-9])([A-Z])", RegexOptions.Compiled);

    private static readonly Regex AcronymBoundary = new("([A-Za-z0-9])([A-Z][a-z])", RegexOptions.Compiled);

    private readonly ServerTableParser parser;

    public ServerInstanceFieldMapper(M2dReader xmlReader) {
        parser = new ServerTableParser(xmlReader);
    }

    public EtfMap InstanceFields() {
        var fields = new EtfMap();

        foreach ((int instanceId, InstanceField instanceField) in parser.ParseInstanceField()) {
            foreach (int fieldId in instanceField.fieldIDs) {
                fields.Add(fieldId, new EtfMap {
                    { A("type"), A(Snake(instanceField.instanceType.ToString())) },
                    { A("instance_id"), instanceId },
                    { A("pool_count"), instanceField.poolCount },
                    { A("max_count"), instanceField.maxCount },
                    { A("save_field"), instanceField.isSaveField },
                    { A("npc_stat_factor_id"), instanceField.npcStatFactorID },
                });
            }
        }

        return fields;
    }

    private static string Snake(string name) =>
        AcronymBoundary.Replace(WordBoundary.Replace(name, "$1_$2"), "$1_$2")
        .ToLowerInvariant();
}
