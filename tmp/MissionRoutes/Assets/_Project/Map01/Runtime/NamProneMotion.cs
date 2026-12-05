using System.Linq;
using ShadowVale.Gameplay.Combat;
using ShadowVale.Gameplay.Player;
using UnityEngine;

namespace ShadowVale.Map01
{
    /// <summary>Shared full-body crawl for both maps; the CharacterController owns travel.</summary>
    [DefaultExecutionOrder(80)]
    public sealed class NamProneMotion : MonoBehaviour
    {
        CharacterHudSession mission;
        PlayerController movement;
        PlayerCombat combat;
        Map01NamActions actions;
        bool pistolWas; float pistolAwayAt = -100, pistolShows;
        Map01Inventory bag;
        Animator actor;
        ForearmTwist twist;
        bool ownsTwist;
        Behaviour standingGrip; bool gripWasOn; // the standing AK support-hand correction: the prone takes carry their own left hand
        NamProneAnimationData data;
        Transform[] bones;
        Map01PistolAnimationData.Pose[] previous;
        Map01PistolAnimationData.Pose[] displayed;
        string selected;
        float weight, clock, idleClock, moving, aim, lastStab = -100, change = 1;
        // 29/11 Blender set (nam_dung.py): the crawl take covers 1.12 m in its 2.4 s (nam_bo.py: two 56 cm cycles, planted elbows); a stab lying down lasts 0.8 s.
        const float CrawlMetresPerSecond = .467f, StabSeconds = .8f;
        Weapon seatedWeapon;
        Renderer gripRenderer, receiverRenderer, magazineRenderer;
        Transform rightHand;
        Transform oldMagazine, newMagazine;
        Renderer[] hiddenMagazines;
        bool[] magazineEnabled;
        Quaternion magazineHome;
        Vector3 magazineOffset;
        ReloadMagazineCarrier magazineCarrier;
        bool reloadingPose, heldThrow;
        float heldThrowAt = -100;
        Map01StoneThrow stones;
        Map01Mosin mosin;
        /// <summary>Lying down, the throw is this motion's too (grenade_* / stone_* takes); NamMotionRefresh only keeps the thing in the hand.</summary>
        public bool OwnsThrows => data != null && data.Find("grenade_throw") != null;
        public bool CanReloadProne => enabled && data != null && data.Find("reload") != null
            && combat != null && combat.EquippedIsGun && Available;
        public float ReloadPoseProgress { get; private set; }
        public float PoseWeight => weight;
        public string SelectedPose => selected;
        public static NamProneMotion Install(CharacterHudSession owner)
        {
            if (owner?.player == null) return null;
            var result = owner.player.GetComponent<NamProneMotion>();
            if (result != null)
            {
                result.BindSession(owner);
                return result;
            }
            var data = Resources.Load<NamProneAnimationData>("Animations/NamProne");
            if (data == null) { Debug.LogError("Missing shared Nam prone animation data."); return null; }
            result = owner.player.gameObject.AddComponent<NamProneMotion>();
            result.data = data;
            result.actor = owner.player.GetComponentInChildren<Animator>();
            var nodes = result.actor.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            result.bones = data.Find("unarmed").bones.Select(t => nodes[t.name]).ToArray();
            result.previous = new Map01PistolAnimationData.Pose[result.bones.Length];
            result.displayed = new Map01PistolAnimationData.Pose[result.bones.Length];
            result.twist = result.actor.GetComponent<ForearmTwist>();
            result.rightHand = result.actor.GetBoneTransform(HumanBodyBones.RightHand);
            result.BindSession(owner);
            return result;
        }
        void BindSession(CharacterHudSession owner)
        {
            mission = owner;
            if (combat != null) combat.Attacked -= Attacked;
            movement = owner.player.GetComponent<PlayerController>(); combat = owner.ModernCombat;
            if (combat != null) combat.Attacked += Attacked;
            actions = owner.player.GetComponent<Map01NamActions>(); bag = owner.GetComponent<Map01Inventory>();
            movement.ProneAllowed = () => Available && movement.enabled && !combat.IsReloading;
            combat.ProneReloadAvailable = () => this != null && CanReloadProne;
            PlayerStealthAdapter.For(owner.player.gameObject).VisibilityProbe = () => VillageRiceInstances.Conceals(movement) ? 0f : 1f;
            enabled = true;
        }
        void Attacked(WeaponKind kind, Vector3 at) { if (kind == WeaponKind.Knife) lastStab = Time.time; }
        void OnDestroy() { if (combat != null) combat.Attacked -= Attacked; }
        bool CinematicOwnsPose => mission?.Cinematic == true || actor == null || actor.runtimeAnimatorController == null;
        bool Available => mission != null && !CinematicOwnsPose && !(mission.ModernHealth?.IsDead ?? false)
            && !(actions != null && actions.Busy) && !(mission.Binoculars?.Binoculars ?? false);
        void LateUpdate()
        {
            if (data == null || actor == null || movement == null) return;
            bool active = movement.IsProne && Available;
            bool reload = active && combat.IsReloading && CanReloadProne;
            if (reloadingPose && !reload) {
                RestoreMagazines();
                // Leaving prone cancels this take and its actual ammo transaction together.
                if (combat.IsReloading) combat.CancelReload();
            }
            reloadingPose = reload;
            // Standing story actions get their original full-body pose.
            if (movement.IsProne && !Available) movement.TrySetProne(false);
            weight = CinematicOwnsPose ? 0 : Mathf.MoveTowards(weight, active ? 1 : 0, Time.deltaTime / .24f);
            if (weight > 0 && !ownsTwist && twist != null) { twist.BeginAuthoredPose(); ownsTwist = true; }
            StandingGrip(weight <= .5f);
            if (weight <= 0) { ReleaseTwist(); selected = null; return; }
            if (movement.PlanarSpeed > .03f) clock += Time.deltaTime * Mathf.Clamp(movement.PlanarSpeed / CrawlMetresPerSecond, 0, 1.5f);
            idleClock += Time.deltaTime * .5f;
            moving = Mathf.MoveTowards(moving, movement.PlanarSpeed > .03f ? 1 : 0, Time.deltaTime / .3f);
            string kind = bag != null && bag.ThrowableEquipped ? (bag.Throwable == "stone" ? "stone" : "grenade")
                : combat == null || combat.EquippedKind == WeaponKind.Unarmed ? "unarmed"
                : combat.EquippedKind == WeaponKind.Knife ? "knife"
                : combat.EquippedKind == WeaponKind.Pistol && data.Find("pistol") != null ? "pistol" : "rifle";
            // The K-54 stays in the hand until its holster take lets go of it: the pistol's own hold until then, not the long gun's fist.
            bool pistolOn = combat != null && combat.EquippedKind == WeaponKind.Pistol && !(bag != null && bag.ThrowableEquipped);
            if (pistolWas && !pistolOn && !(bag != null && bag.ThrowableEquipped)) { pistolAwayAt = Time.time; pistolShows = movement.TryGetComponent<NamMotionRefresh>(out var standing) ? standing.PistolShowsSeconds : 0; }
            pistolWas = pistolOn;
            if (kind != "pistol" && data.Find("pistol") != null && Time.time - pistolAwayAt < pistolShows) kind = "pistol";
            if (reload) kind = "reload";
            // Throws lying down (Blender, nem nam): prepare -> wind -> hold -> throw, cut from one movement, on the same clock as the standing takes.
            float throwFrame = 0; bool chained = false;
            bool throwing = OwnsThrows && actions != null && (actions.ThrowableHeld || actions.ThrowableReleasing);
            if (throwing) {
                if (stones == null) stones = mission.GetComponent<Map01StoneThrow>();
                string item = actions.StoneActionPlaying && stones != null ? stones.Item : bag?.Throwable;
                string set = item == "stone" || item == null ? "stone" : "grenade", phase;
                if (actions.ThrowableHeld && !heldThrow) heldThrowAt = Time.time;
                heldThrow = actions.ThrowableHeld;
                float prepare = data.Find(set + "_prepare").bones[0].poses.Length / 60f, wind = data.Find(set + "_wind").bones[0].poses.Length / 60f, t = Time.time - heldThrowAt;
                if (actions.ThrowableReleasing) { phase = "_throw"; throwFrame = 1 + actions.ThrowableElapsed * 60; }
                else if (t < prepare) { phase = "_prepare"; throwFrame = 1 + t * 60; }
                else if (t < prepare + wind) { phase = "_wind"; throwFrame = 1 + (t - prepare) * 60; }
                else { phase = "_hold"; throwFrame = 1 + Mathf.Repeat((t - prepare - wind) * 60, 60); }
                kind = set + phase;
                chained = selected != null && selected != kind && selected.StartsWith(set + "_") && !selected.EndsWith("_still") && change >= 1
                    && (selected.EndsWith("_prepare") && phase == "_wind" || selected.EndsWith("_wind") && phase == "_hold" || selected.EndsWith("_hold") && phase == "_throw");
            } else heldThrow = false;
            if (kind != selected) {
                // Animator has already evaluated its standing pose this frame.
                // Continue from the last prone output, including interrupted blends.
                for (int i = 0; i < bones.Length; i++) previous[i] = selected == null
                    ? Map01PistolAnimationData.Pose.Read(bones[i]) : displayed[i];
                selected = kind; change = chained ? 1 : 0;
            }
            change = Mathf.MoveTowards(change, 1, Time.deltaTime / .2f);
            aim = Mathf.MoveTowards(aim, combat != null && combat.EquippedIsGun && (combat.IsAiming || combat.AttackCooldownRemaining > 0) ? 1 : 0, Time.deltaTime / .3f);
            // Each gun has its own reload: the AK / M16 magazine, the K-54's two hands, the Mosin's bolt and five rounds.
            var take = reload && combat.EquippedKind == WeaponKind.Pistol && data.Find("reload_pistol") != null ? data.Find("reload_pistol")
                : reload && combat.EquippedKind == WeaponKind.Sniper && data.Find("reload_sniper") != null ? data.Find("reload_sniper") : data.Find(kind);
            var aimed = data.Find(kind == "pistol" ? "pistol_aim" : "aim");
            var still = reload || throwing ? null : data.Find(kind + "_still"); var stab = kind == "knife" ? data.Find("knife_attack") : null;
            float stabAt = (Time.time - lastStab) / StabSeconds, go = still == null ? 1 : Mathf.SmoothStep(0, 1, moving);
            float stabWeight = stab == null || stabAt >= 1 ? 0 : Mathf.SmoothStep(0, 1, stabAt / .1f) * (1 - Mathf.SmoothStep(0, 1, (stabAt - .8f) / .2f));
            float stillFrame = 1 + Mathf.Repeat(idleClock * data.fps, data.frames - 1);
            float frame = 1 + Mathf.Repeat(clock * data.fps, data.frames - 1);
            if (reload) {
                ReloadPoseProgress = combat.ReloadProgress;
                float progress = ReloadPoseProgress;
                if (take.name == "reload_sniper") { // the Mosin's own clock: it skips the rounds that are not needed
                    if (mosin == null) mosin = movement.GetComponent<Map01Mosin>();
                    if (mosin != null) progress = Mathf.InverseLerp(251, 551, mosin.SourceFrame);
                }
                frame = 1 + progress * (take.bones[0].poses.Length - 1);
            }
            if (throwing) frame = Mathf.Clamp(throwFrame, 1, take.bones[0].poses.Length);
            for (int i = 0; i < bones.Length; i++) {
                var pose = take.bones[i].At(frame);
                if (go < 1) pose = Map01PistolAnimationData.Pose.Mix(still.bones[i].At(stillFrame), pose, go);
                if (kind == "rifle" || kind == "pistol") pose = Map01PistolAnimationData.Pose.Mix(pose, aimed.bones[i].At(stillFrame), Mathf.SmoothStep(0, 1, aim));
                if (stabWeight > 0) pose = Map01PistolAnimationData.Pose.Mix(pose, stab.bones[i].At(1 + stabAt * (data.frames - 1)), stabWeight);
                if (change < 1) pose = Map01PistolAnimationData.Pose.Mix(previous[i], pose, Mathf.SmoothStep(0, 1, change));
                displayed[i] = pose;
                pose.Apply(bones[i], weight);
            }
            if (reload && take.name == "reload_sniper" && take.grip?.poses != null && take.grip.poses.Length > 0) {
                var gun = combat.WeaponFor(combat.EquippedKind); var seat = take.grip.At(frame);
                if (gun != null && gun.transform.parent == rightHand) {
                    gun.transform.localPosition = Vector3.Lerp(gun.transform.localPosition, seat.position, weight);
                    gun.transform.localRotation = Quaternion.Slerp(gun.transform.localRotation, seat.rotation, weight);
                }
                combat.GunPresentationReady = true;
            }
            else if (reload && take.name == "reload_pistol") combat.GunPresentationReady = true;
            else if((kind == "rifle" || reload) && take.grip?.poses != null && take.grip.poses.Length > 0 && aimed?.grip?.poses != null && aimed.grip.poses.Length > 0 && combat != null) {
                var gun = combat.WeaponFor(combat.EquippedKind);
                if(gun != seatedWeapon) {
                    seatedWeapon = gun;
                    gripRenderer = gun != null ? gun.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name.StartsWith("bl_grip_low")) : null;
                    receiverRenderer = gun != null ? gun.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name.StartsWith("ul_dustcover")) : null;
                    magazineRenderer = gun != null ? gun.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name.StartsWith("bm_magazine_low")) : null;
                }
                if(gun != null) {
                    // 29/11: the Blender takes are authored with the rifle upright in the hands, so the seat is used as it is.
                    var seat=take.grip.At(frame);
                    if (go<1 && still?.grip?.poses != null && still.grip.poses.Length>0) seat=Map01PistolAnimationData.Pose.Mix(still.grip.At(stillFrame), seat, go);
                    if (!reload) seat=Map01PistolAnimationData.Pose.Mix(seat, aimed.grip.At(stillFrame), Mathf.SmoothStep(0, 1, aim));
                    Vector3 center=rightHand.TransformPoint(seat.position);
                    Quaternion facing=rightHand.rotation*seat.rotation;
                    // The muzzle marker only promises a forward axis. Derive roll from
                    // actual receiver/magazine geometry rather than its arbitrary up axis.
                    Vector3 up=receiverRenderer != null && magazineRenderer != null
                        ? receiverRenderer.bounds.center-magazineRenderer.bounds.center
                        : combat.EquippedKind == WeaponKind.Sniper ? gun.transform.forward : gun.Muzzle.up; // the Mosin: barrel -X, sights +Z
                    Quaternion current=Quaternion.LookRotation(gun.Muzzle.forward,up);
                    Vector3 pivot=rightHand.position;
                    Vector3 held=gun.transform.InverseTransformPoint(center); // a gun without the AK parts: the spot its own carry keeps in the fist
                    Quaternion turn=Quaternion.Slerp(Quaternion.identity,facing*Quaternion.Inverse(current),weight);
                    gun.transform.SetPositionAndRotation(pivot+turn*(gun.transform.position-pivot),turn*gun.transform.rotation);
                    if(gripRenderer != null)gun.transform.position+= (center-gripRenderer.bounds.center)*weight;
                    else gun.transform.position+= (center-gun.transform.TransformPoint(held))*weight;
                    // Mosin keeps its internal magazine and per-round ammo commits. Only
                    // the body gesture is shared; no detachable AK magazine is fabricated.
                    if (reload && combat.EquippedKind != WeaponKind.Sniper) PresentMagazines(gun, take, frame);
                }
                combat.GunPresentationReady=true;
            }
            else if (kind == "pistol") combat.GunPresentationReady=true;
        }
        void PresentMagazines(Weapon gun, NamProneAnimationData.Take take, float frame)
        {
            if (oldMagazine == null) {
                hiddenMagazines=gun.ReloadModel.GetComponentsInChildren<Renderer>(true)
                    .Where(r=>r.gameObject.activeInHierarchy && r.name.IndexOf("magazine",System.StringComparison.OrdinalIgnoreCase)>=0).ToArray();
                magazineEnabled=hiddenMagazines.Select(r=>r.enabled).ToArray();
                if(hiddenMagazines.Length==0)return;
                var center=hiddenMagazines.Aggregate(Vector3.zero,(sum,r)=>sum+r.bounds.center)/hiddenMagazines.Length;
                magazineHome=Quaternion.Inverse(actor.transform.rotation);
                magazineOffset=actor.transform.InverseTransformPoint(center)-take.oldMagazine.At(1).position;
                magazineCarrier=GetComponentInChildren<ReloadMagazineCarrier>();
                if(magazineCarrier!=null)magazineCarrier.ExternalPose=true;
                oldMagazine=new GameObject("Prone reload old magazine").transform;
                oldMagazine.SetPositionAndRotation(center,Quaternion.identity);
                foreach(var source in hiddenMagazines) {
                    var mesh=source.GetComponent<MeshFilter>();if(mesh==null)continue;
                    var part=new GameObject(source.name);part.layer=source.gameObject.layer;
                    part.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);
                    part.transform.localScale=source.transform.lossyScale;
                    part.AddComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
                    var renderer=part.AddComponent<MeshRenderer>();renderer.sharedMaterials=source.sharedMaterials;renderer.enabled=source.enabled;
                    part.transform.SetParent(oldMagazine,true);
                }
                newMagazine=Instantiate(oldMagazine.gameObject).transform;newMagazine.name="Prone reload replacement magazine";
                oldMagazine.SetParent(actor.transform,true);newMagazine.SetParent(actor.transform,true);
                for(int i=0;i<hiddenMagazines.Length;i++)hiddenMagazines[i].enabled=false;
            }
            if(oldMagazine==null)return;
            int key=Mathf.Clamp(Mathf.FloorToInt(frame-1),0,take.oldVisible.Length-1);
            void Place(Transform prop,Map01PistolAnimationData.Track track,bool visible) {
                var pose=track.At(frame);
                float u=(frame-1)/(take.oldVisible.Length-1);
                float seated=prop==oldMagazine ? 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.1f,.3f,u))
                    : Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,.84f,u));
                prop.localPosition=pose.position+magazineOffset*seated;prop.localRotation=pose.rotation*magazineHome;
                prop.gameObject.SetActive(visible);
            }
            Place(oldMagazine,take.oldMagazine,take.oldVisible[key]);Place(newMagazine,take.newMagazine,take.newVisible[key]);
        }
        void RestoreMagazines()
        {
            if(hiddenMagazines!=null)for(int i=0;i<hiddenMagazines.Length;i++)if(hiddenMagazines[i]!=null)hiddenMagazines[i].enabled=magazineEnabled[i];
            if(oldMagazine!=null)Destroy(oldMagazine.gameObject);if(newMagazine!=null)Destroy(newMagazine.gameObject);
            oldMagazine=newMagazine=null;hiddenMagazines=null;magazineEnabled=null;ReloadPoseProgress=0;
            if(magazineCarrier!=null)magazineCarrier.ExternalPose=false;magazineCarrier=null;
        }
        void StandingGrip(bool on)
        {
            if (standingGrip == null) {
                if (on) return;
                standingGrip = movement.GetComponentsInChildren<MonoBehaviour>(true).FirstOrDefault(b => b != null && b.GetType().Name == "RifleLeftHandGrip");
                if (standingGrip == null) return;
                gripWasOn = standingGrip.enabled;
            }
            if (!on) standingGrip.enabled = false;
            else { standingGrip.enabled = gripWasOn; standingGrip = null; }
        }
        void ReleaseTwist() { if (ownsTwist && twist != null) twist.EndAuthoredPose(); ownsTwist = false; }
        void OnDisable() { RestoreMagazines(); if(reloadingPose && combat!=null)combat.CancelReload(); reloadingPose=false; ReleaseTwist(); if (standingGrip != null) StandingGrip(true); weight = 0; selected = null; if (movement != null) movement.RestoreMotion(false); }
    }
}
