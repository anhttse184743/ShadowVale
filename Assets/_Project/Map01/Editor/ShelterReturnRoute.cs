using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace ShadowVale.Map01.Editor
{
    /// <summary>
    /// 09/12: the mangrove terrain pass (23624a4c, 05/12) sank "A — underground friendly shelter" from y 0.12 to -3.53,
    /// but the shelter markers in Map01RescueLayout.prefab kept their old heights. Path() samples NavMesh within 3 m,
    /// so the doorway (y .21) landed on the earth roof (y .56) instead of the floor (y -3.44) and the return cutscene
    /// walked Hùng and Nam over the bunker. This puts every shelter marker back on the lowest NavMesh beneath it and
    /// checks the route stays on the floor. Idempotent: markers already on the floor are left where they are.
    /// </summary>
    public static class ShelterReturnRoute
    {
        public const string ScenePath="Assets/_Project/Scenes/Maps/Map 1.unity";
        public const string LayoutPrefab="Assets/Resources/Rescue/Map01RescueLayout.prefab";
        public const string ShelterName="A — underground friendly shelter";
        /// <summary>Shelter root height the original rescue markers (RescueMissionSetup) were placed for.</summary>
        public const float AuthoredShelterY=.12f;

        /// <summary>How far the shelter has moved since the rescue markers were authored (zero before 05/12).</summary>
        public static Vector3 ShelterOffset()
        {
            var shelter=GameObject.Find(ShelterName);
            if(shelter==null)throw new Exception("Open Map 1: "+ShelterName+" not found.");
            return Vector3.up*(shelter.transform.position.y-AuthoredShelterY);
        }

        [MenuItem("ShadowVale/Rescue/Ha moc duong ve ham xuong san ham")]
        public static void Run()
        {
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.path!=ScenePath)scene=EditorSceneManager.OpenScene(ScenePath);
            var log=new StringBuilder();
            float drop=ShelterOffset().y;
            log.AppendLine($"Shelter offset since the markers were authored: {drop:F2} m");

            var root=PrefabUtility.LoadPrefabContents(LayoutPrefab);
            try{
                var layout=root.GetComponent<Map01RescueLayout>();
                int moved=0;
                foreach(var marker in Markers(layout)){
                    var from=marker.position;
                    var floor=LowestNavMeshBelow(from);
                    float change=floor.y-from.y;
                    if(Mathf.Abs(change)<.45f){log.AppendLine($"keep  {marker.name} {from:F2}");continue;}
                    // Only accept the shelter's own move; anything else means the floor search found the wrong surface.
                    if(Mathf.Abs(change-drop)>.5f)throw new Exception($"{marker.name}: floor {floor:F2} is {change:F2} m away, shelter moved {drop:F2} m.");
                    marker.position=new Vector3(from.x,floor.y,from.z);moved++;
                    log.AppendLine($"move  {marker.name} {from:F2} -> {marker.position:F2}");
                }
                if(moved>0)PrefabUtility.SaveAsPrefabAsset(root,LayoutPrefab);
                log.AppendLine($"Moved {moved} marker(s).");
            }finally{PrefabUtility.UnloadPrefabContents(root);}

            // Check the live scene instance (it has no overrides on these markers, so it follows the prefab).
            var live=UnityEngine.Object.FindFirstObjectByType<Map01RescueLayout>();
            var problems=Check(live,log);
            Directory.CreateDirectory("Logs/ShelterReturnRoute");
            File.WriteAllText("Logs/ShelterReturnRoute/fix.txt",log.ToString());
            Debug.Log("SHELTER_RETURN_ROUTE\n"+log);
            if(problems>0)throw new Exception(problems+" shelter route problem(s); see Logs/ShelterReturnRoute/fix.txt");
        }

        static IEnumerable<Transform> Markers(Map01RescueLayout layout)=>
            new[]{layout.shelterDoor,layout.safeEntry,layout.reportPoint}.Concat(layout.shelterRun).Where(t=>t!=null).Distinct();

        /// <summary>Lowest NavMesh point in the column under a marker (within 8 m), ignoring roofs above it.</summary>
        static Vector3 LowestNavMeshBelow(Vector3 p)
        {
            Vector3? best=null;
            for(float y=p.y+.5f;y>=p.y-8;y-=.25f)
                if(NavMesh.SamplePosition(new Vector3(p.x,y,p.z),out var hit,.3f,NavMesh.AllAreas)
                    &&new Vector2(hit.position.x-p.x,hit.position.z-p.z).sqrMagnitude<.35f*.35f
                    &&(best==null||hit.position.y<best.Value.y))best=hit.position;
            if(best==null)throw new Exception("No NavMesh under marker at "+p);
            return best.Value;
        }

        static int Check(Map01RescueLayout layout,StringBuilder log)
        {
            int problems=0;
            var floor=GameObject.Find(ShelterName).GetComponentsInChildren<Collider>().First(c=>c.name=="Floor").bounds;
            log.AppendLine($"Shelter floor top {floor.max.y:F2}, x {floor.min.x:F1}..{floor.max.x:F1}, z {floor.min.z:F1}..{floor.max.z:F1}");
            bool Inside(Vector3 p)=>p.x>floor.min.x&&p.x<floor.max.x&&p.z>floor.min.z&&p.z<floor.max.z;
            var run=layout.shelterRun;
            for(int i=1;i<run.Length;i++){
                var path=Map01Rescue.Path(run[i-1].position,run[i].position);
                if(path.Length<2){log.AppendLine($"FAIL  {run[i-1].name} -> {run[i].name}: no complete path");problems++;continue;}
                var high=path.Where(c=>Inside(c)&&c.y>floor.max.y+.8f).ToArray();
                if(high.Length>0){log.AppendLine($"FAIL  {run[i-1].name} -> {run[i].name}: over the roof at {high[0]:F2}");problems++;}
                else log.AppendLine($"PASS  {run[i-1].name} -> {run[i].name}: {string.Join(" ",path.Select(c=>c.ToString("F2")))}");
            }
            if(layout.escortTrail!=null&&layout.escortTrail.Length>0){
                var last=layout.escortTrail[layout.escortTrail.Length-1];
                var tail=Map01Rescue.Path(last,layout.shelterDoor.position);
                if(tail.Length<2){log.AppendLine($"FAIL  escort trail end {last:F2} does not reach the door");problems++;}
                else log.AppendLine($"PASS  escort trail end {last:F2} -> door {layout.shelterDoor.position:F2}");
            }
            if(!NavMesh.SamplePosition(layout.shelterDoor.position,out var door,.5f,NavMesh.AllAreas)){log.AppendLine("FAIL  door is not on the ground");problems++;}
            else if(Vector3.Distance(door.position,layout.shelterDoor.position)>layout.doorRadius*.5f){log.AppendLine("FAIL  door trigger too far above the ground");problems++;}
            return problems;
        }
    }
}
