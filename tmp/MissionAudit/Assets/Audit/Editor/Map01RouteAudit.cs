using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ShadowVale.Map01;
using Unity.AI.Navigation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class Map01RouteAudit
{
    public static void Check()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 1.unity");
        var all = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        var layout = UnityEngine.Object.FindFirstObjectByType<Map01RescueLayout>();
        if (!layout) layout = Resources.Load<Map01RescueLayout>("Rescue/Map01RescueLayout");
        var operations = UnityEngine.Object.FindFirstObjectByType<Map01OperationsLayout>();
        if (!operations) operations = Resources.Load<Map01OperationsLayout>("Story/Map01Operations");
        var extraction = all.Select(t=>t.GetComponent<Map01Extraction>()).FirstOrDefault(e=>e);
        var mission = UnityEngine.Object.FindFirstObjectByType<Map01Mission>();
        var startingPoint = all.Single(t => t.name == "A_PlayerStart").position;
        Debug.Log($"AUDIT mission {mission}, rescue {layout}, operations {operations}, door {operations?.doorApproach}, handoff {operations?.handoff}, radio {operations?.radioApproach}, extraction {extraction}");
        var paths = new List<(string name, Vector3 from, Vector3 to)>
        {
            ("Base to captive", startingPoint, mission.hung.position),
            ("Captive to shelter", mission.hung.position, layout.shelterDoor.position),
            ("Shelter to C1", layout.shelterDoor.position, operations.doorApproach.position),
            
            ("C1 exterior to shelter handoff", operations.doorApproach.position, operations.handoff.position),
            ("Handoff to C2", operations.handoff.position, operations.radioApproach.position),
            ("C2 to C3", operations.radioApproach.position, (operations.commanderPost ?? all.Single(t=>t.name=="C3_MissionAnchor")).position),
            ("C3 to extraction", (operations.commanderPost ?? all.Single(t=>t.name=="C3_MissionAnchor")).position, (extraction ? extraction.ObjectivePosition : new Vector3(-.85f,1.48f,87f)))
        };
        for (int i = 0; i < layout.patrolRoutes.Length; i++)
        {
            var patrol = layout.patrolRoutes[i];
            if (!patrol || patrol.childCount == 0) continue;
            paths.Add(($"Rescue guard {i+1} to patrol", layout.guardPosts[i].position, patrol.GetChild(0).position));
            for (int j = 0; j < patrol.childCount; j++)
                paths.Add(($"Rescue guard {i+1} patrol leg {j+1}", patrol.GetChild(j).position,
                    patrol.GetChild((j + 1) % patrol.childCount).position));
        }
        foreach (var surface in UnityEngine.Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None))
        {
            surface.RemoveData();
            surface.AddData();
        }
        Physics.SyncTransforms();

        var report = new List<string>();
        foreach (var item in paths)
        {
            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(item.from, out var a, 3, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(item.to, out var b, 3, NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) ||
                path.status != NavMeshPathStatus.PathComplete)
            {
                report.Add($"{item.name} - incomplete route from {item.from} to {item.to}");
                continue;
            }
            float length = 0;
            int probes = 0, missing = 0;
            var critical = new List<string>();
            var corners = path.corners;
            for (int i = 1; i < corners.Length; i++)
            {
                float segment = Vector3.Distance(corners[i - 1],corners[i]);
                int count = Mathf.CeilToInt(segment/.33f);
                length += segment;
                for (int j = 1; j <= count; j++)
                {
                    var probe = Vector3.Lerp(corners[i - 1],corners[i], j/(float)count);
                    if (NavMesh.SamplePosition(probe, out var node,.55f,NavMesh.AllAreas)) probe = node.position;
                    probes++;
                    if (!Physics.Raycast(probe+Vector3.up*1.1f,Vector3.down,2.2f,
                        -1, QueryTriggerInteraction.Ignore))
                    {
                        missing++;
                        if (critical.Count < 8) {
                            var hits = Physics.RaycastAll(probe+Vector3.up*5,Vector3.down,12,-1,QueryTriggerInteraction.Ignore);
                            var floor=string.Join(", ", hits.OrderBy(h=>Mathf.Abs(h.point.y-probe.y)).Take(3).Select(h=>$"{h.collider.name} {h.point.y:F2}"));
                            critical.Add($"{probe} [{floor}]");
                        }
                    }
                }
            }
            report.Add($"{item.name} - {length:F1} m, {probes} probes, {missing} without ground within tolerance. " +
                $"Snap from {Vector3.Distance(item.from,a.position):F2} m, to {Vector3.Distance(item.to,b.position):F2} m. {string.Join(" ",critical)}");
        }
        File.WriteAllLines("route-audit.txt",report);
    }
}




