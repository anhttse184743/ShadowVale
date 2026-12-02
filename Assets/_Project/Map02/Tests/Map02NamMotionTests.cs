using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using ShadowVale.Gameplay.Combat;
using ShadowVale.Gameplay.Player;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ShadowVale.Map01.Tests
{
    /// <summary>Map 2's Nam plays Map 1's approved takes (NamMotionRefresh), and hands himself to the chapter's own poses.</summary>
    public sealed class Map02NamMotionTests : ForestSceneTestBase
    {
        static Map02Mission m;
        static NamMotionRefresh Motion => m.Player.GetComponent<NamMotionRefresh>();
        static IEnumerator Open(int phase)
        {
            float deadline = Time.realtimeSinceStartup + 120;
            while (Time.realtimeSinceStartup < deadline) { m = Object.FindFirstObjectByType<Map02Mission>(); if (m?.Ready == true && m.Bag != null && m.Chapter != null) break; Object.FindFirstObjectByType<Map02Arrival>()?.Skip(); yield return null; }
            Assert.NotNull(m?.Bag); if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>(); if (Mouse.current == null) InputSystem.AddDevice<Mouse>();
            m.Player.GetComponent<Health>().CinematicInvulnerable = true;
            Type.GetType("ShadowVale.Map01.Editor.Map02RoutePreview, ShadowVale.Map01.Editor", true).GetMethod("ApplyToMission").Invoke(null, new object[] { m, phase });
            yield return WaitGameSeconds(1); float until = Time.realtimeSinceStartup + 30; while (m.InputBlocked && Time.realtimeSinceStartup < until) yield return null;
            foreach (var e in m.Chapter.Enemies) if (e != null) e.enabled = false;
            Assert.IsFalse(m.InputBlocked); Assert.NotNull(Motion, "Map 2 installs the same motion as Map 1.");
        }
        static void Set(string carry)
        {
            var snap = m.Capture(); var s = new Map02ChapterState(); foreach (var t in Map02ChapterDefinition.Load().tasks) { if (t.id == "D3_01") break; s.Complete(t.id); }
            s.carry = carry; snap.chapter = s; m.Restore(snap); foreach (var e in m.Chapter.Enemies) if (e != null) e.enabled = false;
        }
        static void ArmPistol() { m.Bag.PrepareScoutPistol(); m.Bag.Draw(Map01Inventory.Slot.Primary); }

        [UnityTest, Timeout(300000)] public IEnumerator WeaponsThrowablesAndCrouchUseTheApprovedTakes()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 2.unity"); yield return new EnterPlayMode(); yield return Open(2);
            ArmPistol(); yield return WaitGameSeconds(1.2f); var motor = m.Player.GetComponent<PlayerController>(); var combat = m.Player.GetComponent<PlayerCombat>();
            Assert.IsNull(Motion.MotionId, "The long gun stays the Animator's.");
            Assert.IsTrue(m.Bag.Draw(Map01Inventory.Slot.Pistol)); yield return WaitGameSeconds(.2f); Assert.AreEqual("pistol_draw", Motion.MotionId); yield return WaitGameSeconds(1.2f); Assert.AreEqual("pistol_carry", Motion.MotionId);
            m.Bag.Add("ammo_pistol", 8); combat.RestoreMagazine(3); Assert.IsTrue(combat.TryReload()); yield return WaitGameSeconds(.5f); Assert.AreEqual("pistol_reload", Motion.MotionId); yield return WaitGameSeconds(2f); Assert.Greater(combat.RoundsInMagazine, 3);
            Assert.IsTrue(m.Bag.Draw(Map01Inventory.Slot.Knife)); yield return WaitGameSeconds(.3f); Assert.AreEqual("pistol_holster", Motion.MotionId); yield return WaitGameSeconds(2.2f); Assert.AreEqual("knife_idle", Motion.MotionId); Assert.AreEqual("Knife", Motion.ActiveProp);
            motor.RestoreMotion(true); yield return WaitGameSeconds(.5f); Assert.AreEqual("knife_crouch", Motion.MotionId); motor.RestoreMotion(false);
            m.Bag.Add("grenade_f1", 2); m.Bag.SelectThrowable("grenade_f1"); yield return WaitGameSeconds(.5f); Assert.AreEqual("f1_prepare", Motion.MotionId); Assert.AreEqual("F1", Motion.ActiveProp);
            int count = m.Bag.Count("grenade_f1"); Assert.IsTrue(m.GetComponent<Map01StoneThrow>().ThrowAt(m.Player.position + m.Player.forward * 9)); yield return WaitGameSeconds(.1f); Assert.AreEqual("f1_throw", Motion.MotionId); yield return WaitGameSeconds(1.2f); Assert.AreEqual(count - 1, m.Bag.Count("grenade_f1"));
            Assert.IsTrue(m.Bag.Draw(Map01Inventory.Slot.Primary)); yield return WaitGameSeconds(1.6f); Assert.IsNull(Motion.MotionId); Assert.IsNull(Motion.ActiveProp);
            // the kneeling repair and the glasses, as in Map 1
            var actions = m.Player.GetComponent<Map01NamActions>(); m.Chapter.HoldBinoculars(true); yield return WaitGameSeconds(.3f);
            var actor = m.Player.GetComponentsInChildren<Animator>().First(a => a.isHuman); int layer = actor.GetLayerIndex(Map01NamActions.UpperLayer); Assert.Greater(actor.GetLayerWeight(layer), .9f, "He raises the glasses."); Assert.AreEqual(Map01NamActions.Binoculars, actor.GetInteger("Action"));
            m.Chapter.HoldBinoculars(false); yield return WaitGameSeconds(.4f); Assert.Less(actor.GetLayerWeight(layer), .1f);
            m.Bag.Add("repair_kit", 1); var gun = Map01Inventory.Gun.InSlot(Map01Inventory.Slot.Primary); m.Bag.Wear(Map01Inventory.Slot.Primary, m.Bag.MaxCondition(m.Bag.IdOf(gun)) * .7f); Assert.IsTrue(m.Bag.FieldRepair(gun)); yield return WaitGameSeconds(.3f);
            Assert.IsTrue(actions.Busy, "He kneels over the gun."); actions.CancelAction(); yield return WaitGameSeconds(.3f); Assert.IsFalse(actions.Busy); Assert.IsTrue(motor.enabled && combat.enabled);
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(300000)] public IEnumerator ALoadTakesHimAndGivesHimBack()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Maps/Map 2.unity"); yield return new EnterPlayMode(); yield return Open(2); Set(null);
            ArmPistol(); yield return WaitGameSeconds(1.2f); Assert.IsTrue(m.Bag.Draw(Map01Inventory.Slot.Pistol)); yield return WaitGameSeconds(1.6f); Assert.AreEqual("pistol_carry", Motion.MotionId);
            Set("D3_01");
            yield return WaitGameSeconds(1.2f); Assert.IsTrue(m.Chapter.NamHandsTaken, "carrying"); Assert.IsNull(Motion.MotionId, "The load's pose is the chapter's."); Assert.AreEqual(0, Motion.AppliedWeight); Assert.IsFalse(Motion.ControlsPistol);
            Set(null);
            float until = Time.realtimeSinceStartup + 20; while ((m.Chapter.NamHandsTaken || m.InputBlocked) && Time.realtimeSinceStartup < until) yield return null; yield return WaitGameSeconds(.5f);
            if (m.Player.GetComponent<PlayerCombat>().EquippedKind != WeaponKind.Pistol) { Assert.IsTrue(m.Bag.Draw(Map01Inventory.Slot.Pistol)); yield return WaitGameSeconds(1.6f); }
            Assert.That(Motion.MotionId, Does.StartWith("pistol")); Assert.IsTrue(Motion.ControlsPistol);
            yield return new ExitPlayMode();
        }
    }
}
