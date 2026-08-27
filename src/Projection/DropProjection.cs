using static Maple2.File.Ingest.Projection.Doc;
using Maple2.File.Ingest.Etf;
using Maple2.Model.Metadata;

namespace Maple2.File.Ingest.Projection;

/// <summary>
/// Projects the server-side monster drop tables into `table:` documents
/// consumed by Ms2ex.Storage.Tables.GlobalDropItemBox and
/// Ms2ex.Storage.Tables.IndividualDropItem.
/// </summary>
public static class DropProjection {
    public static EtfMap GlobalDropItemBox(GlobalDropItemBoxTable table) {
        var doc = new EtfMap();

        var dropGroups = new EtfMap();
        foreach ((int boxId, Dictionary<int, IList<GlobalDropItemBoxTable.Group>> groupsByKey) in table.DropGroups) {
            // the inner dict key mirrors the outer box id in the parser; project
            // a flat box -> groups list instead
            var groupDocs = new List<object?>();
            foreach (GlobalDropItemBoxTable.Group group in groupsByKey.Values.SelectMany(groups => groups)) {
                var groupDoc = new EtfMap();
                groupDoc.Add(A("group_id"), (long) group.GroupId);
                groupDoc.Add(A("min_level"), (long) group.MinLevel);
                groupDoc.Add(A("max_level"), (long) group.MaxLevel);
                groupDoc.Add(A("drop_counts"), List(group.DropCounts, dropCount => {
                    var dropCountDoc = new EtfMap();
                    dropCountDoc.Add(A("amount"), (long) dropCount.Amount);
                    dropCountDoc.Add(A("probability"), (long) dropCount.Probability);
                    return (object?) dropCountDoc;
                }));
                groupDoc.Add(A("owner_drop"), group.OwnerDrop);
                groupDoc.Add(A("map_type_condition"), (long) group.MapTypeCondition);
                groupDoc.Add(A("continent_condition"), (long) group.ContinentCondition);
                groupDocs.Add(groupDoc);
            }
            dropGroups.Add(boxId.ToString(), groupDocs);
        }
        doc.Add(A("drop_groups"), dropGroups);

        var items = new EtfMap();
        foreach ((int groupId, IList<GlobalDropItemBoxTable.Item> groupItems) in table.Items) {
            items.Add(groupId.ToString(), List(groupItems, item => {
                var itemDoc = new EtfMap();
                itemDoc.Add(A("id"), (long) item.Id);
                itemDoc.Add(A("min_level"), (long) item.MinLevel);
                itemDoc.Add(A("max_level"), (long) item.MaxLevel);
                itemDoc.Add(A("drop_count"), RangeDoc(item.DropCount));
                itemDoc.Add(A("rarity"), (long) item.Rarity);
                itemDoc.Add(A("weight"), (long) item.Weight);
                itemDoc.Add(A("map_ids"), List(item.MapIds, id => (object?) (long) id));
                itemDoc.Add(A("quest_constraint"), item.QuestConstraint);
                return (object?) itemDoc;
            }));
        }
        doc.Add(A("items"), items);

        var wrapped = new EtfMap();
        wrapped.Add(A("table"), doc);
        return wrapped;
    }

    public static EtfMap IndividualDropItem(IndividualDropItemTable table) {
        var doc = new EtfMap();

        var entries = new EtfMap();
        foreach ((int boxId, IDictionary<int, IndividualDropItemTable.Entry> groupEntries) in table.Entries) {
            var groupDocs = new EtfMap();
            foreach ((int groupId, IndividualDropItemTable.Entry entry) in groupEntries) {
                var entryDoc = new EtfMap();
                entryDoc.Add(A("group_id"), (long) entry.GroupId);
                entryDoc.Add(A("smart_drop_rate"), (long) entry.SmartDropRate);
                entryDoc.Add(A("drop_counts"), List(entry.DropCounts, dropCount => {
                    var dropCountDoc = new EtfMap();
                    dropCountDoc.Add(A("count"), (long) dropCount.Count);
                    dropCountDoc.Add(A("probability"), (long) dropCount.Probability);
                    return (object?) dropCountDoc;
                }));
                entryDoc.Add(A("min_level"), (long) entry.MinLevel);
                entryDoc.Add(A("server_drop"), entry.ServerDrop);
                entryDoc.Add(A("smart_gender"), entry.SmartGender);
                entryDoc.Add(A("items"), List(entry.Items, item => {
                    var itemDoc = new EtfMap();
                    itemDoc.Add(A("ids"), List(item.Ids, id => (object?) (long) id));
                    itemDoc.Add(A("announce"), item.Announce);
                    itemDoc.Add(A("proper_job_weight"), (long) item.ProperJobWeight);
                    itemDoc.Add(A("improper_job_weight"), (long) item.ImproperJobWeight);
                    itemDoc.Add(A("weight"), (long) item.Weight);
                    itemDoc.Add(A("drop_count"), RangeDoc(item.DropCount));
                    itemDoc.Add(A("rarities"), List(item.Rarities, rarity => {
                        var rarityDoc = new EtfMap();
                        rarityDoc.Add(A("probability"), (long) rarity.Probability);
                        rarityDoc.Add(A("grade"), (long) rarity.Grade);
                        return (object?) rarityDoc;
                    }));
                    itemDoc.Add(A("enchant_level"), (long) item.EnchantLevel);
                    itemDoc.Add(A("socket_data_id"), (long) item.SocketDataId);
                    itemDoc.Add(A("deduct_trade_count"), item.DeductTradeCount);
                    itemDoc.Add(A("deduct_repack_limit"), item.DeductRepackLimit);
                    itemDoc.Add(A("bind"), item.Bind);
                    itemDoc.Add(A("disable_break"), item.DisableBreak);
                    itemDoc.Add(A("map_ids"), List(item.MapIds, id => (object?) (long) id));
                    itemDoc.Add(A("quest_id"), (long) item.QuestId);
                    return (object?) itemDoc;
                }));
                groupDocs.Add(groupId.ToString(), entryDoc);
            }
            entries.Add(boxId.ToString(), groupDocs);
        }
        doc.Add(A("entries"), entries);

        var wrapped = new EtfMap();
        wrapped.Add(A("table"), doc);
        return wrapped;
    }

    private static EtfMap RangeDoc(GlobalDropItemBoxTable.Range<int> range) {
        var doc = new EtfMap();
        doc.Add(A("min"), Convert.ToInt64(range.Min));
        doc.Add(A("max"), Convert.ToInt64(range.Max));
        return doc;
    }

    private static EtfMap RangeDoc(IndividualDropItemTable.Range<int> range) {
        var doc = new EtfMap();
        doc.Add(A("min"), Convert.ToInt64(range.Min));
        doc.Add(A("max"), Convert.ToInt64(range.Max));
        return doc;
    }
}