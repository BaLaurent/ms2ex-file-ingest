using static Maple2.File.Ingest.Projection.Doc;
using Maple2.File.Ingest.Etf;
using Maple2.Model.Metadata;

namespace Maple2.File.Ingest.Projection;

public static class QuestProjection {
    public static EtfMap Project(QuestMetadata quest) {
        var doc = new EtfMap();
        doc.Add(A("id"), (long) quest.Id);
        doc.Add(A("name"), quest.Name ?? string.Empty);
        doc.Add(A("basic"), ProjectBasic(quest.Basic));
        doc.Add(A("require"), ProjectRequire(quest.Require));
        doc.Add(A("accept_reward"), ProjectReward(quest.AcceptReward));
        doc.Add(A("complete_reward"), ProjectReward(quest.CompleteReward));
        doc.Add(A("remote_accept"), ProjectRemoteAccept(quest.RemoteAccept));
        doc.Add(A("remote_complete"), ProjectRemoteComplete(quest.RemoteComplete));
        doc.Add(A("go_to_npc"), ProjectGoToNpc(quest.GoToNpc));
        doc.Add(A("go_to_dungeon"), ProjectGoToDungeon(quest.GoToDungeon));
        doc.Add(A("dispatch"), ProjectDispatch(quest.Dispatch));
        doc.Add(A("mentoring"), ProjectMentoring(quest.Mentoring));
        doc.Add(A("summon_portal"), ProjectSummonPortal(quest.SummonPortal));
        doc.Add(A("event_mission_type"), A(ToSnake(quest.EventMissionType.ToString())));
        doc.Add(A("conditions"), List(quest.Conditions, ProjectCondition));
        return doc;
    }

    public static EtfMap Index(IEnumerable<QuestMetadata> quests) {
        List<QuestMetadata> sorted = quests.OrderBy(quest => quest.Id).ToList();

        var doc = new EtfMap();
        doc.Add(A("ids"), List(sorted, quest => (object?) (long) quest.Id));
        doc.Add(A("auto_start_ids"), List(sorted.Where(quest => quest.Basic.AutoStart), quest => (object?) (long) quest.Id));
        doc.Add(A("by_npc"), GroupByNpc(sorted));
        doc.Add(A("by_type"), GroupByType(sorted));
        doc.Add(A("by_chapter"), GroupByChapter(sorted));
        return doc;
    }

    private static EtfMap ProjectBasic(QuestMetadataBasic basic) {
        var doc = new EtfMap();
        doc.Add(A("chapter_id"), (long) basic.ChapterId);
        doc.Add(A("type"), A(ToSnake(basic.Type.ToString())));
        doc.Add(A("account"), (long) basic.Account);
        doc.Add(A("standard_level"), (long) basic.StandardLevel);
        doc.Add(A("forfeitable"), basic.Forfeitable);
        doc.Add(A("event_tag"), basic.EventTag);
        doc.Add(A("auto_start"), basic.AutoStart);
        doc.Add(A("disabled"), basic.Disabled);
        doc.Add(A("use_postbox"), basic.UsePostbox);
        doc.Add(A("start_npc"), (long) basic.StartNpc);
        doc.Add(A("complete_npc"), (long) basic.CompleteNpc);
        doc.Add(A("complete_maps"), List(basic.CompleteMaps ?? [], mapId => (object?) (long) mapId));
        doc.Add(A("progress_maps"), List(basic.ProgressMaps ?? [], mapId => (object?) (long) mapId));
        return doc;
    }

