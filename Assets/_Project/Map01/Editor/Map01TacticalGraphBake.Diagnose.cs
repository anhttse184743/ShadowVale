using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShadowVale.Map01.Editor
{
    public static partial class Map01TacticalGraphBakeDiagnose
    {
        /// <summary>For each C3 cover position: what a chest-high probe in 8 directions hits (any layer), and how big it is.</summary>
        public static void Run()
        {
            EditorSceneManager.OpenScene(Map01TacticalGraphBake.ScenePath, OpenSceneMode.Single);
            var text = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Map01/Resources/" + Map01C3Mission.ResourcePath + ".json");
            var layout = JsonUtility.FromJson<Map01C3Mission.Layout>(text.text);
            var sb = new StringBuilder("[C3CoverProbe]\n");
            var art = GameObject.Find("C3 / Mission art");
            if (art != null)
            {
                var cols = art.GetComponentsInChildren<Collider>(true);
                sb.Append($"C3 art colliders: {cols.Length}; by layer: ")
                  .Append(string.Join(", ", cols.GroupBy(c => LayerMask.LayerToName(c.gameObject.layer)).Select(g => $"{g.Key}={g.Count()}"))).Append('\n');
                sb.Append("enabled: ").Append(cols.Count(c => c.enabled && c.gameObject.activeInHierarchy)).Append(", triggers: ").Append(cols.Count(c => c.isTrigger)).Append('\n');
            }
            else sb.Append("no 'C3 / Mission art'\n");
            for (int i = 0; i + 1 < layout.cover.Length; i += 2)
            {
                float x = layout.cover[i], z = layout.cover[i + 1];
                var down = Physics.RaycastAll(new Vector3(x, 400, z), Vector3.down, 800, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).ToArray();
                float y = down.Length > 0 ? down.Last().point.y : 0;
                foreach (var h in down) if (UnityEngine.AI.NavMesh.SamplePosition(h.point, out var nav, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) { y = nav.position.y; break; }
                sb.Append($"#{i / 2:00} ({x},{z}) y={y:0.00} down=").Append(string.Join("|", down.Select(h => $"{h.collider.name}[{LayerMask.LayerToName(h.collider.gameObject.layer)}]@{h.point.y:0.0}"))).Append('\n');
                var origin = new Vector3(x, y + .7f, z);
                for (int d = 0; d < 8; d++)
                {
                    var dir = Quaternion.Euler(0, d * 45f, 0) * Vector3.forward;
                    if (!Physics.Raycast(origin, dir, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    var b = hit.collider.bounds;
                    bool rend = hit.collider.TryGetComponent<Renderer>(out _);
                    sb.Append($"   {d * 45,3}° {hit.distance:0.00} m {hit.collider.name} [{LayerMask.LayerToName(hit.collider.gameObject.layer)}] {hit.collider.GetType().Name} size {b.size.x:0.0}x{b.size.y:0.0}x{b.size.z:0.0} n.y {hit.normal.y:0.00} renderer {rend}\n");
                }
            }
            System.IO.File.WriteAllText("Temp/c3_cover_probe.txt", sb.ToString());
            Debug.Log(sb.ToString());
        }
    }
}
