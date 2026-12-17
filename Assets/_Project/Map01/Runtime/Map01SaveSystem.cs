using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace ShadowVale.Map01
{
    /// <summary>Save/load for Map 1 — checkpoint format v7, the first on the detailed layout (base
    /// in the underground shelter, jetty B, camps C1–C3). Older saves hold positions on the old
    /// Map 1's terrain, which no longer exists, so they are refused rather than loaded.</summary>
    [DefaultExecutionOrder(100)]
    public sealed partial class Map01SaveSystem : MonoBehaviour
    {
        /// <summary>The first checkpoint version on the current map layout.</summary>
        public const int LayoutVersion = 7;
        public const string OldLayoutMessage = "Bản lưu thuộc Map 1 cũ (bản đồ trước khi làm lại) — hãy chọn Chơi mới.";

        [Serializable]
        private sealed class CheckpointData
        {
            public int version = LayoutVersion, stage, stones;
            public ShadowVale.Gameplay.Skills.SkillProgress skills;
            public ShadowVale.Gameplay.Skills.SkillMissionProgress skillMission;
            public string skillRunId, missionStart;
            public MapExplorationState exploration;
            public float hp, stamina;
            /// <summary>Breath, hunger and thirst; an older save has none (VitalsState.Upgrade fills it from stamina).</summary>
            public VitalsState vitals;
            public Vector3 player, hung;
            public bool alarmed, crouched, tidalTerrain;
            public string[] used;
            public Pickup[] pickups;
            public ForestIngredient[] items;
            public string crafting;
            public float craftRemaining, playerYaw, hungYaw;
            public int equippedWeapon; // Older saves also carry quickSlots; the shortcut bar is gone and JsonUtility skips it.
            public int scoutedCamps; // Bitmask of camps logged during the scouting order; 0 in older saves.
            public float attackRemaining;
            public int roundsInMagazine = -1;
            public int pistolRoundsInMagazine; // Optional addition to v7: older saves have an empty K54 and keep their reserve.
            public int mosinRoundsInMagazine;
            public float hungHealth = -1; // -1 in older saves: unhurt.
            public string scoutStart; // The checkpoint at Hùng's scouting order, in saves made while scouting.
            public Map01EnemyController.Snapshot[] enemies;
            public Map01Rescue.Snapshot rescue;
            public Map01Story.Snapshot story;
            public string rescueStart, escortStart, operationStart;
            public Map01Inventory.Layout bag;      // Where each stack sits, the slots and the throwable picked; null in older saves.
            public Map01StorageChest.SavedStack[] storage;
            public Map01Drops.Pile[] dropped;     // What Nam put on the ground and has not picked up again.
            public Map01Logistics.State logistics; // The run's loot seed, rolled guard packs, the base store's points; seed 0 in older saves.
            public Map01C3Mission.State c3;        // The C3 command post: kẻng, telephone line, check-ins, who has been called; null in older saves.
        }

        /// <summary>True while a checkpoint load is pending/applying — blocks manual saves and
        /// counts as "Stopped" so nothing runs a frame on half-restored state.</summary>
        public static bool IsRestoring => pendingCheckpoint != null;
        private static string pendingCheckpoint;
        private static float pendingSeconds;
        /// <summary>Shown instead of the usual "restored" line once the pending checkpoint is applied.</summary>
        private static string pendingMessage;
        /// <summary>The checkpoint taken when Hùng gave the scouting order (MarkScoutingStart).</summary>
        private static string scoutStart;

        private Map01Mission mission;
        private Map01Quest quest;
        private Map01Inventory inventory;
        private string rescueStart, escortStart;
        private string missionStart;
        private SkillCampaignPersistence skillCampaign;
        private bool syncingSkills;
        private string operationStart;
        public bool HasOperationCheckpoint=>!string.IsNullOrEmpty(operationStart);
        private string SavePath => Path.Combine(Path.GetDirectoryName(ForestSaveSlots.PathFor(0)), "shadowvale-map01-checkpoint.json");

        /// <summary>The real map. Any other scene running this mission (the "Test Map 1 AI" copy) is a
        /// sandbox: it saves to files of its own and never touches the game's slots or checkpoint.</summary>
        public const string MainScene = "Map 1";
        private string SceneName => gameObject.scene.name;
        public bool IsSandbox => SceneName != MainScene;
        private string SandboxPath(int slot) => Path.Combine(Path.GetDirectoryName(ForestSaveSlots.PathFor(0)), "sandbox",
            string.Concat(SceneName.Select(c => char.IsLetterOrDigit(c) ? c : '_')) + "-slot-" + slot + ".json");

        private void Awake()
        {
            mission = GetComponent<Map01Mission>();
            quest = GetComponent<Map01Quest>();
            inventory = GetComponent<Map01Inventory>();
        }
        private void Start()
        {
            if (!mission.IsInitialized) return;
            try { EnsureSkillCampaign(); }
            catch (Exception e) { mission.Say("Không thể đọc tiến trình kỹ năng: " + e.Message, 12); enabled = false; return; }
            if (pendingCheckpoint != null) Invoke(nameof(Restore), .1f);
            else SyncSkillMission();
        }
        private void LateUpdate() { if (mission.IsInitialized && skillCampaign != null) SyncSkillMission(); }

        private CheckpointData PrepareRetry(CheckpointData data)
        {
            SyncSkillMission();
            var baseline = mission.Skills.CaptureMission();
            if (baseline != null)
            {
                baseline.failed = false; baseline.attemptId = Guid.NewGuid().ToString("N");
                data.skillMission = baseline;
                data.skills = new ShadowVale.Gameplay.Skills.SkillProgress
                { shooting = baseline.shooting, stealth = baseline.stealth, engineering = mission.Skills.Xp(ShadowVale.Gameplay.Skills.SkillKind.Engineering) };
            }
            else { data.skills = mission.Skills.Capture(); data.skillMission = null; }
            data.skillRunId = skillCampaign.RunId; data.missionStart = missionStart;
            // Keep the retry anchors, never overlay the failed attempt's inventory or world.
            if (data.stage == Map01Quest.RescueStage || data.stage == Map01Quest.EscortStage)
            {
                data.rescueStart = rescueStart;
                data.escortStart = escortStart;
                if (data.stage == Map01Quest.RescueStage && GetComponent<Map01Rescue>().IntroSeen && data.rescue != null)
                {
                    data.rescue.introSeen = true;
                    data.rescue.revision = Map01Rescue.SnapshotRevision;
                }
            }
            if (data.stage >= Map01Quest.ScoutStage && data.stage <= Map01Quest.ReportBossStage)
                data.operationStart = operationStart;
            if (data.stage == Map01Quest.ScoutStage) data.scoutStart = scoutStart;
            if (!skillCampaign.TryFlush(out var error)) throw new IOException(error);
            return data;
        }
        public bool RestartCurrentMission()
        {
            if(quest.Stage>=Map01Quest.ScoutStage&&quest.Stage<=Map01Quest.ReportBossStage&&HasOperationCheckpoint)return RestartOperation();
            SyncSkillMission();
            if (string.IsNullOrEmpty(missionStart)) return false;
            var data = PrepareRetry(JsonUtility.FromJson<CheckpointData>(missionStart));
            pendingCheckpoint = JsonUtility.ToJson(data); pendingSeconds = mission.PlaySeconds;
            pendingMessage = "Thử lại nhiệm vụ. Shooting và Stealth đã trở về mốc đầu nhiệm vụ.";
            Time.timeScale = 1; SceneManager.LoadScene("Map 1"); return true;
        }

        private static CheckpointData NormalizeFailedAttempt(CheckpointData data, string json)
        {
            string runId = RunId(data, json);
            var record = SkillCampaignPersistence.Read(runId);
            data.skillRunId = runId;
            var state = data.skillMission;
            if (state == null || string.IsNullOrEmpty(state.id) || !record.failedAttempts.Contains(state.attemptId)) return data;
            var start = string.IsNullOrEmpty(data.missionStart) ? data : JsonUtility.FromJson<CheckpointData>(data.missionStart);
            start.skills = new ShadowVale.Gameplay.Skills.SkillProgress { shooting = state.shooting, stealth = state.stealth, engineering = record.career.engineering };
            start.skillRunId = runId;
            start.skillMission = new ShadowVale.Gameplay.Skills.SkillMissionProgress
            { id = state.id, attemptId = Guid.NewGuid().ToString("N"), shooting = state.shooting, stealth = state.stealth };
            start.operationStart = data.operationStart; start.missionStart = data.missionStart; start.rescueStart = data.rescueStart; start.escortStart = data.escortStart; start.scoutStart = data.scoutStart;
            return start;
        }

        // Alarmed also records earlier discoveries. Use live threats for the save decision.
        private bool UnderAttack => mission.Enemies.Any(g => g.Alive && (g.Engaged || g.Alerted));
        private bool NearbyThreat => mission.Enemies.Any(g => g.Alive && Vector3.Distance(g.transform.position, mission.player.position) <= 18f);
        private bool OnAssignment => quest.Stage switch
        {
            Map01Quest.RescueStage => quest.RescueOrderAccepted,
            Map01Quest.BriefingStage or Map01Quest.CompleteStage => false,
            _ => true
        };

        private static bool UnsafeStart(CheckpointData d)
        {
            if (d == null || d.hp <= 0 || d.items == null || d.used == null || d.version < LayoutVersion) return true;
            if (d.enemies != null && d.enemies.Any(e => e != null && e.hp > 0 && (e.engagedRemaining > 0 || e.alertRemaining > 0))) return true;
            var story = d.story;
            if (story == null) return false;
            return d.stage switch
            {
                Map01Quest.ScoutStage => story.keyCollected || story.doorUnlocked || story.chestUnlocked || story.supplies,
                Map01Quest.CampsStage => story.radioDisabled || story.powerDisabled || story.radioResponseCalled,
                Map01Quest.BossStage => story.commanderAreaReached || story.commanderConfirmed || story.commanderKilled,
                Map01Quest.ReportScoutStage or Map01Quest.ReportCampsStage or Map01Quest.ReportBossStage => true,
                _ => false
            };
        }

        // Old autosaves may contain a later operation checkpoint made while the guards were engaged.
        private static CheckpointData SafeResume(CheckpointData data, bool automatic)
        {
            string Valid(string json)
            {
                if (string.IsNullOrEmpty(json)) return null;
                try { return UnsafeStart(JsonUtility.FromJson<CheckpointData>(json)) ? null : json; }
                catch (ArgumentException) { return null; }
            }
            data.missionStart = Valid(data.missionStart);
            data.rescueStart = Valid(data.rescueStart);
            data.escortStart = Valid(data.escortStart);
            data.scoutStart = Valid(data.scoutStart);
            data.operationStart = Valid(data.operationStart);
            bool operation = data.stage >= Map01Quest.ScoutStage && data.stage <= Map01Quest.ReportBossStage;
            if (operation && data.missionStart != null)
            {
                // Prefer the start of the assignment over an intermediate objective from a legacy save.
                var start = JsonUtility.FromJson<CheckpointData>(data.missionStart);
                if (start.stage == data.stage) data.operationStart = data.missionStart;
            }
            if (!automatic) return data;
            string safe = data.stage switch
            {
                Map01Quest.RescueStage when data.story?.rescueAccepted == true => data.rescueStart,
                Map01Quest.EscortStage => data.escortStart,
                _ when operation => data.operationStart,
                _ => null
            };
            if (safe == null && !UnsafeStart(data)) return data;
            safe ??= data.missionStart ?? data.escortStart ?? data.rescueStart;
            if (safe == null) throw new IOException("Ô lưu cũ không có mốc an toàn. Hãy chọn một ô lưu khác.");
            var retry = JsonUtility.FromJson<CheckpointData>(safe);
            retry.missionStart = data.missionStart ?? safe;
            retry.operationStart = data.operationStart;
            retry.rescueStart = data.rescueStart;
            retry.escortStart = data.escortStart;
            retry.scoutStart = data.scoutStart;
            if (retry.rescue != null && data.rescue?.introSeen == true) retry.rescue.introSeen = true;
            return retry;
        }

        public string ManualSaveBlockReason()
        {
            if (mission.Cinematic || GetComponent<Map01Rescue>().NonSaveable || GetComponent<Map01Story>().Operating || Map01NamActions.For(mission).Busy) return "Đang thao tác hoặc phát cảnh. Vui lòng đợi cảnh kết thúc.";
            if (pendingCheckpoint != null) return "Đang tải bản lưu. Vui lòng đợi giây lát.";
            if (PlayerDown) return "Không thể lưu khi nhân vật đã gục ngã.";
            if (GetComponent<Map01Rescue>().HungDown) return "Hùng đã hy sinh. Làm lại đoạn giải cứu trước khi lưu.";
            if (GetComponent<Map01Scouting>().FailedRun) return "Trinh sát thất bại. Làm lại nhiệm vụ trước khi lưu.";
            if (quest.Stage == Map01Quest.CompleteStage) return "Màn chơi đã kết thúc. Về menu để tự lưu kết quả.";
            if (OnAssignment) return "Đang làm nhiệm vụ. Hãy hoàn thành nhiệm vụ trước khi lưu.";
            if (inventory.IsCrafting) return "Hãy hoàn thành chế tạo trước khi lưu thủ công.";
            if (UnderAttack || NearbyThreat)
                return "Lính đang ở gần hoặc đang cảnh giác. Hãy thoát nguy hiểm trước khi lưu thủ công.";
            return null;
        }
        public bool CanSave() => ManualSaveBlockReason() == null;

        private bool PlayerDown => mission.PlayerHealth <= 0 || (mission.ModernHealth != null && mission.ModernHealth.IsDead);

        // Match the Enter key's choice of retry point when quitting from the failure screen.
        private string FailureCheckpoint()
        {
            if (quest.Stage == Map01Quest.RescueStage && !string.IsNullOrEmpty(rescueStart)) return rescueStart;
            if (quest.Stage == Map01Quest.EscortStage) return !string.IsNullOrEmpty(escortStart) ? escortStart :
                !string.IsNullOrEmpty(rescueStart) ? rescueStart : missionStart;
            if (!PlayerDown && GetComponent<Map01Scouting>().FailedRun && HasScoutStart) return scoutStart;
            if (quest.Stage >= Map01Quest.ScoutStage && quest.Stage <= Map01Quest.ReportBossStage && HasOperationCheckpoint)
                return operationStart;
            return missionStart;
        }

        public bool AutoSaveOnExit(out string error)
        {
            error = null;
            if (!mission.IsInitialized) return true;
            try { SyncSkillMission(); if (!skillCampaign.TryFlush(out error)) return false; }
            catch (Exception e) { error = "Không thể lưu tiến trình kỹ năng: " + e.Message; return false; }
            if (pendingCheckpoint != null) { error = "Đang khôi phục bản lưu. Vui lòng thử lại sau giây lát."; return false; }
            // During a task or a fight, persist only the preceding safe boundary.
            if (quest.Stage != Map01Quest.CompleteStage && (ManualSaveBlockReason() != null || mission.Skills.MissionFailed))
            {
                try
                {
                    string retry = FailureCheckpoint();
                    if (string.IsNullOrEmpty(retry)) return true; // Keep the last disk slot intact and still allow exit.
                    var data = PrepareRetry(JsonUtility.FromJson<CheckpointData>(retry));
                    ForestSaveSlots.Write(ForestSaveSlots.AutoSlot, new ForestSaveSlots.Entry
                    {
                        sceneName = "Map 1", savedAt = DateTime.UtcNow.ToString("o"), playSeconds = mission.PlaySeconds,
                        location = Map01Quest.SaveLocations[Mathf.Clamp(data.stage, 0, Map01Quest.LastStage)], checkpoint = JsonUtility.ToJson(data)
                    });
                    return true;
                }
                catch (Exception e) { error = "Không thể lưu mốc đầu nhiệm vụ: " + e.Message; return false; }
            }
            if (mission.Cinematic || GetComponent<Map01Rescue>().NonSaveable || GetComponent<Map01Story>().Operating || Map01NamActions.For(mission).Busy) return true;
            return WriteSlot(ForestSaveSlots.AutoSlot, out error, true);
        }

        public bool SaveSlot(int slot, out string error, bool automatic = false)
        {
            if (!mission.IsInitialized) { error = "Màn chơi chưa sẵn sàng để lưu."; return false; }
            if (automatic && slot == ForestSaveSlots.AutoSlot) return AutoSaveOnExit(out error);
            // The editor also exports replay snapshots into its isolated test storage.
#if UNITY_EDITOR
            if (automatic && (IsSandbox || !string.IsNullOrEmpty(UnityEditor.SessionState.GetString(ForestSaveSlots.EditorTestRootKey, ""))))
                return WriteSlot(slot, out error, true);
#endif
            error = ManualSaveBlockReason();
            if (error != null) { mission.Say(error); return false; }
            return WriteSlot(slot, out error, false);
        }

        private bool WriteSlot(int slot, out string error, bool automatic)
        {
            error = null;
            inventory.CancelFieldCraft(false);
            try { SyncSkillMission(); if (!skillCampaign.TryFlush(out error)) return false; }
            catch (Exception e) { error = "Không thể lưu tiến trình kỹ năng: " + e.Message; return false; }
            if (mission.Cinematic || GetComponent<Map01Story>().Operating || Map01NamActions.For(mission).Busy || GetComponent<Map01Rescue>().NonSaveable || GetComponent<Map01Rescue>().Failed
                || GetComponent<Map01Scouting>().FailedRun || mission.Skills.MissionFailed || mission.PlayerHealth<=0) { error = "Cannot save during a cinematic or failed mission."; return false; }
            var data = Capture();
            if (IsSandbox)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(SandboxPath(slot)));
                    File.WriteAllText(SandboxPath(slot), JsonUtility.ToJson(data));
                    if (!automatic) mission.Say($"Đã lưu ({SceneName} — riêng, không đụng tới bản lưu của Map 1).");
                    return true;
                }
                catch (Exception e) { error = "Không thể lưu: " + e.Message; mission.Say(error); return false; }
            }
            try
            {
                string thumbnail = null;
                try { thumbnail = CaptureThumbnail(); } catch (Exception) { /* A missing preview must not prevent saving progress on exit. */ }
                ForestSaveSlots.Write(slot, new ForestSaveSlots.Entry
                {
                    sceneName = SceneManager.GetActiveScene().name,
                    savedAt = DateTime.UtcNow.ToString("o"), playSeconds = mission.PlaySeconds,
                    location = Map01Quest.SaveLocations[Mathf.Clamp(quest.Stage, 0, Map01Quest.LastStage)],
                    checkpoint = JsonUtility.ToJson(data), thumbnail = thumbnail
                });
                mission.Say("Đã lưu tiến trình."); return true;
            }
            catch (Exception e) { error = "Không thể lưu: " + e.Message; mission.Say(error); return false; }
        }

        private void CapturePossessions(CheckpointData data)
        {
            data.items = inventory.CaptureItems();
            data.bag = inventory.CaptureLayout();
            data.stones = inventory.Stones;
            data.crafting = inventory.CraftingId;
            data.craftRemaining = inventory.CraftRemaining;
            data.used = mission.Points.Where(p => p != null && p.used).Select(p => p.id).ToArray();
            data.pickups = CapturePickups();
            data.storage = mission.StorageChest?.Capture();
            data.dropped = Map01Drops.For(mission).Capture();
            data.logistics = Map01Logistics.For(mission).Capture();
            var combat = mission.ModernCombat;
            data.equippedWeapon = combat != null ? (int)combat.EquippedKind : 0;
            data.roundsInMagazine = combat != null ? combat.MagazineRounds(ShadowVale.Gameplay.Combat.WeaponKind.Rifle) : -1;
            data.pistolRoundsInMagazine = combat != null ? combat.MagazineRounds(ShadowVale.Gameplay.Combat.WeaponKind.Pistol) : 0;
            data.mosinRoundsInMagazine = combat != null ? combat.MagazineRounds(ShadowVale.Gameplay.Combat.WeaponKind.Sniper) : 0;
        }

        private CheckpointData Capture(bool includeRetry = true)
        {
            SyncSkillMission();
            var data = new CheckpointData
            {
                story = GetComponent<Map01Story>()?.Capture(),
                tidalTerrain = tidalElevationOffsets != null,
                stage = quest.Stage, hp = mission.PlayerHealth, stamina = mission.Stamina, vitals = mission.Vitals?.Model.Capture(),
                player = mission.player.position, hung = mission.hung.position, alarmed = mission.Alarmed,
                c3 = GetComponent<Map01C3Mission>()?.Capture(),
                skills = mission.Skills.Capture(),
                exploration = GetComponent<Map01Minimap>()?.CaptureExploration(),
                skillMission = mission.Skills.CaptureMission(), skillRunId = skillCampaign.RunId,
                missionStart = includeRetry ? missionStart : null,
                playerYaw = mission.player.eulerAngles.y, hungYaw = mission.hung.eulerAngles.y,
                crouched = mission.Crouched,
                attackRemaining = mission.ModernCombat != null ? mission.ModernCombat.AttackCooldownRemaining : 0,
                hungHealth = GetComponent<Map01Rescue>().HungHealth,
                rescue = GetComponent<Map01Rescue>().Capture(),
                rescueStart = includeRetry ? rescueStart : null, escortStart = includeRetry ? escortStart : null,
                operationStart=includeRetry?operationStart:null,
                enemies = mission.Enemies.Select(e => e.Capture()).ToArray(),
                scoutedCamps = GetComponent<Map01Scouting>().FoundMask,
                // A save made mid-scouting carries the moment the order was given, so a failed
                // run after loading it still starts over from there.
                scoutStart = quest.Stage == Map01Quest.ScoutStage ? scoutStart : null
            };
            CapturePossessions(data);
            return data;
        }

        private string CaptureThumbnail()
        {
            var rt = RenderTexture.GetTemporary(320, 180, 24);
            var previous = mission.gameCamera.targetTexture; var active = RenderTexture.active;
            var texture = new Texture2D(320, 180, TextureFormat.RGB24, false);
            try
            {
                mission.gameCamera.targetTexture = rt; mission.gameCamera.Render(); RenderTexture.active = rt;
                texture.ReadPixels(new Rect(0, 0, 320, 180), 0, 0); texture.Apply();
                return Convert.ToBase64String(texture.EncodeToJPG(70));
            }
            finally { mission.gameCamera.targetTexture = previous; RenderTexture.active = active; RenderTexture.ReleaseTemporary(rt); Destroy(texture); }
        }

        public static void BeginGame(int slot = -1)
        {
            FlushCurrentSkillRun();
            pendingCheckpoint = null; pendingSeconds = 0; pendingMessage = null;
            if (slot < 0) scoutStart = null;
            string sceneName = "Map 1";
            if (slot >= 0)
            {
                Map01OpeningCutscene.CancelPending();
                var entry = ForestSaveSlots.Read(slot);
                if (entry == null) throw new IOException("Ô lưu trống.");
                sceneName = string.IsNullOrEmpty(entry.sceneName) ? "Map 1" : entry.sceneName;
                if (sceneName != "Map 1") throw new IOException("Bản lưu thuộc màn chơi chưa được hỗ trợ.");
                var data = JsonUtility.FromJson<CheckpointData>(entry.checkpoint);
                if (data == null || data.version < 4 || data.items == null || data.used == null)
                    throw new IOException("Dữ liệu checkpoint bị hỏng.");
                if (data.version < LayoutVersion) throw new IOException(OldLayoutMessage);
                data = SafeResume(data, slot == ForestSaveSlots.AutoSlot);
                pendingCheckpoint = JsonUtility.ToJson(NormalizeFailedAttempt(data, entry.checkpoint)); pendingSeconds = entry.playSeconds;
            }
            Time.timeScale = 1;
            SceneManager.LoadScene(sceneName);
        }

        private void OnDisable() { Time.timeScale = 1; }
    }
}