    private static EtfMap ProjectRequire(QuestMetadataRequire require) {
        var doc = new EtfMap();
        doc.Add(A("level"), (long) require.Level);
        doc.Add(A("max_level"), (long) require.MaxLevel);
        doc.Add(A("job"), List(require.Job, job => (object?) A(ToSnake(job.ToString()))));
        doc.Add(A("quest"), List(require.Quest, id => (object?) (long) id));
        doc.Add(A("selectable_quest"), List(require.SelectableQuest, id => (object?) (long) id));
        doc.Add(A("achievement"), (long) require.Achievement);

        var unrequired = new EtfMap();
        unrequired.Add(A("id"), (long) require.UnrequiredAchievement.Item1);
        unrequired.Add(A("grade"), (long) require.UnrequiredAchievement.Item2);
        doc.Add(A("unrequired_achievement"), unrequired);

        doc.Add(A("gear_score"), (long) require.GearScore);
        return doc;
    }

    private static EtfMap ProjectReward(QuestMetadataReward reward) {
        var doc = new EtfMap();
        doc.Add(A("meso"), (long) reward.Meso);
        doc.Add(A("exp"), (long) reward.Exp);
        doc.Add(A("relative_exp"), A(ToSnake(reward.RelativeExp.ToString())));
        doc.Add(A("guild_fund"), (long) reward.GuildFund);
        doc.Add(A("guild_exp"), (long) reward.GuildExp);
        doc.Add(A("guild_coin"), (long) reward.GuildCoin);
        doc.Add(A("mentee_coin"), (long) reward.MenteeCoin);
        doc.Add(A("mission_point"), (long) reward.MissionPoint);
        doc.Add(A("treva"), (long) reward.Treva);
        doc.Add(A("rue"), (long) reward.Rue);
        doc.Add(A("essential_items"), List(reward.EssentialItem, ProjectRewardItem));
        doc.Add(A("essential_job_items"), List(reward.EssentialJobItem, ProjectRewardItem));
        doc.Add(A("selective_items"), new List<object?>());
        return doc;
    }

    private static EtfMap ProjectRewardItem(QuestMetadataReward.Item item) {
        var doc = new EtfMap();
        doc.Add(A("id"), (long) item.Id);
        doc.Add(A("rarity"), (long) item.Rarity);
        doc.Add(A("amount"), (long) item.Amount);
        return doc;
    }

    private static EtfMap ProjectRemoteAccept(QuestRemoteAccept remoteAccept) {
        var doc = new EtfMap();
        doc.Add(A("type"), A(ToSnake(remoteAccept.Type.ToString())));
        doc.Add(A("map_id"), (long) remoteAccept.MapId);
        return doc;
    }

    private static EtfMap ProjectRemoteComplete(QuestRemoteComplete remoteComplete) {
        var doc = new EtfMap();
        doc.Add(A("type"), A(ToSnake(remoteComplete.Type.ToString())));
        doc.Add(A("map_id"), (long) remoteComplete.MapId);
        doc.Add(A("require_dungeon_clear"), remoteComplete.RequireDungeonClear);
        return doc;
    }

    private static EtfMap ProjectGoToNpc(QuestMetadataGoToNpc goToNpc) {
        var doc = new EtfMap();
        doc.Add(A("enabled"), goToNpc.Enabled);
        doc.Add(A("map_id"), (long) goToNpc.MapId);
        doc.Add(A("portal_id"), (long) goToNpc.PortalId);
        return doc;
    }

    private static EtfMap ProjectGoToDungeon(QuestMetadataGoToDungeon goToDungeon) {
        var doc = new EtfMap();
        doc.Add(A("state"), A(ToSnake(goToDungeon.State.ToString())));
        doc.Add(A("map_id"), (long) goToDungeon.MapId);
        doc.Add(A("instance_id"), (long) goToDungeon.InstanceId);
        return doc;
    }

    private static object? ProjectDispatch(QuestDispatch? dispatch) {
        if (dispatch == null) {
            return null;
        }

        var doc = new EtfMap();
        doc.Add(A("type"), A(ToSnake(dispatch.Type.ToString())));
        doc.Add(A("map_id"), (long) dispatch.MapId);
        doc.Add(A("portal_id"), (long) dispatch.PortalId);
        doc.Add(A("script"), (long) dispatch.Script);
        return doc;
    }

