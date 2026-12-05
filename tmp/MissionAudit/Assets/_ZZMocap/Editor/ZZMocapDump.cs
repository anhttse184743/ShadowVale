using System.IO;
using System.Linq;
using System.Text;
using ShadowVale.Map01;
using UnityEditor;
using UnityEngine;

namespace ShadowVale.Editor
{
    // TAM (Claude 28/11): facts about the current pistol/knife data before the mocap rebuild. Delete after use.
    public static class ZZMocapDump
    {
        public static void Run()
        {
            var log = new StringBuilder();
            var d = Resources.Load<NamMotionData>("Characters/NamMotionV3");
            log.AppendLine($"frames {d.frames} bones {d.bones.Length}: {string.Join(",", d.bones.Select(b => b.name))}");
            foreach (var c in d.clips) log.AppendLine($"clip {c.id} '{c.label}' {c.start}-{c.end} prop {c.prop}");
            foreach (var p in d.props) log.AppendLine($"prop {p.key} prefab {(p.prefab ? p.prefab.name : "-")} parts {string.Join(",", p.parts.Select(x => x.track.name))}");
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab"));
            foreach (var mb in go.GetComponentsInChildren<Behaviour>(true)) mb.enabled = false;
            var a = go.GetComponentInChildren<Animator>();
            var map = a.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            var bones = d.bones.Select(t => map[t.name]).ToArray();
            Transform R = map["RightHand"], Lh = map["LeftHand"], H = map["Hips"];
            var pistol = d.FindProp("Pistol"); var knife = d.FindProp("Knife");
            var k54 = Resources.Load<Map01PistolAnimationData>("Weapons/K54V12");
            var gun = (GameObject)Object.Instantiate(k54.prefab); var muzzle = gun.GetComponentsInChildren<Transform>(true).First(t => t.name == "K54_Muzzle");
            log.AppendLine($"K54 muzzle local {muzzle.position.ToString("F4")} (gun root at origin), muzzle fwd {muzzle.forward.ToString("F3")}");
            var kn = (GameObject)Object.Instantiate(knife.prefab);
            var rs = kn.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
            log.AppendLine($"knife bounds centre {bb.center.ToString("F4")} size {bb.size.ToString("F4")}");
            foreach (var id in new[] { "pistol_carry", "pistol_aim", "pistol_aim_walk", "pistol_walk", "pistol_fire", "knife_idle", "knife_walk", "knife_run", "knife_crouch", "pistol_run", "pistol_crouch" })
            {
                var c = d.Find(id); if (c == null) { log.AppendLine(id + " missing"); continue; }
                int f = c.start;
                for (int i = 0; i < bones.Length; i++) d.bones[i].At(f).Apply(bones[i]);
                var g = Matrix4x4.TRS(R.position, R.rotation, Vector3.one) * NamMotionData.Matrix(pistol.root.At(f));
                var km = Matrix4x4.TRS(R.position, R.rotation, Vector3.one) * NamMotionData.Matrix(knife.root.At(f));
                Vector3 gf = g.MultiplyVector(muzzle.position).normalized;
                Vector3 kc = km.MultiplyPoint(bb.center);
                var lInGun = g.inverse * Matrix4x4.TRS(Lh.position, Lh.rotation, Vector3.one);
                log.AppendLine($"{id}@{f}: hands {(R.position - Lh.position).magnitude * 100:F1} cm, R hand rel hips {(R.position - H.position).ToString("F3")} L {(Lh.position - H.position).ToString("F3")}, barrel dir {gf.ToString("F2")}, knife centre rel hips {(kc - H.position).ToString("F3")} dir {(kc - R.position).normalized.ToString("F2")}");
                log.AppendLine($"   pistol root {pistol.root.At(f).position.ToString("F4")} {pistol.root.At(f).rotation.eulerAngles.ToString("F1")} | knife root {knife.root.At(f).position.ToString("F4")} {knife.root.At(f).rotation.eulerAngles.ToString("F1")} | L in gun {((Vector3)lInGun.GetColumn(3)).ToString("F3")} {lInGun.rotation.eulerAngles.ToString("F1")}");
            }
            Directory.CreateDirectory("Logs/ZZMocap"); File.WriteAllText("Logs/ZZMocap/dump.txt", log.ToString());
            EditorApplication.Exit(0);
        }
    }
}
