using static Maple2.File.Ingest.Projection.Doc;
using Maple2.File.Ingest.Etf;
using Maple2.Model.Metadata;

namespace Maple2.File.Ingest.Projection;

/// <summary>
/// Projects NpcMetadata into the `npc:<id>` document consumed by
/// Ms2ex.Storage.Npcs and field managers.
/// </summary>
public static class NpcProjection {
    public static EtfMap Project(NpcMetadata npc) {
        var doc = new EtfMap();
        doc.Add(A("id"), (long) npc.Id);

        var basic = new EtfMap();
        basic.Add(A("friendly"), (long) npc.Basic.Friendly);
        basic.Add(A("class"), (long) npc.Basic.Class);
        basic.Add(A("level"), (long) npc.Basic.Level);
        doc.Add(A("basic"), basic);

        var model = new EtfMap();
        model.Add(A("name"), npc.Model.Name);
        doc.Add(A("model"), model);

        var stat = new EtfMap();
        stat.Add(A("stats"), StatMap(npc.Stat.Stats, attr => ToSnake(attr.ToString())));
        doc.Add(A("stat"), stat);

        // boss skill entries (FieldAddNpc boss block)
        doc.Add(A("skill"), List(npc.Skill.Entries, entry => {
            var skill = new EtfMap();
            skill.Add(A("id"), (long) entry.Id);
            skill.Add(A("level"), (long) entry.Level);
            return (object?) skill;
        }));

        var dead = new EtfMap();
        // truncated to integer seconds; ms2ex writes it directly into a packet
        dead.Add(A("time"), (long) npc.Dead.Time);
        doc.Add(A("dead"), dead);

        return doc;
    }
}
