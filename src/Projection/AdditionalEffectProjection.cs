using static Maple2.File.Ingest.Projection.Doc;
using Maple2.File.Ingest.Etf;
using Maple2.Model.Enum;
using Maple2.Model.Metadata;

namespace Maple2.File.Ingest.Projection;

/// <summary>
/// Projects AdditionalEffectMetadata into `additional-effect:<id>_<level>`
/// documents consumed by Ms2ex.Types.Buff.
/// </summary>
public static class AdditionalEffectProjection {
    public static (string Id, EtfMap Doc) Project(AdditionalEffectMetadata effect) {
        var doc = new EtfMap();
        doc.Add(A("id"), (long) effect.Id);
        doc.Add(A("level"), (long) effect.Level);

        var property = new EtfMap();
        property.Add(A("max_count"), (long) effect.Property.MaxCount);
        property.Add(A("duration_tick"), (long) effect.Property.DurationTick);
        property.Add(A("interval_tick"), (long) effect.Property.IntervalTick);
        doc.Add(A("property"), property);

        // ms2ex compares reset_condition against the PersistEndTick constant
        doc.Add(A("reset_condition"), (long) effect.Property.ResetCondition);
        doc.Add(A("persist_end_tick"), (long) BuffResetCondition.PersistEndTick);

        var update = new EtfMap();
        update.Add(A("reset_cooldown"), effect.Update.ResetCooldown.Select(id => (long) id));
        doc.Add(A("update"), update);

        if (effect.Shield != null) {
            var shield = new EtfMap();
            shield.Add(A("hp_value"), (long) effect.Shield.HpValue);
            shield.Add(A("hp_by_target_max_hp"), (double) effect.Shield.HpByTargetMaxHp);
            doc.Add(A("shield"), shield);
        } else {
            doc.Add(A("shield"), null);
        }

        // full status values so buffs can modify player stats
        var status = new EtfMap();
        status.Add(A("values"), StatMap(effect.Status.Values, attr => ToSnake(attr.ToString())));
        status.Add(A("rates"), StatMap(effect.Status.Rates, attr => ToSnake(attr.ToString())));
        status.Add(A("special_values"), StatMap(effect.Status.SpecialValues, attr => ToSnake(attr.ToString())));
        status.Add(A("special_rates"), StatMap(effect.Status.SpecialRates, attr => ToSnake(attr.ToString())));
        doc.Add(A("status"), status);

        if (effect.Recovery != null) {
            var recovery = new EtfMap();
            recovery.Add(A("recovery_rate"), (double) effect.Recovery.RecoveryRate);
            recovery.Add(A("hp_value"), (long) effect.Recovery.HpValue);
            recovery.Add(A("hp_rate"), (double) effect.Recovery.HpRate);
            recovery.Add(A("sp_value"), (long) effect.Recovery.SpValue);
            recovery.Add(A("sp_rate"), (double) effect.Recovery.SpRate);
            recovery.Add(A("ep_value"), (long) effect.Recovery.EpValue);
            recovery.Add(A("ep_rate"), (double) effect.Recovery.EpRate);
            recovery.Add(A("disable_crit"), effect.Recovery.DisableCrit);
            doc.Add(A("recovery"), recovery);
        } else {
            doc.Add(A("recovery"), null);
        }

        return ($"{effect.Id}_{effect.Level}", doc);
    }
}
