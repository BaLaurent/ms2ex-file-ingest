using System.Xml;
using Maple2.File.IO;
using Maple2.File.IO.Crypto.Common;

namespace Maple2.File.Ingest.Projection;

/// <summary>
/// Extracts "monster gates" from map trigger scripts: spawn points whose
/// mobs, once all dead, drop the map's blocking meshes (e.g. the classic
/// tutorial's steel barrier guarding the exit portal). Consumed by ms2ex as
/// the map document's mob_gates list.
/// </summary>
public static class MobGateExtractor {
    private const string MonsterDeadCondition = "몬스터가죽어있으면";
    private const string SetMeshAction = "메쉬를설정한다";
    private const string GuideEventAction = "GuideEvent";
    private const string HideFlag = "0";

    // Returns spawn point id -> (mesh trigger ids hidden when the release
    // state runs, guide event fired by the release state). Mesh show/hide
    // delays are treated as immediate.
    public static Dictionary<int, (HashSet<int> Meshes, int? GuideEvent)> Extract(M2dReader xmlReader, string xBlock) {
        var gates = new Dictionary<int, (HashSet<int> Meshes, int? GuideEvent)>();

        foreach (PackFileEntry file in xmlReader.Files.Where(f => f.Name.StartsWith($"trigger/{xBlock}/"))) {
            XmlDocument doc = xmlReader.GetXmlDocument(file);

            var statesByName = new Dictionary<string, XmlElement>();
            foreach (XmlElement state in doc.SelectNodes("//state")!.Cast<XmlElement>()) {
                string name = state.GetAttribute("name");
                if (!string.IsNullOrEmpty(name)) statesByName.TryAdd(name, state);
            }

            foreach (XmlElement state in statesByName.Values) {
                foreach (XmlElement condition in state.SelectNodes("condition")!.Cast<XmlElement>()) {
                    if (condition.GetAttribute("name") != MonsterDeadCondition) continue;

                    XmlElement? transition = condition.SelectSingleNode("transition") as XmlElement;
                    string targetName = transition?.GetAttribute("state") ?? string.Empty;
                    if (!statesByName.TryGetValue(targetName, out XmlElement? target)) continue;

                    foreach (int spawnPointId in ParseIds(condition.GetAttribute("arg1"))) {
                        foreach (XmlElement action in target.SelectNodes(".//action")!.Cast<XmlElement>()) {
                            switch (action.GetAttribute("name")) {
                                case SetMeshAction when action.GetAttribute("arg2") == HideFlag:
                                    foreach (int meshId in ParseIds(action.GetAttribute("arg1"))) {
                                        AddMesh(gates, spawnPointId, meshId);
                                    }
                                    break;
                                case GuideEventAction when int.TryParse(action.GetAttribute("eventID"), out int eventId):
                                    SetGuideEvent(gates, spawnPointId, eventId);
                                    break;
                            }
                        }
                    }
                }
            }
        }

        return gates;
    }

    private static void AddMesh(Dictionary<int, (HashSet<int> Meshes, int? GuideEvent)> gates, int spawnPointId, int meshId) {
        if (!gates.TryGetValue(spawnPointId, out var gate)) {
            gate = (new HashSet<int>(), null);
            gates[spawnPointId] = gate;
        }
        gate.Meshes.Add(meshId);
    }

    private static void SetGuideEvent(Dictionary<int, (HashSet<int> Meshes, int? GuideEvent)> gates, int spawnPointId, int eventId) {
        if (!gates.TryGetValue(spawnPointId, out var gate)) {
            gate = (new HashSet<int>(), null);
            gates[spawnPointId] = gate;
        }
        gates[spawnPointId] = (gate.Meshes, eventId);
    }

    private static IEnumerable<int> ParseIds(string raw) {
        foreach (string part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) {
            if (int.TryParse(part, out int id) && id > 0) {
                yield return id;
            }
        }
    }
}
