using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ShadowVale.Gameplay.Player;
using ShadowVale.Map01;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShadowVale.Editor
{
    // TAM (Claude 28/11): K-54 two-hand and knife K1 locomotion from real mocap (Mixamo X Bot), put on Nam bone by bone
    // (each Nam bone first turned onto the X Bot's T-pose direction, then given the X Bot bone's world turn; feet: toe-out
    // only), then a fix layer: K-54 held where the X Bot holds it in front of the chest, left hand on the approved two-hand
    // support grip (IK, clavicle helps when out of reach); knife forward grip at the hip, blade forward; hips lowered so the
    // feet meet the ground; cycles retimed to the game's speeds. Output: a COPY of NamMotionV3 in Assets/_ZZMocap with the
    // locomotion clips replaced (the game's asset is not touched). Delete after use.
    public static class ZZMocapBuild
    {
        const string Src = "Assets/_ZZMocap/src", Gen = "Assets/_ZZMocap/gen", Out = "Assets/_ZZMocap/NamMotionMocap.asset";
        const string V3 = "Assets/_Project/Map01/Resources/Characters/NamMotionV3.asset";
        public const string RunClip = "R1_Running";
        static readonly string[] Sides = { "Left", "Right" };
        static readonly Dictionary<string, string> ChildOf = new() { { "Hips", "Spine" }, { "Spine2", "Neck" }, { "LeftHand", "LeftHandMiddle1" }, { "RightHand", "RightHandMiddle1" } };

        public sealed class Spec { public string id, body, arms, arms2, kind; public float speed, armsT = -1, armsT2 = -1, pitch = -35f, pitch2 = float.NaN, bodyT = -1; public int frames; public bool recoil; public float aimW0, aimW1, srcStart, srcEnd, tEvent, lFree0, lFree1; public bool reverse; public string legs; public float tFace = -1; }
        const string AimArms = "S3_Pistol_Walk"; const float AimT = .2f;
        public static readonly Spec[] Specs =
        {
            new() { id = "pistol_carry", body = "S1_Pistol_Idle", kind = "pistol" },
            new() { id = "pistol_aim", body = "S1_Pistol_Idle", arms = AimArms, armsT = AimT, aimW0 = 1, aimW1 = 1, kind = "pistol", pitch = -2f },
            new() { id = "pistol_raise", body = "S1_Pistol_Idle", bodyT = 0, frames = 21, aimW0 = 0, aimW1 = 1, arms = "S1_Pistol_Idle", armsT = 0, arms2 = AimArms, armsT2 = AimT, pitch = -35f, pitch2 = -2f, kind = "pistol" },
            new() { id = "pistol_lower", body = "S1_Pistol_Idle", bodyT = 0, frames = 21, aimW0 = 1, aimW1 = 0, arms = AimArms, armsT = AimT, arms2 = "S1_Pistol_Idle", armsT2 = 0, pitch = -2f, pitch2 = -35f, kind = "pistol" },
            new() { id = "pistol_fire", body = "S1_Pistol_Idle", bodyT = 0, frames = 59, aimW0 = 1, aimW1 = 1, arms = AimArms, armsT = AimT, pitch = -2f, recoil = true, kind = "pistol" },
            new() { id = "pistol_walk", body = "S3_Pistol_Walk", arms = "S1_Pistol_Idle", armsT = 1f, speed = 2.5f, kind = "pistol", pitch = -35f },
            new() { id = "pistol_aim_walk", body = "S3_Pistol_Walk", aimW0 = 1, aimW1 = 1, speed = 2.5f, kind = "pistol", pitch = -2f },
            new() { id = "pistol_run", body = "S4_Pistol_Run", speed = 6f, kind = "pistol", pitch = -20f },
            new() { id = "pistol_crouch", body = "D3_Sneaking_Forward", arms = "S1_Pistol_Idle", armsT = 1f, speed = 1.2f, kind = "pistol" },
            new() { id = "pistol_kneel", body = "S6_Pistol_Kneeling_Idle", aimW0 = 1, aimW1 = 1, kind = "pistol", pitch = -2f },
            new() { id = "pistol_kneel_fire", body = "S6_Pistol_Kneeling_Idle", aimW0 = 1, aimW1 = 1, bodyT = 0, frames = 59, kind = "pistol", pitch = -2f, recoil = true },
            // one-shot takes (upper body in game; legs come from locomotion)
            new() { id = "pistol_holster", body = "H1_Pistol_Holster", kind = "holster", frames = 51, srcStart = 2.37f, srcEnd = 4.5f, tEvent = 3.94f, lFree0 = 2.9f, lFree1 = 3.35f, legs = "S1_Pistol_Idle" },
            new() { id = "pistol_draw", body = "H1_Pistol_Holster", kind = "holster", frames = 51, srcStart = 2.37f, srcEnd = 4.5f, tEvent = 3.94f, lFree0 = 2.9f, lFree1 = 3.35f, reverse = true, legs = "S1_Pistol_Idle" },
            // pistol_reload: R1 swings the gun out to the side like a rifle; the approved take is kept
            new() { id = "knife_attack", body = "K1_Knife_Stab_Rear_Fore", kind = "stab", frames = 71, srcStart = .1f, srcEnd = 1.5f, legs = "D4_Fighting_Idle", tFace = .71f },
            new() { id = "knife_idle", body = "D4_Fighting_Idle", kind = "knife" },
            new() { id = "knife_walk", body = "S3_Pistol_Walk", arms = "D1_Sword_And_Shield_Walk", speed = 2.5f, kind = "knife" },
            new() { id = "knife_run", body = RunClip, speed = 6f, kind = "knife_run" },
            new() { id = "knife_crouch", body = "D3_Sneaking_Forward", speed = 1.2f, kind = "knife_run" },
        };

        // ------------------------------------------------------------------------------------------------ rigs
        public sealed class Rig
        {
            public Transform root; public Dictionary<string, Transform> b = new();
            public Dictionary<string, (Vector3 p, Quaternion r)> restLocal = new();
            public Dictionary<string, Quaternion> restWorld = new(); public Dictionary<string, Vector3> restPos = new();
            public void Rest() { foreach (var kv in restLocal) b[kv.Key].SetLocalPositionAndRotation(kv.Value.p, kv.Value.r); }
        }
        public static Rig Make(Transform top, string prefix)
        {
            var r = new Rig { root = top };
            foreach (var t in top.GetComponentsInChildren<Transform>(true)) { if (t == top) continue; string n = prefix.Length > 0 && t.name.StartsWith(prefix) ? t.name.Substring(prefix.Length) : t.name; if (!r.b.ContainsKey(n)) r.b[n] = t; }
            foreach (var kv in r.b) { r.restLocal[kv.Key] = (kv.Value.localPosition, kv.Value.localRotation); r.restWorld[kv.Key] = kv.Value.rotation; r.restPos[kv.Key] = kv.Value.position; }
            return r;
        }
        static string Child(Rig r, string n)
        {
            if (ChildOf.TryGetValue(n, out var c) && r.b.ContainsKey(c)) return c;
            foreach (Transform k in r.b[n]) { var kn = r.b.FirstOrDefault(kv => kv.Value == k).Key; if (kn != null && !kn.Contains("Twist")) return kn; }
            return null;
        }
        static Vector3 RestDir(Rig r, string n) { var c = Child(r, n); return c == null ? Vector3.zero : (r.restPos[c] - r.restPos[n]).normalized; }
        static int Depth(Transform t) { int d = 0; while (t.parent) { d++; t = t.parent; } return d; }

        // ------------------------------------------------------------------------------------------------ mocap source
        public sealed class Source
        {
            public string name; public GameObject go; public Rig X; public AnimationClip clip; public float len, hipK, speed, contact, yRest;
            public Dictionary<string, Quaternion> corr = new(); public Vector3 travel;
        }
        public static Source Load(string name, Rig nam)
        {
            Directory.CreateDirectory(Gen);
            string h = $"{Src}/{name}.fbx", g = $"{Gen}/{name}.fbx";
            var hi = (ModelImporter)AssetImporter.GetAtPath(h);
            if (hi.animationType != ModelImporterAnimationType.Human) { hi.animationType = ModelImporterAnimationType.Human; hi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; hi.SaveAndReimport(); }
            if (!File.Exists(g)) { File.Copy(h, g); AssetDatabase.ImportAsset(g, ImportAssetOptions.ForceSynchronousImport); }
            var gi = (ModelImporter)AssetImporter.GetAtPath(g);
            if (gi.animationType != ModelImporterAnimationType.Generic) { gi.animationType = ModelImporterAnimationType.Generic; gi.SaveAndReimport(); }
            var s = new Source { name = name };
            s.go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(g)); s.go.transform.SetPositionAndRotation(new Vector3(0, 0, 0), Quaternion.identity);
            s.clip = AssetDatabase.LoadAllAssetsAtPath(g).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
            var nodes = s.go.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(x => x.Key, x => x.First());
            foreach (var sb in hi.humanDescription.skeleton) if (nodes.TryGetValue(sb.name, out var tr) && tr != s.go.transform) tr.SetLocalPositionAndRotation(sb.position, sb.rotation);
            s.X = Make(s.go.transform, "mixamorig:");
            foreach (var n in nam.b.Keys.Where(s.X.b.ContainsKey))
            {
                Vector3 dn = RestDir(nam, n), dx = RestDir(s.X, n);
                if (dn == Vector3.zero || dx == Vector3.zero) { s.corr[n] = Quaternion.identity; continue; }
                if (n.EndsWith("Foot") || n.EndsWith("ToeBase")) { dn.y = 0; dx.y = 0; }
                s.corr[n] = Quaternion.FromToRotation(dn, dx);
            }
            s.hipK = nam.restPos["Hips"].y / s.X.restPos["Hips"].y; s.yRest = s.X.restPos["Hips"].y;
            s.len = s.clip.length;
            s.clip.SampleAnimation(s.go, 0); var h0 = s.X.b["Hips"].position;
            s.clip.SampleAnimation(s.go, s.len); var h1 = s.X.b["Hips"].position;
            s.travel = new Vector3(h1.x - h0.x, 0, h1.z - h0.z);
            s.speed = s.travel.magnitude * s.hipK / Mathf.Max(.01f, s.len);
            float low = 9; int n60 = Mathf.Max(2, Mathf.RoundToInt(s.len * 60));
            for (int i = 0; i < n60; i++) { s.clip.SampleAnimation(s.go, s.len * i / n60); float y = s.X.b["LeftFoot"].position.y; if (y < low) { low = y; s.contact = (float)i / n60; } }
            return s;
        }
        public static string Canon(Dictionary<string, Source> src, Rig nam, string from)
        {
            var c = src[from]; c.clip.SampleAnimation(c.go, 0); var sb = new StringBuilder();
            var feet = new[] { "LeftFoot", "RightFoot", "LeftToeBase", "RightToeBase" };
            var rot = feet.ToDictionary(n => n, n => c.X.b[n].rotation);
            var dir = feet.ToDictionary(n => n, n => { var ch = Child(c.X, n); return ch == null ? Vector3.zero : c.X.b[ch].position - c.X.b[n].position; });
            float hy = c.X.b["Hips"].position.y;
            foreach (var s in src.Values)
            {
                sb.Append($"{s.name}: hong nghi cu {s.yRest:F3} -> {hy:F3}; ");
                foreach (var n in feet)
                {
                    s.X.restWorld[n] = rot[n]; Vector3 dx = dir[n], dn = RestDir(nam, n); dx.y = 0; dn.y = 0;
                    if (dx != Vector3.zero && dn != Vector3.zero) s.corr[n] = Quaternion.FromToRotation(dn, dx);
                }
                s.yRest = hy; s.hipK = nam.restPos["Hips"].y / hy; s.speed = s.travel.magnitude * s.hipK / Mathf.Max(.01f, s.len);
            }
            return sb.ToString();
        }
        /// <summary>Nam's posed transforms for the source at time t (hips travel taken out), written onto rig N.</summary>
        public static void Put(Source s, float t, Rig N, List<string> order)
        {
            t = Mathf.Repeat(t, s.len);
            s.clip.SampleAnimation(s.go, t); N.Rest();
            foreach (var n in order)
            {
                if (!s.X.b.ContainsKey(n) || n.Contains("Twist") || !s.corr.ContainsKey(n)) continue;
                var Dx = s.X.b[n].rotation * Quaternion.Inverse(s.X.restWorld[n]);
                N.b[n].rotation = Dx * s.corr[n] * N.restWorld[n];
            }
            var x = s.X.b["Hips"].position - s.X.restPos["Hips"] - s.travel * (t / s.len); x.y = s.X.b["Hips"].position.y - s.yRest;
            N.b["Hips"].position = N.restPos["Hips"] + s.hipK * x;
        }
        /// <summary>The source's bone turn from the T-pose ("delta") at bone n, as it now stands on rig N.</summary>
        static Quaternion Delta(Source s, Rig N, string n) => N.b[n].rotation * Quaternion.Inverse(s.corr[n] * N.restWorld[n]);
        static bool ArmBone(string n) => (n.StartsWith("Left") || n.StartsWith("Right")) && !n.Contains("UpLeg") && !n.Contains("Leg") && !n.Contains("Foot") && !n.Contains("Toe") && (n.Contains("Shoulder") || n.Contains("Arm") || n.Contains("Hand"));

        // ------------------------------------------------------------------------------------------------ IK
        public static (float clav, float reach) SolveArm(Rig N, string side, Vector3 target, Quaternion handRot, float clavMax = 15f, Quaternion? foreTwist = null, Vector3? poleAt = null)
        {
            Transform C = N.b[side + "Shoulder"], U = N.b[side + "Arm"], M = N.b[side + "ForeArm"], E = N.b[side + "Hand"];
            float l1 = (M.position - U.position).magnitude, l2 = (E.position - M.position).magnitude;
            var c0 = C.rotation; float turned = 0;
            for (int it = 0; it < 8 && (target - U.position).magnitude > .93f * (l1 + l2); it++)
            {
                var piv = C.position; var axis = Vector3.Cross(U.position - piv, target - piv); if (axis.sqrMagnitude < 1e-10f) break;
                float need = (target - U.position).magnitude - .93f * (l1 + l2);
                float ang = Mathf.Min(2.5f, need / Mathf.Max((U.position - piv).magnitude, 1e-3f) * Mathf.Rad2Deg);
                if (turned + ang > clavMax) break;
                C.rotation = Quaternion.AngleAxis(ang, axis.normalized) * C.rotation; turned += ang;
            }
            var a0 = U.position; var at = target - a0; float d = at.magnitude; var dir = at / d;
            float dc = Mathf.Clamp(d, Mathf.Abs(l1 - l2) + 1e-4f, l1 + l2 - 1e-4f);
            var pole = (poleAt ?? M.position) - a0; pole -= dir * Vector3.Dot(pole, dir); if (pole.sqrMagnitude < 1e-8f) pole = Vector3.down; pole.Normalize();
            float xx = (l1 * l1 - l2 * l2 + dc * dc) / (2 * dc), hh = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - xx * xx));
            var elbow = a0 + dir * xx + pole * hh;
            ArmTo(N, side, elbow, a0 + dir * dc, handRot, foreTwist);
            return (turned, d / (l1 + l2));
        }
        // Upper arm aimed at the elbow and rolled so the elbow bends only about its own hinge (Nam's rest bend plane); the forearm
        // keeps its rest roll and only bends about that hinge; the hand takes the rest (its roll goes to the twist bones in game).
        static readonly Dictionary<string, Vector3> hinge = new();
        static Vector3 ForeAxis(Rig N, string side) => (Quaternion.Inverse(N.restWorld[side + "ForeArm"]) * (N.restPos[side + "Hand"] - N.restPos[side + "ForeArm"])).normalized;
        /// <summary>The forearm bone's roll about its own length, from its rest (the part of the pronation it carries).</summary>
        public static Quaternion TwistOf(Rig N, string side)
        {
            var q = Quaternion.Inverse(N.restLocal[side + "ForeArm"].r) * N.b[side + "ForeArm"].localRotation;
            var pr = Vector3.Project(new Vector3(q.x, q.y, q.z), ForeAxis(N, side)); float m = Mathf.Sqrt(pr.sqrMagnitude + q.w * q.w);
            return m < 1e-6f ? Quaternion.identity : new Quaternion(pr.x / m, pr.y / m, pr.z / m, q.w / m);
        }
        public static void ArmTo(Rig N, string side, Vector3 elbow, Vector3 E, Quaternion handRot, Quaternion? foreTwist = null)
        {
            var tw = foreTwist ?? TwistOf(N, side);
            Transform U = N.b[side + "Arm"], M = N.b[side + "ForeArm"], H = N.b[side + "Hand"];
            if (!hinge.TryGetValue(side, out var hl))
            {
                var du = N.restPos[side + "ForeArm"] - N.restPos[side + "Arm"]; var df = N.restPos[side + "Hand"] - N.restPos[side + "ForeArm"];
                hinge[side] = hl = Quaternion.Inverse(N.restWorld[side + "Arm"]) * Vector3.Cross(du, df).normalized;
            }
            M.localRotation = N.restLocal[side + "ForeArm"].r * tw;
            var dirU = (elbow - U.position).normalized; var dirF = (E - elbow).normalized;
            U.rotation = Quaternion.FromToRotation(M.position - U.position, dirU) * U.rotation;
            var n = Vector3.Cross(dirU, dirF);
            if (n.sqrMagnitude > 1e-4f) { var h = Vector3.ProjectOnPlane(U.rotation * hl, dirU); U.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(h, n.normalized, dirU), dirU) * U.rotation; }
            M.rotation = Quaternion.FromToRotation(H.position - M.position, dirF) * M.rotation;
            H.rotation = handRot;
        }
        static float Len(Rig N, string side, int seg) => seg == 1 ? (N.restPos[side + "ForeArm"] - N.restPos[side + "Arm"]).magnitude : (N.restPos[side + "Hand"] - N.restPos[side + "ForeArm"]).magnitude;
        /// <summary>Nearest hand position to E from which the forearm can lie along f (wrist as approved) and the upper arm still reach.</summary>
        static Vector3 OnSphere(Vector3 U, float l1, float l2, Vector3 f, Vector3 E) { var c = U + l2 * f; return c + l1 * (E - c).normalized; }
        /// <summary>K-54 two-hand hold with both wrists as in the approved aim (frame 103): the gun's turn is given; its place is the
        /// nearest to the mocap's from which both arms can hold it with those wrists (shoulders and elbows take the difference).</summary>
        public static (float shift, float leftErr, bool fallback) PlacePistol(Rig N, Ref R, Vector3 target, Quaternion hr)
        {
            Transform UR = N.b["RightArm"], UL = N.b["LeftArm"];
            float l1R = Len(N, "Right", 1), l2R = Len(N, "Right", 2), l1L = Len(N, "Left", 1), l2L = Len(N, "Left", 2);
            var fR = hr * R.fArmR; var E = target; var off = R.grip * R.leftInGun;
            for (int it = 0; it < 40; it++)
            {
                E = OnSphere(UR.position, l1R, l2R, fR, E);
                var lw = Matrix4x4.TRS(E, hr, Vector3.one) * off; Vector3 L = lw.GetColumn(3);
                E += OnSphere(UL.position, l1L, l2L, lw.rotation * R.fArmL, L) - L;
            }
            E = OnSphere(UR.position, l1R, l2R, fR, E);
            ArmTo(N, "Right", E - l2R * fR, E, hr, R.twR);
            var H = N.b["RightHand"]; var g = Matrix4x4.TRS(H.position, H.rotation, Vector3.one) * off; Vector3 lp = g.GetColumn(3); var lr = g.rotation;
            ArmTo(N, "Left", lp - l2L * (lr * R.fArmL), lp, lr, R.twL);
            float err = (N.b["LeftHand"].position - lp).magnitude; bool fb = false;
            if (err > .01f) { SolveArm(N, "Left", lp, lr, 0); fb = true; err = (N.b["LeftHand"].position - lp).magnitude; }
            return ((E - target).magnitude, err, fb);
        }
        public static float WristAbs(Rig N, string s) => Vector3.Angle(N.b[s + "Hand"].position - N.b[s + "ForeArm"].position, N.b[s + "HandMiddle1"].position - N.b[s + "Hand"].position);
        static float WristX(Rig X, string s) => Vector3.Angle(X.b[s + "Hand"].position - X.b[s + "ForeArm"].position, X.b[s + "HandMiddle1"].position - X.b[s + "Hand"].position);
        static float HandRoll(Rig N, string s) => ForearmTwist.Roll(Quaternion.Inverse(N.restLocal[s + "Hand"].r) * N.b[s + "Hand"].localRotation);
        /// <summary>Knife blade toward `desired`: the forearm's roll first (up to maxTwist), then the wrist (up to maxSwing).</summary>
        static float AlignBlade(Rig N, Ref R, Vector3 desired, float maxTwist, float maxSwing)
        {
            var H = N.b["RightHand"]; var a = (H.position - N.b["RightForeArm"].position).normalized;
            var b = H.rotation * R.bladeInHand;
            float tw = Mathf.Clamp(Vector3.SignedAngle(Vector3.ProjectOnPlane(b, a), Vector3.ProjectOnPlane(desired, a), a), -maxTwist, maxTwist);
            H.rotation = Quaternion.AngleAxis(tw, a) * H.rotation; b = H.rotation * R.bladeInHand;
            Quaternion.FromToRotation(b, desired).ToAngleAxis(out var ang, out var ax); if (ang > 180) ang -= 360;
            H.rotation = Quaternion.AngleAxis(Mathf.Clamp(ang, -maxSwing, maxSwing), ax) * H.rotation;
            return Vector3.Angle(H.rotation * R.bladeInHand, desired);
        }
        static float Bend(Transform a, Transform b, Transform c) => Vector3.Angle(b.position - a.position, c.position - b.position);

        // ------------------------------------------------------------------------------------------------ build
        public sealed class Ref
        {
            public Matrix4x4 grip;            // K-54 root in the right hand
            public Matrix4x4 leftInGun;       // support hand in the gun
            public Dictionary<string, Quaternion> fingersPistol = new(), fingersKnife = new();
            public Quaternion knifeHand;      // approved knife hand turn in world, body facing +Z
            public Vector3 bladeInHand;       // blade tip direction in the right hand's frame
            public Vector3 fArmR, fArmL;      // forearm direction (elbow to wrist) in each hand's frame, approved aim
            public float wristAimR, wristAimL, rollAimR, rollAimL, bendAimR, bendAimL, wristKnife;
            public Quaternion twR, twL, twKnife; public string note = ""; public Vector3 aimHandFromHead, knifeFromHips, knifeElbowFromHips, holsterFromHips; public Quaternion holsterHand; public Dictionary<string, (int local, int frames)> events = new(); public Dictionary<string, float> rollMid = new(); public Vector3 fArmKnife, aimHandInChest;
        }
        public sealed class Result { public string id; public List<Dictionary<string, (Vector3 p, Quaternion r)>> frames = new(); public StringBuilder log = new(); }

        public static Ref ReadRef(NamMotionData d, Rig N, List<string> order)
        {
            var R = new Ref(); var pistol = d.FindProp("Pistol"); var knife = d.FindProp("Knife");
            void Play(int f) { N.Rest(); for (int i = 0; i < d.bones.Length; i++) if (N.b.TryGetValue(d.bones[i].name, out var t)) d.bones[i].At(f).Apply(t); }
            int aim = d.Find("pistol_aim").start; Play(aim);
            var hand = N.b["RightHand"]; var Rw = Matrix4x4.TRS(hand.position, hand.rotation, Vector3.one);
            R.grip = NamMotionData.Matrix(pistol.root.At(aim));
            var gun = Rw * R.grip; var L = N.b["LeftHand"];
            R.leftInGun = gun.inverse * Matrix4x4.TRS(L.position, L.rotation, Vector3.one);
            R.fArmR = Quaternion.Inverse(hand.rotation) * (hand.position - N.b["RightForeArm"].position).normalized;
            R.fArmL = Quaternion.Inverse(L.rotation) * (L.position - N.b["LeftForeArm"].position).normalized;
            R.twR = TwistOf(N, "Right"); R.twL = TwistOf(N, "Left");
            R.bendAimR = Bend(N.b["RightArm"], N.b["RightForeArm"], N.b["RightHand"]); R.bendAimL = Bend(N.b["LeftArm"], N.b["LeftForeArm"], N.b["LeftHand"]);
            R.aimHandInChest = Quaternion.Inverse(N.b["Spine2"].rotation) * (hand.position - N.b["Spine2"].position);
            { var bl = gun.MultiplyVector(Vector3.left); bl.y = 0; R.aimHandFromHead = Quaternion.Inverse(Quaternion.LookRotation(bl)) * (hand.position - N.b["Head"].position); }
            R.wristAimR = WristAbs(N, "Right"); R.wristAimL = WristAbs(N, "Left"); R.rollAimR = HandRoll(N, "Right"); R.rollAimL = HandRoll(N, "Left");
            foreach (var n in N.b.Keys.Where(n => n.Contains("Hand") && (n.Contains("Thumb") || n.Contains("Index") || n.Contains("Middle") || n.Contains("Ring") || n.Contains("Pinky")))) R.fingersPistol[n] = N.b[n].localRotation;
            foreach (var c in d.clips)
            {
                int at = c.label == null ? -1 : c.label.IndexOf("|event=", System.StringComparison.Ordinal);
                if (at >= 0 && int.TryParse(c.label.Substring(at + 7).Split('.')[0], out var ev)) R.events[c.id] = (ev - c.start, c.Frames);
            }
            if (R.events.TryGetValue("pistol_holster", out var he))
            {   // where the approved holster take has the hand when the gun goes into the holster
                Play(d.Find("pistol_holster").start + he.local); var hh = N.b["Hips"]; var hy = Quaternion.Euler(0, hh.rotation.eulerAngles.y - N.restWorld["Hips"].eulerAngles.y, 0);
                R.holsterFromHips = Quaternion.Inverse(hy) * (N.b["RightHand"].position - hh.position); R.holsterHand = Quaternion.Inverse(hy) * N.b["RightHand"].rotation;
            }
            int ki = d.Find("knife_idle").start; Play(ki);
            foreach (var n in R.fingersPistol.Keys) R.fingersKnife[n] = N.b[n].localRotation;
            var hips = N.b["Hips"]; var yaw = Quaternion.Euler(0, hips.rotation.eulerAngles.y - N.restWorld["Hips"].eulerAngles.y, 0);
            R.knifeHand = Quaternion.Inverse(yaw) * hand.rotation; R.knifeFromHips = Quaternion.Inverse(yaw) * (hand.position - hips.position); R.knifeElbowFromHips = Quaternion.Inverse(yaw) * (N.b["RightForeArm"].position - hips.position);
            R.fArmKnife = Quaternion.Inverse(hand.rotation) * (hand.position - N.b["RightForeArm"].position).normalized;
            R.twKnife = TwistOf(N, "Right"); R.wristKnife = WristAbs(N, "Right");
            var kgo = (GameObject)Object.Instantiate(knife.prefab, hand, false);
            NamMotionData.Matrix(knife.root.At(ki)); knife.root.At(ki).Apply(kgo.transform);
            foreach (var part in knife.parts) { var t = kgo.transform.Find(part.track.name); if (t) part.track.At(ki).Apply(t); }
            Vector3 tip = hand.position; float far = 0;
            foreach (var mf in kgo.GetComponentsInChildren<MeshFilter>()) foreach (var v in mf.sharedMesh.vertices) { var w = mf.transform.TransformPoint(v); float dd = (w - hand.position).sqrMagnitude; if (dd > far) { far = dd; tip = w; } }
            R.bladeInHand = Quaternion.Inverse(hand.rotation) * (tip - hand.position).normalized;
            Object.DestroyImmediate(kgo);
            foreach (var id in new[] { "pistol_aim", "pistol_carry", "pistol_walk", "knife_idle", "knife_walk", "knife_run", "knife_crouch" })
            {
                var c = d.Find(id); float a = 999, b = -999, e = 999, f = -999;
                for (int fr = c.start; fr <= c.end; fr += 3) { Play(fr); float r = HandRoll(N, "Right"), l = HandRoll(N, "Left"); a = Mathf.Min(a, r); b = Mathf.Max(b, r); e = Mathf.Min(e, l); f = Mathf.Max(f, l); }
                R.note += $"{id}: phai {a:F0}..{b:F0}, trai {e:F0}..{f:F0}; "; R.rollMid[id] = (a + b) / 2;
            }
            return R;
        }

        public static Result BuildClip(Spec sp, Dictionary<string, Source> src, Rig N, List<string> order, Ref R, ForearmTwist twist, float hipsDrop = float.NaN)
        {
            var res = new Result { id = sp.id }; var body = src[sp.body]; var arms = sp.arms != null ? src[sp.arms] : null;
            bool loco = sp.speed > 0; float rate = loco ? sp.speed / body.speed : 1;
            int frames = sp.frames > 0 ? sp.frames : Mathf.Max(2, Mathf.RoundToInt(body.len / rate * 60));
            var armLocals = new Dictionary<string, (Vector3, Quaternion)>(); var armLocals2 = new Dictionary<string, (Vector3, Quaternion)>(); var armDelta = Quaternion.identity; Vector3 oR = default, oL = default;
            float clavMax = 0, reachMax = 0, gripErr = 0, elbowMin = 999, elbowMax = 0, wristMax = 0, lowY = 9; float bladeErr = 0, barrelErr = 0;
            float shiftMax = 0, wR = 0, wL = 0, wSrc = 0, rollMin = 999, rollMax = -999, rlMin = 999, rlMax = -999, hipSum = 0, hipMin = 9, hipMax = -9, srcLow = 9; int fallbacks = 0; float prevPhi = float.NaN;
            float xRestLow = Mathf.Min(body.X.restPos["LeftToeBase"].y, body.X.restPos["LeftFoot"].y);
            Quaternion legsHips = Quaternion.identity; Vector3 legsHipsPos = default;
            if (sp.legs != null) { Put(src[sp.legs], 0, N, order); legsHips = N.b["Hips"].rotation; legsHipsPos = N.b["Hips"].position; }
            var faceFix = Quaternion.identity;
            if (sp.tFace >= 0)
            {   // turn the take about the vertical so its thrust (shoulder to hand at tFace) goes straight ahead
                Put(body, sp.tFace, N, order); var th = N.b["RightHand"].position - N.b["RightArm"].position; th.y = 0;
                faceFix = Quaternion.FromToRotation(th.normalized, Vector3.forward); res.log.AppendLine($"   xoay than tren cho don dam thang truoc: {Vector3.SignedAngle(th, Vector3.forward, Vector3.up):F0} do");
            }
            var swingMean = new Dictionary<string, Quaternion>();
            if (sp.kind == "knife_run")
            {   // mean turn of the knife arm over the cycle (sum of 4-vectors, same hemisphere)
                foreach (var bn in new[] { "RightArm", "RightForeArm" })
                {
                    Vector4 acc = default; Quaternion first = default;
                    for (int k = 0; k < 24; k++)
                    {
                        Put(body, body.len * k / 24, N, order); var q = N.b[bn].localRotation; if (k == 0) first = q;
                        if (Quaternion.Dot(first, q) < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                        acc += new Vector4(q.x, q.y, q.z, q.w);
                    }
                    acc.Normalize(); swingMean[bn] = new Quaternion(acc.x, acc.y, acc.z, acc.w);
                }
            }
            for (int i = 0; i <= frames; i++)
            {
                float prog = (float)i / frames;
                float tb = sp.srcEnd > 0 ? Mathf.Lerp(sp.srcStart, sp.srcEnd, sp.reverse ? 1 - prog : prog) : sp.bodyT >= 0 ? sp.bodyT : body.len * (i % frames) / frames;
                float sBlend = sp.arms2 != null ? Mathf.SmoothStep(0, 1, prog) : 0;
                float ts = i / 60f, kick = !sp.recoil ? 0 : ts < .03f ? ts / .03f : Mathf.Exp(-(ts - .03f) / .08f);
                float pitch = (float.IsNaN(sp.pitch2) ? sp.pitch : Mathf.Lerp(sp.pitch, sp.pitch2, sBlend)) + 9f * kick;
                Vector3 oR2 = default;
                if (sp.arms2 != null)
                {
                    var A2 = src[sp.arms2]; Put(A2, sp.armsT2 >= 0 ? sp.armsT2 : tb, N, order);
                    oR2 = Quaternion.Inverse(Delta(A2, N, "Spine2")) * (A2.X.b["RightHand"].position - A2.X.b["Spine2"].position) * A2.hipK;
                    armLocals2.Clear(); foreach (var n in order.Where(ArmBone)) armLocals2[n] = (N.b[n].localPosition, N.b[n].localRotation);
                }
                // arms source: its pose, hands relative to its chest
                Source A = arms ?? body; float ta = arms == null ? tb : sp.armsT >= 0 ? sp.armsT : arms.contact * arms.len + Mathf.Repeat(tb / body.len - body.contact, 1f) * arms.len;
                Put(A, ta, N, order);
                var aDelta = Delta(A, N, "Spine2"); var aChest = N.b["Spine2"].position;
                oR = Quaternion.Inverse(aDelta) * (A.X.b["RightHand"].position - A.X.b["Spine2"].position) * A.hipK;
                oL = Quaternion.Inverse(aDelta) * (A.X.b["LeftHand"].position - A.X.b["Spine2"].position) * A.hipK;
                var aLeftRot = Quaternion.Inverse(aDelta) * N.b["LeftHand"].rotation;
                armLocals.Clear(); foreach (var n in order.Where(ArmBone)) armLocals[n] = (N.b[n].localPosition, N.b[n].localRotation);
                if (sp.arms2 != null) { oR = Vector3.Lerp(oR, oR2, sBlend); foreach (var n in armLocals2.Keys.ToList()) armLocals[n] = (armLocals[n].Item1, Quaternion.Slerp(armLocals[n].Item2, armLocals2[n].Item2, sBlend)); }
                if (arms != null) { Put(body, tb, N, order); foreach (var kv in armLocals) N.b[kv.Key].SetLocalPositionAndRotation(kv.Value.Item1, kv.Value.Item2); }
                if (sp.legs != null)
                {   // upper-body take: the game plays it over the legs (and hips) of its locomotion; keep the mocap's chest in the world
                    var spineW = faceFix * N.b["Spine"].rotation; var spineP = N.b["Spine"].position;
                    N.b["Hips"].rotation = legsHips; N.b["Hips"].position = new Vector3(N.b["Hips"].position.x, legsHipsPos.y, N.b["Hips"].position.z);
                    N.b["Spine"].rotation = spineW;
                }
                foreach (var s in Sides) srcLow = Mathf.Min(srcLow, body.X.b[s + "ToeBase"].position.y - xRestLow, body.X.b[s + "Foot"].position.y - xRestLow);
                wSrc = Mathf.Max(wSrc, WristX(body.X, "Right"), WristX(body.X, "Left"));
                if (!float.IsNaN(hipsDrop)) N.b["Hips"].position += Vector3.up * hipsDrop;
                var dChest = Delta(body, N, "Spine2"); var chest = N.b["Spine2"].position;
                var hips = N.b["Hips"]; var yaw = Quaternion.Euler(0, (Delta(body, N, "Hips")).eulerAngles.y, 0);
                if (sp.kind == "holster" || sp.kind == "reload")
                {
                    var E = N.b["RightHand"]; var L = N.b["LeftHand"];
                    if (sp.kind == "holster")
                    {   // the hand meets the approved holster place at the moment the gun changes over
                        float hR = 1 - Mathf.SmoothStep(0, 1, Mathf.Abs(tb - sp.tEvent) / .55f);
                        if (hR > 0)
                        {
                            var tp = Vector3.Lerp(E.position, hips.position + yaw * R.holsterFromHips, hR); var tr = Quaternion.Slerp(E.rotation, yaw * R.holsterHand, hR);
                            var (c1, r1) = SolveArm(N, "Right", tp, tr, 10f); clavMax = Mathf.Max(clavMax, c1);
                        }
                    }
                    // left hand on the gun while the mocap holds it two-handed
                    float hL = sp.kind == "holster" ? 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(sp.lFree0, sp.lFree1, tb))
                                                    : 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.22f, .34f, (body.X.b["RightHand"].position - body.X.b["LeftHand"].position).magnitude * body.hipK));
                    var gun = Matrix4x4.TRS(E.position, E.rotation, Vector3.one) * R.grip; var lw = gun * R.leftInGun;
                    if (hL > 0)
                    {
                        var (c2, r2) = SolveArm(N, "Left", Vector3.Lerp(L.position, (Vector3)lw.GetColumn(3), hL), Quaternion.Slerp(L.rotation, lw.rotation, hL), 10f); clavMax = Mathf.Max(clavMax, c2);
                        gripErr = Mathf.Max(gripErr, hL > .99f ? (L.position - (Vector3)lw.GetColumn(3)).magnitude : 0);
                    }
                    foreach (var kv in R.fingersPistol) if (kv.Key.StartsWith("Right") || hL > .5f) N.b[kv.Key].localRotation = kv.Value;
                }
                else if (sp.kind == "stab")
                {   // the knife's blade along the thrust while the arm is out, toward the guard's forward otherwise
                    var E = N.b["RightHand"]; float out01 = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.3f, .45f, tb)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.0f, 1.18f, tb)));
                    var chestYaw = Quaternion.Euler(0, Delta(body, N, "Spine2").eulerAngles.y, 0);
                    var foreDir = (E.position - N.b["RightForeArm"].position).normalized;
                    var desired = Vector3.Slerp((chestYaw * new Vector3(-.05f, .1f, 1f)).normalized, (foreDir + Vector3.up * .1f).normalized, out01).normalized;
                    AlignBlade(N, R, desired, 80f, 35f);
                    {
                        var fa = (E.position - N.b["RightForeArm"].position).normalized; var hd = (N.b["RightHandMiddle1"].position - E.position).normalized; float wa = Vector3.Angle(fa, hd);
                        if (wa > 55f) E.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(hd, fa), (wa - 55f) / wa) * E.rotation;
                        float rr = HandRoll(N, "Right"), lim = Mathf.Clamp(rr, -170f, 10f); if (rr != lim) E.localRotation = E.localRotation * Quaternion.AngleAxis(lim - rr, Vector3.up);
                    }
                    bladeErr = Mathf.Max(bladeErr, out01 > .9f ? Vector3.Angle(E.rotation * R.bladeInHand, desired) : 0);
                    foreach (var kv in R.fingersKnife) if (kv.Key.StartsWith("Right")) N.b[kv.Key].localRotation = kv.Value;
                }
                else if (sp.kind == "pistol")
                {
                    // the gun's direction first (barrel = gun -X, slide up = gun +Z), the hand from the gun
                    var cy = Quaternion.Euler(0, dChest.eulerAngles.y, 0);
                    var barrel = cy * (Quaternion.Euler(-pitch, 0, 0) * Vector3.forward);
                    var upv = Vector3.ProjectOnPlane(Vector3.up, barrel).normalized;
                    var gunRot = Quaternion.LookRotation(upv, Vector3.Cross(upv, -barrel)); // forward(+Z)=up, up(+Y)=up x (-barrel)
                    // check: gun +Z -> upv, gun +Y -> upv x (-barrel), so gun +X = Y x Z ... = -barrel  (right-handed basis in Unity's left-handed convention checked at run time)
                    var hr = gunRot * Quaternion.Inverse(R.grip.rotation);
                    float aw = Mathf.Lerp(sp.aimW0, sp.aimW1, sp.aimW0 != sp.aimW1 ? Mathf.SmoothStep(0, 1, prog) : 0);
                    var target = Vector3.Lerp(chest + dChest * oR, N.b["Head"].position + cy * R.aimHandFromHead, aw) - barrel * (.03f * kick) + Vector3.up * (.01f * kick);
                    var (shift, lerr, fb) = PlacePistol(N, R, target, hr);
                    var E = N.b["RightHand"]; var gun = Matrix4x4.TRS(E.position, E.rotation, Vector3.one) * R.grip;
                    gripErr = Mathf.Max(gripErr, lerr); shiftMax = Mathf.Max(shiftMax, shift); if (fb) fallbacks++;
                    barrelErr = Mathf.Max(barrelErr, Vector3.Angle(gun.MultiplyVector(Vector3.left), barrel));
                    foreach (var kv in R.fingersPistol) N.b[kv.Key].localRotation = kv.Value;
                }
                else
                {
                    bool run = sp.kind == "knife_run";
                    bool low = sp.kind == "knife_low";
                    var desired = (yaw * (low ? new Vector3(-.12f, .02f, 1f) : new Vector3(-.12f, .18f, 1f))).normalized;
                    var E = N.b["RightHand"];
                    if (run)
                    {
                        foreach (var bn in new[] { "RightArm", "RightForeArm" }) N.b[bn].localRotation = Quaternion.Slerp(N.b[bn].localRotation, swingMean[bn], .6f);
                        AlignBlade(N, R, desired, 80f, 35f);
                    }
                    else
                    {
                        var k1 = hips.position + yaw * R.knifeFromHips;
                        // the mocap's own wrist and fist on the arm reaching the K1 place (elbow where the mocap has it); then the blade is
                        // turned forward by the forearm's roll and the wrist within limits; the roll is kept where the twist bones can take it
                        // approved K1 hand turn; the elbow bends toward where the approved K1 has it (down and back), not the mocap's raised guard
                        var basis = yaw * R.knifeHand; var hr = Quaternion.FromToRotation(basis * R.bladeInHand, desired) * basis;
                        var (c1, r1) = SolveArm(N, "Right", k1, hr, 15f, R.twKnife, hips.position + yaw * R.knifeElbowFromHips); clavMax = Mathf.Max(clavMax, c1); reachMax = Mathf.Max(reachMax, r1);
                        { // wrist no more than 50 degrees off the forearm's line; the blade gives way
                            var fa = (E.position - N.b["RightForeArm"].position).normalized; var hd = (N.b["RightHandMiddle1"].position - E.position).normalized; float wa = Vector3.Angle(fa, hd);
                            if (wa > 50f) E.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(hd, fa), (wa - 50f) / wa) * E.rotation;
                        }
                        float rr = HandRoll(N, "Right"), lim = Mathf.Clamp(rr, -170f, 10f); // right twist centre -80, cut at +100
                        if (rr != lim) E.localRotation = E.localRotation * Quaternion.AngleAxis(lim - rr, Vector3.up);
                    }
                    bladeErr = Mathf.Max(bladeErr, Vector3.Angle(E.rotation * R.bladeInHand, desired));
                    foreach (var kv in R.fingersKnife) if (kv.Key.StartsWith("Right")) N.b[kv.Key].localRotation = kv.Value;
                }
                twist?.Apply();
                wR = Mathf.Max(wR, WristAbs(N, "Right")); wL = Mathf.Max(wL, WristAbs(N, "Left"));
                { float rr = HandRoll(N, "Right"), rl = HandRoll(N, "Left"); rollMin = Mathf.Min(rollMin, rr); rollMax = Mathf.Max(rollMax, rr); rlMin = Mathf.Min(rlMin, rl); rlMax = Mathf.Max(rlMax, rl); }
                { float hy = N.b["Hips"].position.y - N.restPos["Hips"].y; hipSum += hy; hipMin = Mathf.Min(hipMin, hy); hipMax = Mathf.Max(hipMax, hy); }
                foreach (var s in Sides)
                {
                    float e = Bend(N.b[s + "Arm"], N.b[s + "ForeArm"], N.b[s + "Hand"]); elbowMin = Mathf.Min(elbowMin, e); elbowMax = Mathf.Max(elbowMax, e);
                    var fwd = N.b[s + "Hand"].position - N.b[s + "ForeArm"].position; var hd = N.b[s + "Hand"].rotation * (Quaternion.Inverse(N.restWorld[s + "Hand"]) * (N.restPos[s + "HandMiddle1"] - N.restPos[s + "Hand"]).normalized);
                    wristMax = Mathf.Max(wristMax, Vector3.Angle(fwd, hd) - Vector3.Angle(N.restPos[s + "Hand"] - N.restPos[s + "ForeArm"], N.restPos[s + "HandMiddle1"] - N.restPos[s + "Hand"]));
                    lowY = Mathf.Min(lowY, N.b[s + "ToeBase"].position.y, N.b[s + "Foot"].position.y);
                }
                if (sp.id == "pistol_run" && float.IsNaN(hipsDrop) && i < frames)
                {
                    float rl = Mathf.Min(N.restPos["LeftToeBase"].y, N.restPos["LeftFoot"].y), k = body.hipK;
                    res.log.AppendLine($"   #run {i,2}: hong {(N.b["Hips"].position.y - N.restPos["Hips"].y) * 100,6:F1} | Nam co chan T {(N.b["LeftFoot"].position.y - rl) * 100,6:F1} mui T {(N.b["LeftToeBase"].position.y - rl) * 100,6:F1} co chan P {(N.b["RightFoot"].position.y - rl) * 100,6:F1} mui P {(N.b["RightToeBase"].position.y - rl) * 100,6:F1} | X Bot hong {(body.X.b["Hips"].position.y - body.X.restPos["Hips"].y) * k * 100,6:F1} co T {(body.X.b["LeftFoot"].position.y - xRestLow) * k * 100,6:F1} mui T {(body.X.b["LeftToeBase"].position.y - xRestLow) * k * 100,6:F1} co P {(body.X.b["RightFoot"].position.y - xRestLow) * k * 100,6:F1} mui P {(body.X.b["RightToeBase"].position.y - xRestLow) * k * 100,6:F1}");
                }
                if (sp.id == "pistol_aim" && i == 0) res.log.AppendLine($"   tay phai trong khung nguc: moi {(Quaternion.Inverse(N.b["Spine2"].rotation) * (N.b["RightHand"].position - N.b["Spine2"].position)).ToString("F3")} | ngam da duyet {R.aimHandInChest.ToString("F3")}");
                var fr = new Dictionary<string, (Vector3, Quaternion)>(); foreach (var kv in N.b) fr[kv.Key] = (kv.Value.localPosition, kv.Value.localRotation);
                res.frames.Add(fr);
            }
            float restLow = Mathf.Min(N.restPos["LeftToeBase"].y, N.restPos["LeftFoot"].y);
            res.log.AppendLine($"{sp.id}: than {sp.body}{(arms != null ? " + tay " + sp.arms : "")}, {frames} khung 60fps ({frames / 60f:F2}s), mocap {body.speed:F2} m/s -> game {sp.speed:F2} (nhip x{rate:F2}); xuong don them toi da {clavMax:F1} do, tam voi {reachMax:F2}, tay trai lech cho do {gripErr * 100:F1} cm, khuyu gap {elbowMin:F0}-{elbowMax:F0} do, co tay be them toi da {wristMax:F0} do, luoi dao lech huong {bladeErr:F0} do, nong sung lech {barrelErr:F0} do, chan thap nhat {(lowY - restLow) * 100:F1} cm so voi dung nghi");
            res.log.AppendLine($"   co tay (goc tuyet doi, lon nhat): phai {wR:F0}, trai {wL:F0} do (ngam da duyet: phai {R.wristAimR:F0}, trai {R.wristAimL:F0}; mocap than {wSrc:F0}); xoay ban tay phai {rollMin:F0}..{rollMax:F0}, trai {rlMin:F0}..{rlMax:F0} do; sung doi cho toi da {shiftMax * 100:F1} cm; tay trai phai dung IK du phong {fallbacks} khung");
            res.log.AppendLine($"   hong so voi dung nghi: trung binh {hipSum / (frames + 1) * 100:F1} cm ({hipMin * 100:F1}..{hipMax * 100:F1}); chan X Bot thap nhat {srcLow * body.hipK * 100:F1} cm so voi dat cua no");
            res.log.AppendLine($"#drop {sp.id} {restLow - lowY}");
            return res;
        }

        // ------------------------------------------------------------------------------------------------ entry
        public static void Run()
        {
            var log = new StringBuilder();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player/Player.prefab"));
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var mb in go.GetComponentsInChildren<Behaviour>(true)) if (!(mb is Animator)) mb.enabled = false;
            var anim = go.GetComponentInChildren<Animator>(); anim.enabled = false;
            var N = Make(anim.transform, ""); var order = N.b.Keys.OrderBy(n => Depth(N.b[n])).ToList();
            var twist = go.GetComponentInChildren<ForearmTwist>(true);
            var v3 = AssetDatabase.LoadAssetAtPath<NamMotionData>(V3);
            var R = ReadRef(v3, N, order);
            log.AppendLine($"dao K1 so voi hong (game): {R.knifeFromHips.ToString("F3")}; luoi dao trong ban tay {R.bladeInHand.ToString("F2")}; ngam da duyet: co tay phai {R.wristAimR:F0}, trai {R.wristAimL:F0} do, xoay ban tay {R.rollAimR:F0} / {R.rollAimL:F0}, khuyu gap {R.bendAimR:F0} / {R.bendAimL:F0}; dao da duyet: co tay {R.wristKnife:F0}");
            foreach (var (a, b) in new[] { ("UpLeg", "Leg"), ("Leg", "Foot"), ("Foot", "ToeBase") }) log.AppendLine($"   chieu dai {a}: Nam {(N.restPos["Left" + b] - N.restPos["Left" + a]).magnitude * 100:F1} cm");
            var src = new Dictionary<string, Source>();
            foreach (var n in Specs.SelectMany(s => new[] { s.body, s.arms }).Where(n => n != null).Distinct().Concat(new[] { "R1_Running", "R2_Running", "Crouch_Walk_Forward" }).Distinct())
            { src[n] = Load(n, N); log.AppendLine($"nguon {n}: {src[n].len:F2}s, toc do tren Nam {src[n].speed:F2} m/s, he so hong {src[n].hipK:F3}, ban chan trai cham dat o pha {src[n].contact:F2}"); }
            log.AppendLine("moc chung (S1 khung 0): " + Canon(src, N, "S1_Pistol_Idle"));
            log.AppendLine("xoay ban tay trong game hien tai (V3): " + R.note);
            var results = new List<Result>();
            foreach (var sp in Specs)
            {
                var first = BuildClip(sp, src, N, order, R, twist);
                float drop = float.Parse(first.log.ToString().Split('\n').First(l => l.StartsWith("#drop")).Split(' ')[2]);
                foreach (var l in first.log.ToString().Split('\n').Where(l => l.StartsWith("   #run"))) log.AppendLine(l.TrimEnd());
                var r = BuildClip(sp, src, N, order, R, twist, drop);
                log.Append(string.Join("\n", r.log.ToString().Split('\n').Where(l => !l.StartsWith("#drop")))).AppendLine($"   (ha/nang hong {drop * 100:F1} cm de chan cham dat)");
                results.Add(r);
            }
            // ---- write a copy of NamMotionV3 with the locomotion clips replaced ----
            AssetDatabase.DeleteAsset(Out); AssetDatabase.CopyAsset(V3, Out);
            var d = AssetDatabase.LoadAssetAtPath<NamMotionData>(Out);
            int start = d.frames + 1, add = results.Sum(r => r.frames.Count);
            int refPistol = v3.Find("pistol_aim").start, refKnife = v3.Find("knife_idle").start;
            foreach (var tr in d.bones)
            {
                var list = tr.poses.ToList();
                foreach (var r in results) foreach (var f in r.frames)
                    if (f.TryGetValue(tr.name, out var v)) list.Add(new Map01PistolAnimationData.Pose { position = v.p, rotation = v.r, scale = Vector3.one });
                    else list.Add(tr.poses[0]);
                tr.poses = list.ToArray();
            }
            foreach (var p in d.props)
            {
                int rf = p.key == "Pistol" ? refPistol : p.key == "Knife" ? refKnife : 1;
                p.root.poses = p.root.poses.Concat(Enumerable.Repeat(p.root.poses[rf - 1], add)).ToArray();
                foreach (var part in p.parts)
                {
                    part.track.poses = part.track.poses.Concat(Enumerable.Repeat(part.track.poses[Mathf.Min(rf - 1, part.track.poses.Length - 1)], add)).ToArray();
                    if (part.visible != null && part.visible.Length > 0) part.visible = part.visible.Concat(Enumerable.Repeat(part.visible[Mathf.Min(rf - 1, part.visible.Length - 1)], add)).ToArray();
                }
            }
            var clips = d.clips.ToList(); int at = start;
            foreach (var r in results)
            {
                var c = clips.FirstOrDefault(x => x.id == r.id);
                if (c == null) { c = new NamMotionData.Clip { id = r.id, label = "MOCAP " + r.id, prop = r.id.StartsWith("pistol") ? "Pistol" : "Knife" }; clips.Add(c); }
                c.start = at; c.end = at + r.frames.Count - 1; c.label = "MOCAP 28-11 " + r.id;
                var spc = Specs.First(x => x.id == r.id);
                if (spc.tEvent > 0) { float fr = Mathf.InverseLerp(spc.srcStart, spc.srcEnd, spc.tEvent); if (spc.reverse) fr = 1 - fr; c.label += "|event=" + (at + Mathf.RoundToInt(fr * (r.frames.Count - 1))); }
                else if (R.events.TryGetValue(r.id, out var ev)) c.label += "|event=" + (at + Mathf.RoundToInt((float)ev.local / (ev.frames - 1) * (r.frames.Count - 1)));
                at += r.frames.Count;
            }
            d.clips = clips.ToArray(); d.frames = at - 1;
            EditorUtility.SetDirty(d); AssetDatabase.SaveAssets();
            log.AppendLine($"ghi {Out}: {d.frames} khung (them {add})");
            foreach (var c in d.clips.Where(c => c.label != null && c.label.Contains("|event="))) log.AppendLine($"  su kien {c.id}: {c.label} ({c.start}-{c.end})");
            foreach (var s in src.Values) Object.DestroyImmediate(s.go);
            Directory.CreateDirectory("Logs/ZZMocap"); File.WriteAllText("Logs/ZZMocap/build.txt", log.ToString());
            EditorApplication.Exit(0);
        }
    }
}
