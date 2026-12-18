using System;
using ShadowVale.Bootstrap;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace ShadowVale.Map01
{
    public sealed partial class ForestMenu
    {
        private const int PauseSettingsIndex = 1;
        private const int PauseSaveIndex = 2;
        internal const string TitlePosterResource = "Menu/VideoOpening";
        private static readonly string[] GameplayPauseLabels = { "TIẾP TỤC", "CÀI ĐẶT", "LƯU GAME", "THOÁT" };
        private static readonly string[] TutorialPauseLabels = { "TIẾP TỤC", "CÀI ĐẶT", "THỬ LẠI BƯỚC NÀY", "BỎ QUA HƯỚNG DẪN", "THOÁT" };
        private string[] PauseLabels => tutorial == null ? GameplayPauseLabels : TutorialPauseLabels;
        private const int TutorialRetryIndex = 2, TutorialSkipIndex = 3;
        private bool CanRetryLesson => tutorial != null && !tutorial.Transitioning && tutorial.Step != TutorialStep.Capture;
        private static readonly Color PauseTint = new Color(.035f, .042f, .028f, .44f);
        private static readonly Color TitleGold = new Color32(219, 181, 113, 255);
        private VideoPlayer titleVideo;
        private bool titleVideoUnavailable;
        private Material wordmarkTint;
        private RenderTexture titleWordmark;
        private bool wordmarkTintUnavailable;
        private Material pauseBlur;
        private RenderTexture pauseBackdrop;

        private bool ShowingTitle => !HasGameplay && visible && !loading && (intro == null || !intro.Active) &&
            !GameCredits.Rolling && SceneManager.GetActiveScene().name == GameBootstrap.MenuScene;

        private Texture TitleBackdrop => titleVideo != null && titleVideo.isPrepared && titleVideo.frame >= 0 &&
            titleVideo.texture != null ? titleVideo.texture : titlePoster;

        private void PrepareTitleWordmark()
        {
            if (wordmark == null || wordmarkTintUnavailable ||
                (titleWordmark != null && titleWordmark.IsCreated())) return;

            if (wordmarkTint == null) {
                var shader = Resources.Load<Shader>("Menu/WordmarkTint");
                if (shader == null || !shader.isSupported) {
                    wordmarkTintUnavailable = true;
                    return;
                }
                wordmarkTint = new Material(shader);
            }
            if (titleWordmark == null) {
                titleWordmark = new RenderTexture(wordmark.width, wordmark.height, 0, RenderTextureFormat.ARGB32) {
                    name = "Gold title wordmark", filterMode = FilterMode.Bilinear
                };
            }
            var active = RenderTexture.active;
            Graphics.Blit(wordmark, titleWordmark, wordmarkTint);
            RenderTexture.active = active;
        }

        private void TickTitleVideo()
        {
            if (!ShowingTitle) {
                StopTitleVideo();
                return;
            }
            if (titleVideo != null || titleVideoUnavailable) return;

            var host = new GameObject("Main menu background video");
            titleVideo = host.AddComponent<VideoPlayer>();
            titleVideo.playOnAwake = false;
            titleVideo.isLooping = true;
            titleVideo.source = VideoSource.Url;
            // The bundled H.264 clip uses zero-based timestamps without reordered frames for Windows loop playback.
            titleVideo.url = new Uri(Application.streamingAssetsPath + "/Video/ShadowVale_Menu.mp4").AbsoluteUri;
            titleVideo.renderMode = VideoRenderMode.APIOnly;
            titleVideo.audioOutputMode = VideoAudioOutputMode.None;
            titleVideo.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            titleVideo.waitForFirstFrame = true;
            titleVideo.skipOnDrop = true;
            titleVideo.prepareCompleted += PlayTitleVideo;
            titleVideo.errorReceived += TitleVideoError;
            titleVideo.Prepare();
        }

        private void PlayTitleVideo(VideoPlayer video)
        {
            if (video == titleVideo && ShowingTitle) video.Play();
        }

        private void TitleVideoError(VideoPlayer video, string error)
        {
            if (video != titleVideo) return;
            Debug.LogWarning($"Main menu background video could not play: {error}", this);
            titleVideoUnavailable = true;
            StopTitleVideo();
        }

        private void StopTitleVideo()
        {
            if (titleVideo == null) return;
            titleVideo.prepareCompleted -= PlayTitleVideo;
            titleVideo.errorReceived -= TitleVideoError;
            titleVideo.Stop();
            Destroy(titleVideo.gameObject);
            titleVideo = null;
        }

        private void LateUpdate()
        {
            RefreshTitleCursor();
            if (!visible || loading || !HasGameplay || !GameplayPaused) return;
            int width = Mathf.Max(1, Screen.width / 4);
            int height = Mathf.Max(1, Screen.height / 4);
            if (pauseBackdrop != null && pauseBackdrop.IsCreated() &&
                pauseBackdrop.width == width && pauseBackdrop.height == height) return;

            var camera = mission != null ? mission.gameCamera : map2?.GameCamera;
            if (camera == null || !camera.isActiveAndEnabled) camera = Camera.main;
            if (camera == null || !camera.isActiveAndEnabled) return;

            if (pauseBlur == null) {
                var shader = Resources.Load<Shader>("Menu/PauseBlur");
                if (shader == null || !shader.isSupported) return;
                pauseBlur = new Material(shader);
            }

            ReleasePauseBackdrop();
            var active = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            var source = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var horizontal = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            source.filterMode = horizontal.filterMode = FilterMode.Bilinear;
            source.wrapMode = horizontal.wrapMode = TextureWrapMode.Clamp;
            pauseBackdrop = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32) {
                name = "Paused gameplay background", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            try {
                camera.targetTexture = source;
                camera.Render();
                pauseBlur.SetVector("_BlurDirection", new Vector4(2.25f / width, 0, 0, 0));
                Graphics.Blit(source, horizontal, pauseBlur);
                pauseBlur.SetVector("_BlurDirection", new Vector4(0, 2.25f / height, 0, 0));
                Graphics.Blit(horizontal, pauseBackdrop, pauseBlur);
            }
            finally {
                camera.targetTexture = previousTarget;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(source);
                RenderTexture.ReleaseTemporary(horizontal);
            }
        }

        private void DrawPauseBackdrop(Rect screen)
        {
            if (pauseBackdrop != null && pauseBackdrop.IsCreated())
                GUI.DrawTexture(screen, pauseBackdrop, ScaleMode.StretchToFill, false);
            Fill(screen, PauseTint);
        }

        private void ReleasePauseBackdrop()
        {
            if (pauseBackdrop == null) return;
            pauseBackdrop.Release();
            Destroy(pauseBackdrop);
            pauseBackdrop = null;
        }

        private void DrawPause()
        {
            const float center = 800, width = 535, height = 86, step = 102;
            float left = center - width / 2;
            float top = 450 - ((PauseLabels.Length - 1) * step + height) / 2;
            var label = new Rect(center - 130, top - 69, 260, 46);
            Plate(label);
            GUI.Label(label, "TẠM DỪNG", caption);

            for (int i = 0; i < PauseLabels.Length; i++) {
                bool enabled = tutorial == null || i != TutorialRetryIndex || CanRetryLesson;
                var row = new Rect(left, top + i * step, width, height);
                if (Button(row, PauseLabels[i], selected == i, enabled, true)) {
                    selected = i;
                    MainAction(i);
                }
            }

            string notice = message ?? (tutorial != null ? TutorialNoSave : null);
            if (!string.IsNullOrEmpty(notice)) {
                var area = new Rect(left, top + (PauseLabels.Length - 1) * step + height + 16, width, 64);
                Plate(area);
                GUI.Label(new Rect(area.x + 23, area.y + 10, area.width - 46, area.height - 20), notice, small);
            }
        }
    }
}
