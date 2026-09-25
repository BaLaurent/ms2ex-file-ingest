using Maple2.File.Ingest.Etf;
using Maple2.Model.Metadata;

namespace Maple2.File.Ingest.Projection;

public static class AnimationProjection {
    public static EtfMap Project(AnimationMetadata metadata) {
        var doc = new EtfMap();
        doc.Add(A("model"), metadata.Model);

        var sequences = new EtfMap();
        foreach ((string name, AnimationSequenceMetadata sequence) in metadata.Sequences) {
            var seq = new EtfMap();
            seq.Add(A("id"), (long) sequence.Id);
            // natural playback length in seconds; scripted one-shot emotions
            // play for this long before reverting to idle
            seq.Add(A("time"), (double) sequence.Time);
            // named keyframes and their time in seconds: skill attacks fire
            // at the keyframe their point name resolves to. Keyframe names
            // repeat (effect steps fire the same name several times), and a
            // named attack point reads its first occurrence
            var keys = new EtfMap();
            var seenKeys = new HashSet<string>();
            foreach (AnimationKey key in sequence.Keys) {
                if (!seenKeys.Add(key.Name)) {
                    continue;
                }

                keys.Add(A(key.Name), (double) key.Time);
            }

            seq.Add(A("keys"), keys);
            sequences.Add(A(name), seq);
        }

        doc.Add(A("sequences"), sequences);
        return doc;
    }

    private static Atom A(string name) => new(name);
}
