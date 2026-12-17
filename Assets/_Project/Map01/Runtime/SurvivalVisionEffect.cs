using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShadowVale.Map01
{
    /// <summary>
    /// Hunger and thirst on the screen: once a bar runs low the picture now and then swims a little; once one is empty
    /// it goes blurred and dark at the edges and clears again, over and over, each swing lasting between
    /// <see cref="SurvivalSettings.blur_period_min"/> and <see cref="SurvivalSettings.blur_period_max"/> seconds
    /// (picked afresh each time). A global URP volume (Gaussian depth of field, vignette, a little less colour) whose
    /// weight follows the swing, made the way LowHealthEffect makes its own.
    /// </summary>
    public sealed class SurvivalVisionEffect : MonoBehaviour
    {
        /// <summary>How far a low (not yet empty) bar swings the picture, against an empty one's full swing.</summary>
        public const float LowStrength = .3f;

        private PlayerVitals vitals;
        private CharacterHudSession session;
        private Volume volume;
        private VolumeProfile profile;
        private UniversalAdditionalCameraData cameraData;
        private bool addedLayer, turnedOnPostProcessing;
        private float phase, period = 4, strength;

        /// <summary>The swing's weight this frame, 0 (clear) to 1 (fully blurred): read by the tests.</summary>
        public float Weight => volume != null ? volume.weight : 0;
        public float Period => period;

        public static SurvivalVisionEffect Attach(PlayerVitals vitals)
        {
            var host = new GameObject("Survival • hunger/thirst blur");
            host.transform.SetParent(vitals.transform, false);
            host.layer = 5; // UI, the layer LowHealthEffect's volume uses: the game camera's mask already takes it, or we add it.
            var effect = host.AddComponent<SurvivalVisionEffect>();
            effect.vitals = vitals;
            return effect;
        }

        private void Start()
        {
            session = CharacterHudSession.For(vitals.gameObject);
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 999f;
            volume.weight = 0f;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;
            var focus = profile.Add<DepthOfField>();
            focus.mode.Override(DepthOfFieldMode.Gaussian);
            focus.gaussianStart.Override(0f);
            focus.gaussianEnd.Override(3f);
            focus.gaussianMaxRadius.Override(1.5f);
            focus.highQualitySampling.Override(true);
            var edges = profile.Add<Vignette>();
            edges.intensity.Override(.42f);
            edges.smoothness.Override(.6f);
            edges.color.Override(new Color(.05f, .03f, .02f));
            profile.Add<ColorAdjustments>().saturation.Override(-30f);
            period = NextPeriod();
        }

        private void Update()
        {
            if (volume == null) return;
            BindCamera();
            var model = vitals != null ? vitals.Model : null;
            bool shown = model != null && vitals.NeedsRunning && session != null && session.IsInitialized && !session.Cinematic
                && !ForestMenu.Visible && (session.ModernHealth == null || !session.ModernHealth.IsDead);
            float target = !shown ? 0 : model.Starving || model.Parched ? 1 : model.HungerLow || model.ThirstLow ? LowStrength : 0;
            // The strength eases in and out so the swing never starts or stops with a jump.
            strength = Mathf.MoveTowards(strength, target, Time.deltaTime);
            if (strength <= 0) { volume.weight = 0; phase = 0; return; }
            phase += Time.deltaTime / Mathf.Max(.1f, period);
            if (phase >= 1) { phase -= 1; period = NextPeriod(); }
            // 0 at the start of a swing (clear), 1 half way (blurred), 0 again at its end.
            volume.weight = strength * (.5f - .5f * Mathf.Cos(phase * Mathf.PI * 2));
        }

        private float NextPeriod()
        {
            var s = vitals?.Model?.Survival;
            float min = s != null ? Mathf.Max(.5f, s.blur_period_min) : 3, max = s != null ? Mathf.Max(min, s.blur_period_max) : 5;
            return Random.Range(min, max);
        }

        /// <summary>Post-processing on and this volume's layer in the game camera's mask, once the camera is there.</summary>
        private void BindCamera()
        {
            if (cameraData != null) return;
            var camera = session?.gameCamera != null ? session.gameCamera : Camera.main;
            if (camera == null) return;
            cameraData = camera.GetUniversalAdditionalCameraData();
            if (!cameraData.renderPostProcessing) { cameraData.renderPostProcessing = true; turnedOnPostProcessing = true; }
            int bit = 1 << gameObject.layer;
            if ((cameraData.volumeLayerMask & bit) == 0) { cameraData.volumeLayerMask |= bit; addedLayer = true; }
        }

        private void OnDestroy()
        {
            if (profile != null) Destroy(profile);
            if (cameraData != null)
            {
                // Only what this effect changed goes back.
                if (addedLayer) cameraData.volumeLayerMask &= ~(1 << gameObject.layer);
                if (turnedOnPostProcessing) cameraData.renderPostProcessing = false;
            }
        }
    }
}