    private static object? ProjectMentoring(QuestMentoringMission? mentoring) {
        if (mentoring == null) {
            return null;
        }

        var doc = new EtfMap();
        doc.Add(A("opening_day"), (long) mentoring.OpeningDay);
        doc.Add(A("season"), (long) mentoring.Season);
        return doc;
    }

    private static object? ProjectSummonPortal(QuestSummonPortal? summonPortal) {
        if (summonPortal == null) {
            return null;
        }

        var doc = new EtfMap();
        doc.Add(A("map_id"), (long) summonPortal.MapId);
        doc.Add(A("portal_id"), (long) summonPortal.PortalId);
        return doc;
    }

    private static EtfMap ProjectCondition(ConditionMetadata condition) {
        var doc = new EtfMap();
        doc.Add(A("type"), A(ToSnake(condition.Type.ToString())));
        doc.Add(A("value"), condition.Value);
        doc.Add(A("codes"), ProjectParameters(condition.Codes));
        doc.Add(A("target"), ProjectParameters(condition.Target));
        doc.Add(A("party_count"), (long) condition.PartyCount);
        doc.Add(A("guild_party_count"), (long) condition.GuildPartyCount);
        return doc;
    }

    private static EtfMap ProjectParameters(ConditionMetadata.Parameters? parameters) {
        var doc = new EtfMap();
        doc.Add(A("strings"), List(parameters?.Strings ?? [], value => (object?) value));
        doc.Add(A("integers"), List(parameters?.Integers ?? [], value => (object?) (long) value));

        if (parameters?.Range == null) {
            doc.Add(A("range"), null);
            return doc;
        }

        var range = new EtfMap();
        range.Add(A("min"), (long) parameters.Range.Value.Min);
        range.Add(A("max"), (long) parameters.Range.Value.Max);
        doc.Add(A("range"), range);
        return doc;
    }

    private static EtfMap GroupByNpc(IEnumerable<QuestMetadata> quests) {
        Dictionary<int, SortedSet<int>> byNpc = new();

        foreach (QuestMetadata quest in quests) {
            AddNpcQuest(byNpc, quest.Basic.StartNpc, quest.Id);
            AddNpcQuest(byNpc, quest.Basic.CompleteNpc, quest.Id);
        }

        var doc = new EtfMap();
        foreach ((int npcId, SortedSet<int> questIds) in byNpc.OrderBy(entry => entry.Key)) {
            doc.Add((long) npcId, List(questIds, questId => (object?) (long) questId));
        }
        return doc;
    }

    private static void AddNpcQuest(Dictionary<int, SortedSet<int>> byNpc, int npcId, int questId) {
        if (npcId <= 0) {
            return;
        }

        if (!byNpc.TryGetValue(npcId, out SortedSet<int>? questIds)) {
            questIds = new SortedSet<int>();
            byNpc[npcId] = questIds;
        }

        questIds.Add(questId);
    }

    private static EtfMap GroupByType(IEnumerable<QuestMetadata> quests) {
        var groups = quests
            .GroupBy(quest => ToSnake(quest.Basic.Type.ToString()))
            .OrderBy(group => group.Key);

        var doc = new EtfMap();
        foreach (IGrouping<string, QuestMetadata> group in groups) {
            doc.Add(A(group.Key), List(group.OrderBy(quest => quest.Id), quest => (object?) (long) quest.Id));
        }
        return doc;
    }

    private static EtfMap GroupByChapter(IEnumerable<QuestMetadata> quests) {
        var groups = quests
            .GroupBy(quest => quest.Basic.ChapterId)
            .OrderBy(group => group.Key);

        var doc = new EtfMap();
        foreach (IGrouping<int, QuestMetadata> group in groups) {
            doc.Add((long) group.Key, List(group.OrderBy(quest => quest.Id), quest => (object?) (long) quest.Id));
        }
        return doc;
    }
}
