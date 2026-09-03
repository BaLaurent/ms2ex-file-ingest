using Maple2.File.Ingest.Etf;
using Maple2.Model.Metadata;
using static Maple2.File.Ingest.Projection.Doc;

namespace Maple2.File.Ingest.Projection;

public static class AchievementProjection {
    public static EtfMap Project(AchievementMetadata achievement) {
        var grades = new EtfMap();
        foreach ((int grade, AchievementMetadataGrade metadata) in achievement.Grades) {
            var condition = new EtfMap();
            condition.Add(A("type"), A(ToSnake(metadata.Condition.Type.ToString())));
            condition.Add(A("value"), metadata.Condition.Value);
            condition.Add(A("codes"), ProjectParameters(metadata.Condition.Codes));
            condition.Add(A("target"), ProjectParameters(metadata.Condition.Target));

            var gradeDoc = new EtfMap();
            gradeDoc.Add(A("condition"), condition);
            gradeDoc.Add(A("reward"), ProjectReward(metadata.Reward));
            grades.Add(grade.ToString(), gradeDoc);
        }

        var result = new EtfMap();
        result.Add(A("id"), (long) achievement.Id);
        result.Add(A("name"), achievement.Name ?? string.Empty);
        result.Add(A("account_wide"), achievement.AccountWide);
        result.Add(A("category"), (long) achievement.Category);
        result.Add(A("grades"), grades);
        return result;
    }

    public static EtfMap Index(IEnumerable<AchievementMetadata> achievements) {
        var byCondition = new Dictionary<string, List<long>>();

        foreach (AchievementMetadata achievement in achievements) {
            foreach (AchievementMetadataGrade grade in achievement.Grades.Values) {
            string type = ToSnake(grade.Condition.Type.ToString());
                if (!byCondition.TryGetValue(type, out List<long>? ids)) {
                    ids = byCondition[type] = [];
                }

                if (!ids.Contains(achievement.Id)) {
                    ids.Add(achievement.Id);
                }
            }
        }

        var result = new EtfMap();
        foreach ((string conditionType, List<long> ids) in byCondition) {
            result.Add(A(conditionType), List(ids.Order(), id => (object?) id));
        }

        return result;
    }

    private static object? ProjectReward(AchievementMetadataReward? reward) {
        if (reward is null) {
            return null;
        }

        var result = new EtfMap();
        result.Add(A("type"), A(ToSnake(reward.Type.ToString())));
        result.Add(A("code"), (long) reward.Code);
        result.Add(A("value"), (long) reward.Value);
        result.Add(A("rank"), (long) reward.Rank);
        return result;
    }

    private static EtfMap ProjectParameters(ConditionMetadata.Parameters? parameters) {
        var result = new EtfMap();
        result.Add(A("strings"), List(parameters?.Strings ?? [], value => (object?) value));
        result.Add(A("integers"), List(parameters?.Integers ?? [], value => (object?) (long) value));

        if (parameters?.Range is null) {
            result.Add(A("range"), null);
            return result;
        }

        var range = new EtfMap();
        range.Add(A("min"), (long) parameters.Range.Value.Min);
        range.Add(A("max"), (long) parameters.Range.Value.Max);
        result.Add(A("range"), range);
        return result;
    }
}