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
            // at the keyframe their point name resolves to
            var keys = new EtfMap();
            foreach (AnimationKey key in sequence.Keys) {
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
