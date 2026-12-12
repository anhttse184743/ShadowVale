using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ShadowVale.Gameplay.Combat;
using ShadowVale.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShadowVale.Map01
{
    /// <summary>
    /// 11/12 step 2: the lessons are Hùng's last mission (scout the wooden jetty), numbered 0–9 as in
    /// Docs/Handoff/HuongDanTanThu_ThietKeLai_2026-12-09.md §3. Old Move+Sprint became LeaveBase, Crouch became EnemyZone.
    /// </summary>
    public enum TutorialStep { Briefing, LeaveBase, EnemyZone, Weapons, StoneKnife, Shoot, Heal, Squad, Scout, Return, Capture }

    /// <summary>In-session checkpoints, one per lesson. World results, never input alone, finish a lesson.</summary>
    public sealed partial class TutorialDirector : MonoBehaviour, IMapObjectives
    {
        public const string SceneName = "Map00_Tutorial";
        public Transform[] lessonStarts = Array.Empty<Transform>();
        public Map01EnemyController knifeGuard, shootingGuard;
        [Tooltip("The bush the knife lesson hides in first; the knife guard stands just in front of it, his back to it.")]
        public Transform knifeBush;
        public Map01EnemyController[] squad = Array.Empty<Map01EnemyController>(), patrol = Array.Empty<Map01EnemyController>();
        public TutorialNoiseTrap noiseTrap;
        public TutorialPromptUI promptUI;
        public TutorialStep Step { get; private set; }
        public bool IsComplete => false; // Scene transition owns the ending; Map 1's complete-stage gate is unrelated.
        public bool Failed { get; private set; }
        public string FailureReason { get; private set; }
        public bool AwaitingArrival { get; private set; }
        public string KeyLabel { get; private set; } = "W A S D";
        public string Instruction { get; private set; } = "Giữ W/A/S/D đi tới gặp chỉ huy ở bàn nhiệm vụ";
        /// <summary>An optional move for the current lesson, shown on its own line (null when there is none).</summary>
        public string Tip { get; private set; }
        public float Progress { get; private set; }
        public bool CuePending { get; private set; }
        public bool Transitioning { get; private set; }
        public int RetryCount { get; private set; }
        public string LessonTitle => Titles[(int)Step];
        public const string MissionName = "Trinh sát bến cầu gỗ";
        /// <summary>Missions 1–9 are counted; the briefing (0) and the capture film are not.</summary>
        public const int MissionCount = 9;
        /// <summary>"Nhiệm vụ: Trinh sát bến cầu gỗ — 4/9: Chốt gác thứ nhất".</summary>
        public string MissionLine => Step == TutorialStep.Briefing || Step == TutorialStep.Capture
            ? $"Nhiệm vụ: {MissionName} — {LessonTitle}" : $"Nhiệm vụ: {MissionName} — {(int)Step}/{MissionCount}: {LessonTitle}";
        public string ObjectiveText => AwaitingArrival ? MissionLine + " (theo dấu chỉ dẫn)" : MissionLine;
        private static readonly string[] Titles = { "Nhận lệnh", "Rời căn cứ", "Vào vùng địch", "Chuẩn bị vũ khí", "Chốt gác thứ nhất", "Bị phát hiện", "Bị thương nhẹ", "Đầu cầu", "Trinh sát hàng", "Rút về báo cáo", "Hùng bị phát hiện" };
        /// <summary>What Hùng says as each mission begins (subtitles only, director's choice 11/12).</summary>
        private static readonly string[] Openers = { null,
            "Hùng: Phải ra tới bến trước khi chúng bốc xong hàng.",
            "Hùng: Qua bãi ngập này là vùng địch. Phải đi thật khẽ.",
            "Hùng: Kiểm tra lại súng và dao trước khi đi tiếp.",
            "Hùng: Có lính gác chắn đường mòn. Phải hạ nó thật êm.",
            "Hùng: Nó thấy mình rồi! Phải hạ nó trước khi nó gọi thêm người.",
            "Hùng: Vừa bị đạn sượt qua. Phải băng lại trước khi đi tiếp.",
            "Hùng: Cả một tổ lính giữ đầu cầu. Phải tìm chỗ nấp.",
            "Hùng: Hàng chất đầy trên cầu. Phải đếm cho kỹ.",
            "Hùng: Đủ rồi. Về báo cáo thôi.", null };
        public static string Opener(TutorialStep step) => Openers[(int)step];
        /// <summary>Mission 2: a footstep louder than this (m) carries to the enemy zone. Sneaking steps are 3 m.</summary>
        public const float QuietRadius = 3.5f;
        public int LoudSteps { get; private set; }
        public float LastLoudRadius { get; private set; }
        private Map01Mission mission;
        private Map01Inventory inventory;
        private TutorialTimeControl clock;
        private TutorialScouting scouting;
        private Vector3 lastPosition;
        private Quaternion cameraStart;
        private float distance, beganAt, advanceAt = -1;
        private bool moved, looked, rifle, knife, stoneHeard, hid, aimed, shot, reloading, reloaded, healed;
        private bool killedWithRifle, hasBriefing, sneakSeen;
        private int reloadReserveBefore;
        private string cue;
        private Checkpoint checkpoint;

        private sealed class Checkpoint
        {
            public Vector3 position; public Quaternion rotation, camera;
            public float hp, stamina; public ForestIngredient[] items; public int stones, magazine;
            public WeaponKind weapon;
            public bool crouched, awaitingArrival;
            public readonly Dictionary<Map01EnemyController, Map01EnemyController.Snapshot> enemies = new();
        }

        private IEnumerator Start()
        {
            mission = GetComponent<Map01Mission>(); inventory = GetComponent<Map01Inventory>();
            clock = GetComponent<TutorialTimeControl>(); scouting = GetComponent<TutorialScouting>();
            yield return null; // Mission.Start binds player/combat and creates the magazine first.
            if (!mission.IsInitialized) yield break;
            mission.RetryRequested = RetryStep;
            mission.StopRequested = () => Failed;
            inventory.ItemUsed += OnItemUsed;
            mission.ModernCombat.Attacked += OnAttack;
            shootingGuard.GetComponent<Health>().onDied.AddListener(OnShootingGuardDied);
            mission.ModernCombat.TrySpecialMelee = TryKnife;
            mission.NoiseEmitted += OnNoise;
            hasBriefing = SetUpBriefing();
            foreach (var enemy in squad) enemy.SquadId = "T3";
            knifeGuard.HoldsPost = true; // The knife lesson's sentry looks round at a sound but never walks into Hùng's bush.
            foreach (var enemy in AllEnemies()) { enemy.gameObject.SetActive(true); enemy.BindMission(mission); mission.Noise.Unregister(enemy); enemy.gameObject.SetActive(false); }
            BeginStep(hasBriefing ? TutorialStep.Briefing : TutorialStep.LeaveBase);
        }
        /// <summary>
        /// How close to a lesson marker counts as arrived. The scouting spot is on the jetty deck 4.4 m past the dry-branch
        /// trap (trigger 1.3 m deep): arriving at 5 m left Hùng standing inside the trap, so lowering the binoculars started the
        /// capture at once, with no walk back (bot playthrough 12/12). On the deck he must reach the marker itself.
        /// </summary>
        public static float ArrivalRadius(TutorialStep step) => step == TutorialStep.Scout ? 2f : 5f;
        /// <summary>Where a mission starts: the briefing beside the commander, mission 1 just outside the shelter door
        /// (Lesson 0), the rest at their own Lesson anchor (Lesson 1, 14 m up the trail, is mission 1's waymark).</summary>
        public Vector3 LessonStart(TutorialStep step) => step == TutorialStep.Briefing && briefingSpot != null ? briefingSpot.position
            : lessonStarts[step == TutorialStep.Briefing || step == TutorialStep.LeaveBase ? 0 : (int)step].position;
        private IEnumerable<Map01EnemyController> AllEnemies() => new[] { knifeGuard, shootingGuard }.Concat(squad).Concat(patrol).Where(e => e != null).Distinct();
        private IEnumerable<Map01EnemyController> CurrentEnemies() => Step == TutorialStep.StoneKnife ? new[] { knifeGuard }
            : Step == TutorialStep.Shoot ? new[] { shootingGuard } : Step == TutorialStep.Squad ? squad : Array.Empty<Map01EnemyController>();
        public bool TryGetObjectiveTarget(out Vector3 target, out string label)
        {
            label = Titles[(int)Step];
            target = Step == TutorialStep.Capture ? transform.position : LessonStart(Step);
            if (Step == TutorialStep.Briefing && Commander != null) { target = Commander.transform.position; label = "CHỈ HUY"; }
            if (Step == TutorialStep.LeaveBase && !AwaitingArrival) target = lessonStarts[1].position;
            if (Step == TutorialStep.Scout && !AwaitingArrival && scouting != null && scouting.supplyCache != null) target = scouting.supplyCache.position;
            if (Step == TutorialStep.StoneKnife && !AwaitingArrival && !hid && knifeBush != null) { target = knifeBush.position; label = "BỤI CÂY — ẨN NẤP"; }
            return !Failed && !Transitioning && Step != TutorialStep.Capture;
        }
        private void BeginStep(TutorialStep step)
        {
            CancelTargetReveal();
            Step = step; Failed = false; FailureReason = null; checkpoint = null; advanceAt = -1;
            distance = Progress = 0; moved = looked = rifle = knife = stoneHeard = hid = aimed = shot = reloading = reloaded = healed = false;
            killedWithRifle = false; LoudSteps = 0; LastLoudRadius = 0; sneakSeen = false;
            if (step == TutorialStep.Briefing) ResetBriefing();
            cue = null; Tip = null; beganAt = Time.time; scouting.ResetScan(); clock.SetSlow(false);
            noiseTrap.gameObject.SetActive(step == TutorialStep.Return);
            foreach (var enemy in AllEnemies()) { mission.Noise.Unregister(enemy); enemy.gameObject.SetActive(false); }
            lastPosition = mission.player.position; cameraStart = mission.gameCamera.transform.rotation;
            AwaitingArrival = Vector3.Distance(mission.player.position, LessonStart(step)) > 5f && step != TutorialStep.Return && step != TutorialStep.Briefing;
            if (!AwaitingArrival) PrepareLesson(); else CaptureCheckpoint();
        }
        private void PrepareLesson()
        {
            AwaitingArrival = false;
            foreach (var enemy in CurrentEnemies().Where(e => e != null)) {
                enemy.gameObject.SetActive(true); mission.RegisterEnemy(enemy); enemy.ReturnToPost();
            }
            // Each combat lesson has enough resources regardless of what was spent before it.
            if (Step == TutorialStep.StoneKnife && inventory.Stones < mission.Settings.startingStones)
                inventory.Add("stone", mission.Settings.startingStones - inventory.Stones);
            if (Step == TutorialStep.Shoot || Step == TutorialStep.Squad) {
                inventory.Add("ammo_rifle", Mathf.Max(0, StartingCount("ammo_rifle") - inventory.Count("ammo_rifle")));
                mission.ModernCombat.RestoreMagazine(mission.Settings.tutorialMagazine);
            }
            if (Step == TutorialStep.Heal) {
                inventory.Add("medkit_small", Mathf.Max(0, Mathf.Max(1, StartingCount("medkit_small")) - inventory.Count("medkit_small")));
                if (mission.PlayerHealth >= mission.Settings.playerHP)
                    mission.RestoreHealthFromSave(mission.Settings.playerHP - mission.Settings.tutorialPracticeDamage);
            }
            if (Opener(Step) != null) mission.Say(Opener(Step), 4);
            lastPosition = mission.player.position; cameraStart = mission.gameCamera.transform.rotation; beganAt = Time.time;
            CaptureCheckpoint();
            StartTargetReveal();
        }
        private void CaptureCheckpoint()
        {
            checkpoint = new Checkpoint { position = mission.player.position, rotation = mission.player.rotation,
                camera = mission.gameCamera.transform.rotation, hp = mission.PlayerHealth, stamina = mission.Stamina,
                items = inventory.CaptureItems(), stones = inventory.Stones, weapon = mission.ModernCombat.EquippedKind,
                magazine = mission.ModernCombat.RoundsInMagazine, crouched = mission.Crouched, awaitingArrival = AwaitingArrival };
            foreach (var enemy in CurrentEnemies().Where(e => e != null && e.gameObject.activeInHierarchy)) checkpoint.enemies[enemy] = enemy.Capture();
        }
        private int StartingCount(string id) => mission.Settings.startingItems?.FirstOrDefault(i => i.item_id == id)?.count ?? 0;
        public void RetryStep()
        {
            if (checkpoint == null || Transitioning || Step == TutorialStep.Capture) return;
            CancelTargetReveal();
            RetryCount++; clock.SetSlow(false); scouting.ResetScan();
            Map01NamActions.For(mission)?.CancelAction(); GetComponent<Map01StoneThrow>()?.Cancel();
            mission.CloseGameplayPanel(); mission.Alarmed = false;
            var body = mission.player.GetComponent<CharacterController>(); body.enabled = false;
            mission.player.SetPositionAndRotation(checkpoint.position, checkpoint.rotation); body.enabled = true;
            mission.ModernPlayer.enabled = true; mission.ModernPlayer.RestoreMotion(checkpoint.crouched); mission.Crouched = checkpoint.crouched;
            mission.ModernCombat.enabled = true; mission.ModernCombat.RestoreAfterCinematic();
            GetComponent<Map01Hud>()?.ClearIncomingFire();
            mission.RestoreHealthFromSave(checkpoint.hp); mission.SetStamina(checkpoint.stamina);
            inventory.RestoreFromSave(checkpoint.items, checkpoint.stones, null, 0);
            inventory.SuppressFire = true;
            mission.ModernCombat.Equip(checkpoint.weapon); mission.ModernCombat.RestoreMagazine(checkpoint.magazine);
            mission.ModernCombat.RestoreAttackCooldown(0);
            mission.gameCamera.GetComponent<ThirdPersonCamera>()?.RestoreLook(checkpoint.camera);
            foreach (var pair in checkpoint.enemies) { pair.Key.ReturnToPost(); pair.Key.RestoreSnapshot(pair.Value); }
            Failed = false; FailureReason = null; CuePending = false; cue = null; Tip = null;
            AwaitingArrival = checkpoint.awaitingArrival;
            advanceAt = -1; Progress = distance = 0; moved = looked = rifle = knife = stoneHeard = hid = aimed = shot = reloading = reloaded = healed = false;
            killedWithRifle = false; LoudSteps = 0; LastLoudRadius = 0; sneakSeen = false;
            if (Step == TutorialStep.Briefing) ResetBriefing();
            lastPosition = checkpoint.position; cameraStart = checkpoint.camera; beganAt = Time.time;
            clock.Apply();
            if (!AwaitingArrival) StartTargetReveal();
        }
        public void Fail(string reason)
        {
            if (Failed || Transitioning) return;
            CancelTargetReveal();
            Failed = true; FailureReason = reason; CuePending = false; clock.SetSlow(false);
        }
        /// <param name="slow">Slow time while the cue waits. Off where timing matters (sneaking up on a guard).</param>
        private void Cue(string key, string text, bool accepted, bool slow = true)
        {
            if (cue != key + text) { cue = key + text; KeyLabel = key; Instruction = text; CuePending = true; clock.SetSlow(slow); }
            if (accepted && CuePending) { CuePending = false; clock.SetSlow(false); }
        }
        /// <summary>Mission 2: a loud footstep in the enemy zone sends the quiet stretch back to its start.</summary>
        private void OnNoise(Vector3 position, float radius, ShadowVale.AI.Perception.NoiseKind kind)
        {
            // Steps before his first crouch here are the walk in: the lesson has not asked for quiet yet.
            if (Step != TutorialStep.EnemyZone || AwaitingArrival || Failed || advanceAt >= 0 || !sneakSeen) return;
            if (kind != ShadowVale.AI.Perception.NoiseKind.Footstep && kind != ShadowVale.AI.Perception.NoiseKind.Landing) return;
            if (radius <= QuietRadius) return;
            LoudSteps++; LastLoudRadius = radius; distance = 0;
        }
        private void OnItemUsed(string id) { if (Step == TutorialStep.Heal && id == "medkit_small") healed = true; }
        private void OnAttack(WeaponKind kind, Vector3 point)
        {
            if (Step == TutorialStep.Shoot && kind == WeaponKind.Rifle && mission.ModernCombat.IsAiming)
                aimed = shot = true; // Aim and fire can arrive in the same frame, before this component's Update.
        }
        private void OnShootingGuardDied() { if (Step == TutorialStep.Shoot) killedWithRifle = mission.ModernCombat.EquippedKind == WeaponKind.Rifle && !shootingGuard.TakenDownSilently; }
        private bool TryKnife() => Step == TutorialStep.StoneKnife && knifeGuard != null && knifeGuard.TrySilentTakedown();
        private void Update()
        {
            if (mission == null || !mission.IsInitialized || Transitioning) return;
            TickBriefing();
            if (Failed) { if (!ForestMenu.Visible && Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) RetryStep(); return; }
            if (mission.ModernHealth.IsDead) { Fail("Hùng đã gục. Thử lại hướng dẫn hiện tại."); return; }
            if (ForestMenu.Visible || mission.Paused || mission.Cinematic || mission.InventoryOpen || mission.MapOpen) return;
            if (advanceAt >= 0) { if (Time.unscaledTime >= advanceAt && !(Map01NamActions.For(mission)?.Busy ?? false)) BeginStep((TutorialStep)((int)Step + 1)); return; }
            if (AwaitingArrival) {
                CuePending = false; clock.SetSlow(false);
                // The knife guard hears a walking step from 9 m: tell the player to sneak before he is in earshot.
                if (Step == TutorialStep.StoneKnife) { KeyLabel = "CTRL"; Instruction = "Khom người rồi đi lén tới — lính nghe được tiếng chân"; }
                else { KeyLabel = "W A S D"; Instruction = "Đi tới dấu chỉ dẫn để học thao tác tiếp theo"; }
                if (Vector3.Distance(mission.player.position, LessonStart(Step)) <= ArrivalRadius(Step)) PrepareLesson();
                return;
            }
            float travel = Vector3.ProjectOnPlane(mission.player.position - lastPosition, Vector3.up).magnitude;
            lastPosition = mission.player.position;
            if (travel > 2f) travel = 0; // Teleports never count as movement practice.
            var combat = mission.ModernCombat; var player = mission.ModernPlayer;
            bool done = false; var mouse = Mouse.current;
            switch (Step) {
                case TutorialStep.Briefing:
                    done = BriefingUpdate(); break;
                case TutorialStep.LeaveBase:
                    // Look round once outside, then sprint up the trail.
                    looked |= mouse != null && mouse.delta.ReadValue().sqrMagnitude > .1f && Quaternion.Angle(cameraStart, mission.gameCamera.transform.rotation) > 12;
                    if (!looked) Cue("CHUỘT", "Di chuột để nhìn quanh trước khi rời căn cứ", false);
                    else Cue("SHIFT", "Nhấn Shift để bật chạy nhanh, chạy theo đường mòn", player.IsSprinting);
                    if (looked && player.IsSprinting) distance += travel;
                    Progress = (looked ? .3f : 0) + .7f * Mathf.Clamp01(distance / mission.Settings.tutorialSprintDistance);
                    done = looked && distance >= mission.Settings.tutorialSprintDistance; break;
                case TutorialStep.EnemyZone:
                    // Cross the tidal flat sneaking: only quiet steps count, a loud one (OnNoise) starts the stretch over.
                    Cue("CTRL", player.IsSneaking ? "Giữ tư thế khom, đi tiếp qua bãi ngập" : "Nhấn Ctrl để đi khom qua bãi ngập — gần vùng địch",
                        player.IsSneaking, slow: false);
                    sneakSeen |= player.IsSneaking;
                    if (player.IsSneaking) distance += travel;
                    Tip = LoudSteps > 0 ? $"Tiếng chân vừa vang xa {LastLoudRadius:0} m — lính sẽ nghe thấy. Khom lại, đi lại đoạn này." : null;
                    Progress = Mathf.Clamp01(distance / mission.Settings.tutorialQuietDistance); done = Progress >= 1; break;
                case TutorialStep.Weapons:
                    // Map 1's slots: 1 long gun (the AK), 2 pistol (Hùng has none), 3 knife. Knife, then back to the AK:
                    // the switch counts only after the knife, so starting with the AK in hand still teaches key 1.
                    knife |= combat.EquippedKind == WeaponKind.Knife; rifle |= knife && combat.EquippedKind == WeaponKind.Rifle;
                    Cue(knife ? "1" : "3", knife ? "Nhấn 1 để chuyển lại súng AK" : "Nhấn 3 để cầm dao", rifle && knife);
                    Progress = (rifle ? .5f : 0) + (knife ? .5f : 0); done = rifle && knife; break;
                case TutorialStep.StoneKnife:
                    // Hide in the bush first, then out behind the guard. The stone is optional; no slow motion here.
                    stoneHeard |= knifeGuard.LastStoneHeardAt >= beganAt;
                    // Only the bush behind the guard counts: the way in passes other bushes.
                    hid |= mission.Hidden && (knifeBush == null
                        || Vector3.ProjectOnPlane(mission.player.position - knifeBush.position, Vector3.up).magnitude < 2.5f);
                    Tip = "Tuỳ chọn: nhấn 4 chọn/đổi đồ ném, giữ chuột trái ngắm rồi thả để ném — lính sẽ quay đi xem";
                    if (!player.IsSneaking) Cue("CTRL", "Nhấn Ctrl để khom — đi thẳng người sẽ gây tiếng động", false, slow: false);
                    else if (!hid) Cue("BỤI CÂY", "Khom người đi vào bụi cây phía trước để ẩn nấp", false, slow: false);
                    else if (combat.EquippedKind != WeaponKind.Knife) Cue("3", "Nhấn 3 để cầm dao", false, slow: false);
                    else if (knifeGuard.CanSilentTakedown()) Cue("CHUỘT TRÁI", "Nhấn chuột trái để ám sát", false, slow: false);
                    else Cue("SAU LƯNG", "Lẻn ra sau lưng lính, tới thật gần để ám sát", false, slow: false);
                    if (!knifeGuard.Alive && !knifeGuard.TakenDownSilently) Fail("Phải ám sát bằng dao từ sau lưng. Thử lại bước này.");
                    if (knifeGuard.Engaged && knifeGuard.Alive) Fail("Lính đã phát hiện Hùng. Đi khom (Ctrl) để không gây tiếng động, núp trong bụi chờ lính quay đi rồi lẻn ra sau lưng.");
                    done = knifeGuard.TakenDownSilently; Progress = done ? 1 : hid ? .5f : 0; break;
                case TutorialStep.Shoot:
                    aimed |= combat.IsAiming;
                    if (combat.IsReloading && !reloading) { reloadReserveBefore = inventory.Count("ammo_rifle"); reloading = true; }
                    if (reloading && !combat.IsReloading) { reloaded |= inventory.Count("ammo_rifle") < reloadReserveBefore; reloading = false; }
                    if (combat.EquippedKind != WeaponKind.Rifle) Cue("1", "Nhấn 1 để cầm súng AK", false);
                    else if (!aimed) Cue("CHUỘT PHẢI", "Giữ chuột phải để ngắm vào lính", combat.IsAiming);
                    else if (shootingGuard.Alive) Cue("CHUỘT TRÁI", "Nhấn chuột trái để bắn hạ lính", mouse != null && mouse.leftButton.isPressed);
                    else Cue("R", "Nhấn R để nạp đạn", reloading);
                    if (!shootingGuard.Alive && (!shot || !killedWithRifle)) Fail("Hạ mục tiêu bằng súng sau khi ngắm. Thử lại bước này.");
                    if (inventory.Count("ammo_rifle") == 0 && combat.RoundsInMagazine == 0) Fail("Hết đạn. Thử lại bước này để được tiếp tế.");
                    done = shot && killedWithRifle && !shootingGuard.Alive && reloaded; Progress = (shot ? .3f : 0) + (killedWithRifle ? .4f : 0) + (reloaded ? .3f : 0); break;
                case TutorialStep.Heal:
                    Cue("H", "Nhấn H để dùng băng hồi máu", healed); done = healed; Progress = healed ? 1 : 0; break;
                case TutorialStep.Squad:
                    KeyLabel = "THỰC HÀNH"; Instruction = "Dùng chỗ nấp, súng hoặc dao để hạ tổ 3 lính"; CuePending = false; clock.SetSlow(false);
                    int alive = squad.Count(e => e.Alive); Progress = 1f - alive / (float)Mathf.Max(1, squad.Length); done = alive == 0;
                    if (inventory.Count("ammo_rifle") == 0 && combat.RoundsInMagazine == 0) Instruction = "Hết đạn: dùng dao hoặc Thử lại bước này để được tiếp tế"; break;
                case TutorialStep.Scout:
                    Cue("F", "Giữ F để quét kiện hàng đặt ngay trên cầu gỗ", scouting.Binoculars);
                    Progress = scouting.Progress; done = Progress >= 1; break;
                case TutorialStep.Return:
                    KeyLabel = "QUAY VỀ"; Instruction = "Đã ghi nhận hàng tiếp tế. Rời bến theo cầu gỗ để quay về báo cáo."; clock.SetSlow(false); break;
            }
            if (done && !Failed) { Progress = 1; CuePending = false; clock.SetSlow(false); Instruction = "Đã hoàn thành"; advanceAt = Time.unscaledTime + .7f; }
        }
        public void BeginCapture()
        {
            if (Step != TutorialStep.Return || Transitioning || Failed) return;
            foreach (var enemy in patrol) { enemy.gameObject.SetActive(true); mission.RegisterEnemy(enemy); enemy.ReturnToPost(); }
            mission.EmitNoise(mission.player.position, mission.Settings.tutorialCaptureNoise, ShadowVale.AI.Perception.NoiseKind.Other);
            Step = TutorialStep.Capture; clock.SetSlow(false); scouting.ResetScan();
            GetComponent<TutorialCaptureCutscene>().Begin();
        }
        public void SkipAll()
        {
            if (Transitioning) return;
            CancelTargetReveal();
            Transitioning = true; clock.SetSlow(false); StopAllCoroutines(); scouting.ResetScan();
            GetComponent<TutorialCaptureCutscene>()?.Cancel();
            Map01NamActions.For(mission)?.CancelAction(); GetComponent<Map01StoneThrow>()?.Cancel();
            checkpoint = null; mission.SetPaused(false); mission.Cinematic = false;
            Map01OpeningCutscene.RequestNewGame(); Map01SaveSystem.BeginGame();
        }
        private void OnDestroy()
        {
            CancelTargetReveal();
            if (inventory != null) inventory.ItemUsed -= OnItemUsed;
            if (shootingGuard != null) shootingGuard.GetComponent<Health>().onDied.RemoveListener(OnShootingGuardDied);
            DisposeBriefing();
            if (mission != null) mission.NoiseEmitted -= OnNoise;
            if (mission != null) { mission.RetryRequested = null; mission.StopRequested = null; if (mission.ModernCombat != null) { mission.ModernCombat.Attacked -= OnAttack; mission.ModernCombat.TrySpecialMelee = null; } }
        }
    }
}
