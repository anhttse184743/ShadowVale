using System.Reflection;
using NUnit.Framework;
using ShadowVale.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace ShadowVale.Tests.EditMode.Gameplay
{
    public sealed class ThirdPersonCameraCollisionTests
    {
        private GameObject player, view, wall;
        private ThirdPersonCamera rig;
        private CursorLockMode previousLock;
        private bool previousVisibility;
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private void Set(string name, object value) => typeof(ThirdPersonCamera).GetField(name, Private).SetValue(rig, value);
        [SetUp] public void Setup()
        {
            previousLock = Cursor.lockState;
            previousVisibility = Cursor.visible;
            player = new GameObject("Camera test player"); player.transform.position = new Vector3(2000, 100, 2000);
            view = new GameObject("Camera test view"); var camera = view.AddComponent<Camera>();
            camera.nearClipPlane = .1f;
            rig = view.AddComponent<ThirdPersonCamera>(); rig.SetTarget(player.transform); rig.InputAllowed = () => false;
            // Edit Mode does not run MonoBehaviour.Awake automatically. Initialise the stance
            // pivot as a real camera does, so normal settling is not mistaken for a shake.
            typeof(ThirdPersonCamera).GetMethod("Awake", Private).Invoke(rig, null);
            Set("_pitch", 0f); Set("_currentDistance", 2f);
        }
        [TearDown] public void Cleanup()
        {
            Object.DestroyImmediate(wall); Object.DestroyImmediate(view); Object.DestroyImmediate(player);
            Cursor.lockState = previousLock;
            Cursor.visible = previousVisibility;
        }
        private void Tick()
        {
            Physics.SyncTransforms(); typeof(ThirdPersonCamera).GetMethod("LateUpdate", Private).Invoke(rig, null);
        }
        private void Wall(Vector3 offset, Vector3 scale)
        {
            wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = player.transform.position + offset; wall.transform.localScale = scale;
        }
        [Test] public void WithoutAShakeTheViewIsExactlyTheSame()
        {
            // Map 1 never shakes: the view must not move unless a scene asks.
            Tick(); var before = view.transform.position; Tick();
            Assert.AreEqual(0f, rig.ShakeAmplitude); Assert.AreEqual(before, view.transform.position);
            rig.Shake(0f, 1f); rig.Shake(.5f, 0f); Assert.AreEqual(0f, rig.ShakeAmplitude, "A zero shake is no shake.");
        }
        [Test] public void ShakeMovesTheViewWithinItsAmplitudeAndAWeakerOneCannotReplaceIt()
        {
            Tick(); var still = view.transform.position;
            rig.Shake(.5f, 10f); rig.Shake(.1f, 10f); Assert.AreEqual(.5f, rig.ShakeAmplitude, .01f);
            Tick(); float moved = Vector3.Distance(still, view.transform.position);
            Assert.Greater(moved, 0f); Assert.LessOrEqual(moved, .5f * 2f * Mathf.Sqrt(3f) * .5f + .001f);
        }
        [Test] public void NearbyWallRetractsBelowMinimumZoomDistance()
        {
            Wall(new Vector3(0, 1.6f, -.85f), new Vector3(6, 4, .1f)); Tick();
            Assert.Greater(view.transform.position.z - player.transform.position.z, -.55f);
        }
        [Test] public void ShoulderCannotStartOnOtherSideOfWall()
        {
            Wall(new Vector3(.32f, 1.6f, 0), new Vector3(.1f, 4, 6)); Set("_aimBlend", 1f);rig.SetAiming(true);Tick();
            Assert.Less(view.transform.position.x - player.transform.position.x, .27f);
        }
        [Test] public void PlayerCollidersAndTriggersDoNotBlockArm()
        {
            var body=player.AddComponent<CapsuleCollider>();body.center=Vector3.up;body.height=2;body.radius=.5f;
            Wall(new Vector3(0, 1.6f, -.85f), new Vector3(6, 4, .1f));wall.GetComponent<Collider>().isTrigger=true;Tick();
            Assert.AreEqual(-2f,view.transform.position.z-player.transform.position.z,.001f);
        }
        [Test] public void WallOnDifferentPhysicalLayerAlsoRetractsArm()
        {
            Wall(new Vector3(0,1.6f,-.85f),new Vector3(6,4,.1f));wall.layer=2;Tick();
            Assert.Greater(view.transform.position.z-player.transform.position.z,-.55f);
        }
        [Test] public void WideNearPlaneCannotCrossWallAtScreenEdge()
        {
            var camera=view.GetComponent<Camera>();camera.nearClipPlane=.3f;camera.aspect=2.4f;
            Wall(new Vector3(0,1.6f,-1.2f),new Vector3(6,4,.1f));Tick();
            var corners=new Vector3[4];camera.CalculateFrustumCorners(new Rect(0,0,1,1),camera.nearClipPlane,Camera.MonoOrStereoscopicEye.Mono,corners);
            foreach(var corner in corners) Assert.Greater(view.transform.TransformPoint(corner).z,player.transform.position.z-1.15f);
        }

        [Test] public void FirstPersonRestoresWeaponsWhenTheViewChangesOrStopsRendering()
        {
            var rifle = player.AddComponent<MeshRenderer>();
            var holstered = new GameObject("Holstered weapon");
            holstered.transform.SetParent(player.transform);
            var pistol = holstered.AddComponent<MeshRenderer>();
            pistol.shadowCastingMode = ShadowCastingMode.Off;
            holstered.SetActive(false);
            wall = new GameObject("New camera target");
            var newRifle = wall.AddComponent<MeshRenderer>();

            rig.SetBinoculars(true, 1.6f);
            holstered.SetActive(true);
            Assert.AreEqual(ShadowCastingMode.ShadowsOnly, rifle.shadowCastingMode);
            Assert.AreEqual(ShadowCastingMode.ShadowsOnly, pistol.shadowCastingMode);
            rig.SetTarget(wall.transform);
            Assert.AreEqual(ShadowCastingMode.On, rifle.shadowCastingMode);
            Assert.AreEqual(ShadowCastingMode.Off, pistol.shadowCastingMode);
            Assert.AreEqual(ShadowCastingMode.ShadowsOnly, newRifle.shadowCastingMode);

            var camera = view.GetComponent<Camera>();
            camera.enabled = false;
            Tick();
            Assert.AreEqual(ShadowCastingMode.On, newRifle.shadowCastingMode);
            camera.enabled = true;
            Tick();
            Assert.AreEqual(ShadowCastingMode.ShadowsOnly, newRifle.shadowCastingMode);
            rig.SetBinoculars(false, 1.6f);
            Assert.AreEqual(ShadowCastingMode.On, newRifle.shadowCastingMode);
        }

        [Test]
        public void CutsceneKeepsCaptureUnlessPointerUiTakesOver()
        {
            var wanted = typeof(ThirdPersonCamera).GetField("_cursorWanted", BindingFlags.Static | BindingFlags.NonPublic);
            bool cinematic = true, panel = false;
            rig.InputAllowed = () => !cinematic && !panel;
            rig.ShowCursorWhenBlocked = () => panel;
            rig.CinematicActive = () => cinematic;
            Tick();
            Assert.IsTrue((bool)wanted.GetValue(null));
            Assert.IsFalse(Cursor.visible);
            panel = true;
            Tick();
            Assert.IsFalse((bool)wanted.GetValue(null));
            Assert.IsTrue(Cursor.visible);
            panel = false;
            Tick();
            Assert.IsTrue((bool)wanted.GetValue(null));
            Assert.IsFalse(rig.InputAllowed());
            cinematic = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            rig.RefreshCursor();
            Assert.IsTrue((bool)wanted.GetValue(null));
            Assert.IsFalse(Cursor.visible);
        }

        [Test]
        public void HidingThePanelWhileWaitingForButtonReleaseDoesNotEnableLook()
        {
            bool open = true;
            rig.ShowCursorWhenBlocked = () => open;
            rig.RefreshCursor();
            Assert.IsTrue(Cursor.visible);
            open = false;
            rig.RefreshCursor();
            Tick();
            Assert.IsFalse(Cursor.visible);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
        }

        [Test]
        public void FocusReturnUsesCurrentScreenAndIgnoresRetiredCamera()
        {
            var focus = typeof(ThirdPersonCamera).GetMethod("OnApplicationFocus", Private);
            bool panel = true;
            rig.InputAllowed = () => !panel;
            rig.ShowCursorWhenBlocked = () => panel;
            rig.RefreshCursor();
            Assert.IsTrue(Cursor.visible);
            panel = false;
            focus.Invoke(rig, new object[] { true });
            Assert.IsFalse(Cursor.visible);
            view.GetComponent<Camera>().enabled = false;
            panel = true;
            focus.Invoke(rig, new object[] { true });
            Assert.IsFalse(Cursor.visible);
            view.GetComponent<Camera>().enabled = true;
            focus.Invoke(rig, new object[] { true });
            Assert.IsTrue(Cursor.visible);
        }

#if UNITY_EDITOR
        [Test]
        public void EditorSupportsRestoringGameViewCaptureAfterEscape()
        {
            // A regular lock-state test cannot detect the Editor's separate GameView gate.
            var field = typeof(ThirdPersonCamera).GetField("AllowGameViewCursor", BindingFlags.Static | BindingFlags.NonPublic);
            var method = field?.GetValue(null) as MethodInfo;
            Assert.NotNull(method, "Check GameView cursor handling after upgrading Unity.");
            Assert.AreEqual("UnityEditor.GameView", method.DeclaringType.FullName);
        }
#endif

        [TestCase(false)]
        [TestCase(true)]
        public void CursorComesBackWhenTheScreenThatTookItCloses(bool closeWithEscape)
        {
            // What the camera asks for, and the real cursor too where this editor has one (batch mode has none).
            var wanted = typeof(ThirdPersonCamera).GetField("_cursorWanted", BindingFlags.Static | BindingFlags.NonPublic);
            var input = new InputTestFixture();
            input.Setup();
            try
            {
                var keyboard = InputSystem.AddDevice<Keyboard>();
                var mouse = InputSystem.AddDevice<Mouse>();
                Cursor.lockState = CursorLockMode.Locked;
                bool realCursor = Cursor.lockState == CursorLockMode.Locked;
                bool screenOpen = true;
                rig.InputAllowed = () => !screenOpen;
                Tick();
                input.Press(mouse.leftButton);
                Tick();
                Assert.IsFalse((bool)wanted.GetValue(null), "Clicking inside the UI must keep the pointer free.");
                Assert.IsTrue(Cursor.visible);
                if (realCursor) Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
                input.Release(mouse.leftButton);
                if (closeWithEscape)
                {
                    // ForestMenu.Update closes the panel before the camera runs in this same frame.
                    input.Press(keyboard.escapeKey);
                    Assert.IsTrue(Keyboard.current.escapeKey.wasPressedThisFrame);
                }
                screenOpen = false;
                Tick();
                Assert.IsTrue((bool)wanted.GetValue(null), "Closing the UI must restore gameplay without a click.");
                Assert.IsFalse(Cursor.visible);
                if (realCursor) Assert.AreEqual(CursorLockMode.Locked, Cursor.lockState);
                InputSystem.Update();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                Tick();
                Assert.IsFalse(Cursor.visible, "A late release must not leave the pointer visible during gameplay.");
                if (realCursor) Assert.AreEqual(CursorLockMode.Locked, Cursor.lockState);
            }
            finally
            {
                input.TearDown();
            }
        }
    }
}
