using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ShadowVale.Map01
{
    // TAM (Claude 28/11, trial for the mocap video only): elbow corrective shapes built at run time on COPIES of Nam's meshes,
    // the "mitred tubes" of ZZElbowMiter worked out in mesh (bind) space; each frame the elbow's bend fades them in.
    // Skin on the upper-arm side keeps the upper arm's shape, on the forearm side the forearm's; skin that crosses the
    // bisector plane of the two bones is laid onto it (half on the crease side). Delete after use.
    [DefaultExecutionOrder(9500)]
    public sealed class ZzElbowCorrective : MonoBehaviour
    {
        static readonly float[] Bends = { 55f, 110f };
        const float Soft = .025f;
        sealed class Arm { public string side; public Transform U, M, H; public float restBend; public List<(SkinnedMeshRenderer sk, int shape)> shapes = new(); }
        readonly List<Arm> arms = new();
        public string Report = "";

        void Awake()
        {
            var map = GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            foreach (var side in new[] { "Right", "Left" })
            {
                if (!map.TryGetValue(side + "Arm", out var U) || !map.TryGetValue(side + "ForeArm", out var M) || !map.TryGetValue(side + "Hand", out var H)) continue;
                var arm = new Arm { side = side, U = U, M = M, H = H };
                foreach (var sk in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    int n = Build(sk, arm); if (n > 0) { Report += $"{side} {sk.name}: {n} dinh; "; }
                }
                arms.Add(arm);
            }
        }

        int Build(SkinnedMeshRenderer sk, Arm arm)
        {
            var bones = sk.bones; int iU = System.Array.IndexOf(bones, arm.U), iM = System.Array.IndexOf(bones, arm.M), iH = System.Array.IndexOf(bones, arm.H);
            if (iU < 0 || iM < 0 || iH < 0) return 0;
            var src = sk.sharedMesh; var mesh = src.name.EndsWith(" cs") ? src : Instantiate(src); mesh.name = src.name.Replace(" cs", "") + " cs";
            var bind = mesh.bindposes; Vector3 U0 = bind[iU].inverse.GetColumn(3), E0 = bind[iM].inverse.GetColumn(3), H0 = bind[iH].inverse.GetColumn(3);
            Vector3 dU0 = (E0 - U0).normalized, dF0 = (H0 - E0).normalized; var hinge = Vector3.Cross(dU0, dF0).normalized;
            arm.restBend = Vector3.Angle(dU0, dF0);
            var n0 = (dU0 + dF0).normalized; var front0 = Vector3.ProjectOnPlane(dF0 - dU0, n0).normalized;
            var fore = bones.Select(b => b != null && (b == arm.M || b.IsChildOf(arm.M))).ToArray();
            bool armBone(int i) => i == iU || fore[i];
            var per = mesh.GetBonesPerVertex().ToArray(); var all = mesh.GetAllBoneWeights().ToArray(); var start = new int[per.Length]; for (int i = 1; i < per.Length; i++) start[i] = start[i - 1] + per[i - 1];
            var vs = mesh.vertices; var tri = mesh.triangles; var mn = mesh.normals; int touched = 0;
            var dv = new List<Vector3[]>(); var dn = new List<Vector3[]>();
            foreach (var bend in Bends)
            {
                var R = Quaternion.AngleAxis(bend, hinge); var T = Matrix4x4.Translate(E0) * Matrix4x4.Rotate(R) * Matrix4x4.Translate(-E0);
                var E = E0; var dF = R * dF0; var nNow = (dU0 + dF).normalized;
                var delta = new Vector3[vs.Length]; var pos = new Vector3[vs.Length]; var inv = new Matrix4x4[vs.Length];
                for (int i = 0; i < vs.Length; i++)
                {
                    float wu = 0, wf = 0, wFore = 0;
                    for (int k = 0; k < per[i]; k++) { var w = all[start[i] + k]; if (w.boneIndex == iU) wu += w.weight; if (fore[w.boneIndex]) { wFore += w.weight; if (w.boneIndex == iM || bones[w.boneIndex].name.Contains("ForeArm")) wf += w.weight; } }
                    var lbs = Matrix4x4.identity; for (int e = 0; e < 16; e++) lbs[e] = (1 - wFore) * Matrix4x4.identity[e] + wFore * T[e];
                    var pl = lbs.MultiplyPoint3x4(vs[i]); pos[i] = pl; inv[i] = lbs.inverse;
                    if (wu + wf < .3f || (vs[i] - E0).magnitude > .25f) continue;
                    var p0 = vs[i];
                    float sB = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-Soft, Soft, Vector3.Dot(p0 - E0, n0)));
                    var q = Vector3.Lerp(p0, T.MultiplyPoint3x4(p0), sB);
                    float s01 = Vector3.Dot(q - E, nNow), want = sB - .5f; if (s01 * want < 0) q -= nNow * s01 * Mathf.Abs(2 * want);
                    float inner = Mathf.Clamp01(Vector3.Dot(p0 - E0, front0) / .04f);
                    var target = Vector3.Lerp(pl, q, Mathf.Clamp01(wu + wf) * (1 - .5f * inner));
                    if ((target - pl).sqrMagnitude < 1e-8f) continue;
                    delta[i] = lbs.inverse.MultiplyVector(target - pl); pos[i] = target; if (bend == Bends[1]) touched++;
                }
                // normals of the corrected surface, welded across seams, as deltas in bind space
                var tmp = new Mesh { indexFormat = mesh.indexFormat, vertices = pos, triangles = tri }; tmp.RecalculateNormals(); var rn = tmp.normals;
                foreach (var g in Enumerable.Range(0, vs.Length).GroupBy(i => Vector3Int.RoundToInt(vs[i] * 2000f)))
                { if (g.Count() < 2) continue; var a = Vector3.zero; foreach (var i in g) a += rn[i]; a.Normalize(); foreach (var i in g) rn[i] = a; }
                var nd = new Vector3[vs.Length]; for (int i = 0; i < vs.Length; i++) if (delta[i] != Vector3.zero) nd[i] = inv[i].MultiplyVector(rn[i]).normalized - mn[i];
                dv.Add(delta); dn.Add(nd);
            }
            if (touched == 0) return 0;
            string name = "CS_Elbow" + arm.side[0];
            if (mesh.GetBlendShapeIndex(name) < 0) { mesh.AddBlendShapeFrame(name, 50f, dv[0], dn[0], null); mesh.AddBlendShapeFrame(name, 100f, dv[1], dn[1], null); }
            sk.sharedMesh = mesh; arm.shapes.Add((sk, mesh.GetBlendShapeIndex(name)));
            return touched;
        }

        static float Weight(float bend) => bend <= 0 ? 0 : bend <= Bends[0] ? 50f * bend / Bends[0] : Mathf.Min(100f, 50f + 50f * (bend - Bends[0]) / (Bends[1] - Bends[0]));

        void LateUpdate()
        {
            foreach (var a in arms)
            {
                float bend = Vector3.Angle(a.M.position - a.U.position, a.H.position - a.M.position) - a.restBend; float w = Weight(bend);
                foreach (var (sk, shape) in a.shapes) sk.SetBlendShapeWeight(shape, w);
            }
        }
    }
}
