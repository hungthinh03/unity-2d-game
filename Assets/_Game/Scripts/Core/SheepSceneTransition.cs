using System;
using System.Collections;
using NordicPlatformer.Input;
using NordicPlatformer.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NordicPlatformer.Core
{
    public sealed class SheepSceneTransition : MonoBehaviour
    {
        const float CloseSeconds = .36f, HoldSeconds = .54f, OpenSeconds = .40f;
        static readonly int Size = Shader.PropertyToID("_IrisSize");
        static readonly int Ink = Shader.PropertyToID("_Ink");
        static readonly int Opacity = Shader.PropertyToID("_Opacity");
        // The last few frames of the closing iris undershoot, then settle on the illustrated icon.
        static readonly AnimationCurve CloseSize = new AnimationCurve(
            new Keyframe(0,12), new Keyframe(.09f,7), new Keyframe(.17f,3.9f),
            new Keyframe(.245f,1.50f), new Keyframe(.30f,.91f), new Keyframe(CloseSeconds,1));
        static readonly AnimationCurve OpenSize = new AnimationCurve(
            new Keyframe(0,1), new Keyframe(.10f,.85f), new Keyframe(.17f,.94f),
            new Keyframe(.22f,1.13f), new Keyframe(.27f,1.95f), new Keyframe(.32f,4.1f),
            new Keyframe(OpenSeconds,12));

        static SheepSceneTransition()
        {
            foreach (var curve in new[] { CloseSize, OpenSize })
                for (int i = 1; i < curve.length - 1; i++)
                    if ((curve[i].value - curve[i-1].value) * (curve[i+1].value - curve[i].value) > 0)
                        curve.SmoothTangents(i, 0);
        }

        static SheepSceneTransition active;
        AsyncOperation pending;
        Material material;
        EventSystem events;
        PlayerInputReader player;
        bool restoreNavigation, reducedMotion;
        float restoreTime;

        public static bool IsActive => active != null;
        public static bool CrossPassage(Action underCover)
        {
            if (IsActive || underCover == null) return false;
            var transition = Create();
            transition.StartCoroutine(transition.ChangePassage(underCover));
            return true;
        }

        public static void Load(string path)
        {
            if (IsActive) return;
            if (string.IsNullOrEmpty(path) || !Application.CanStreamedLevelBeLoaded(path))
                throw new ArgumentException("Scene is unavailable in this build: " + path, nameof(path));
            var transition = Create();
            try
            {
                var operation = SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
                if (operation == null) throw new InvalidOperationException("Could not load " + path);
                operation.allowSceneActivation = false;
                transition.pending = operation;
                transition.StartCoroutine(transition.ChangeScene(operation));
            }
            catch
            {
                transition.Finish();
                throw;
            }
        }

        // The map in the opening shot fades up from black on a cold launch.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void OnBoot()
        {
            SceneManager.sceneLoaded -= FirstScene;
            SceneManager.sceneLoaded += FirstScene;
        }

        static void FirstScene(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= FirstScene;
            if (IsActive || scene.path != "Assets/_Game/Scenes/Menus/MainMenu.unity") return;
            var transition = Create();
            transition.StartCoroutine(transition.OpenTitle());
        }

        static SheepSceneTransition Create()
        {
            var template = Resources.Load<Material>("SheepIris");
            if (!template || !template.mainTexture) throw new InvalidOperationException("Missing sheep loading artwork.");
            var root = new GameObject("Sheep scene transition", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            DontDestroyOnLoad(root);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var transition = root.AddComponent<SheepSceneTransition>();
            active = transition;
            transition.material = new Material(template);
            var image = new GameObject("Sheep iris", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(root.transform, false);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            image.texture = template.mainTexture;
            image.material = transition.material;
            transition.reducedMotion = PlayerPrefs.GetInt(WorldMapUI.MotionKey, 0) == 1;
            transition.restoreTime = Time.timeScale;
            transition.LockInput();
            Time.timeScale = 0;
            return transition;
        }

        IEnumerator OpenTitle()
        {
            var image = GetComponentInChildren<RawImage>();
            image.material = null;
            image.texture = Texture2D.whiteTexture;
            yield return Animate(1f, t => image.color = new Color(0, 0, 0, 1-Mathf.SmoothStep(0,1,t)));
            Finish();
        }

        IEnumerator CloseCover()
        {
            yield return Animate(CloseSeconds, t =>
            {
                if (reducedMotion) Pose(1, 1, Mathf.SmoothStep(0,1,t));
                else Pose(CloseSize.Evaluate(t*CloseSeconds), Mathf.SmoothStep(0,1,Mathf.InverseLerp(.79f,1,t)), 1);
            });
            Pose(1,1,1);
        }

        IEnumerator ChangePassage(Action underCover)
        {
            try
            {
                yield return CloseCover();
                yield return null;
                underCover();
                yield return new WaitForSecondsRealtime(HoldSeconds);
                // The incoming fall is already in motion as the aperture opens.
                Time.timeScale = restoreTime;
                yield return OpenCover();
            }
            finally { if (this && active == this) Finish(); }
        }

        IEnumerator ChangeScene(AsyncOperation load)
        {
            yield return CloseCover();
            double covered = Time.realtimeSinceStartupAsDouble;
            yield return null; // Present a fully opaque frame before the engine swaps cameras and HUDs.
            while (load.progress < .9f) yield return null;
            SceneManager.sceneLoaded += DestinationReady;
            load.allowSceneActivation = true;
            yield return load;
            while (Time.realtimeSinceStartupAsDouble - covered < HoldSeconds) yield return null;
            yield return OpenCover();
            Finish();
        }

        IEnumerator OpenCover()
        {
            yield return Animate(OpenSeconds, t =>
            {
                if (reducedMotion) Pose(1, 1, 1-Mathf.SmoothStep(0,1,t));
                else Pose(OpenSize.Evaluate(t*OpenSeconds), 1-Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.34f)), 1);
            });
        }

        void DestinationReady(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= DestinationReady;
            restoreTime = 1;
            LockInput();
            Time.timeScale = 0;
        }

        void LockInput()
        {
            var current = EventSystem.current;
            if (current && current != events)
            {
                if (events) events.sendNavigationEvents = restoreNavigation;
                events = current;
                restoreNavigation = events.sendNavigationEvents;
                events.sendNavigationEvents = false;
            }
            var reader = FindAnyObjectByType<PlayerInputReader>();
            if (reader && reader.isActiveAndEnabled)
            {
                player = reader;
                player.enabled = false;
            }
        }

        static IEnumerator Animate(float seconds, Action<float> apply)
        {
            float elapsed = 0;
            apply(0);
            while (elapsed < seconds)
            {
                yield return null;
                // Do not skip straight across the aperture if scene integration stalls a frame.
                elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
                apply(Mathf.Min(elapsed / seconds, 1));
            }
        }

        void Pose(float size, float ink, float opacity)
        {
            float aspect = (float)Screen.width / Mathf.Max(1,Screen.height);
            float wide = Mathf.Max(aspect, 1f/aspect);
            float fill = Mathf.Max(12, wide * 6);
            float aperture = size > 1 ? Mathf.LerpUnclamped(1,fill,(size-1)/11) : size;
            material.SetFloat(Size, aperture);
            material.SetFloat(Ink, ink);
            material.SetFloat(Opacity, opacity);
        }

        void Finish()
        {
            GetComponent<Canvas>().enabled = false;
            Release();
            Destroy(gameObject);
        }

        void Release()
        {
            if (events) events.sendNavigationEvents = restoreNavigation;
            if (player) player.enabled = true;
            Time.timeScale = restoreTime;
            active = null;
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= DestinationReady;
            if (active == this)
            {
                if (pending != null && !pending.isDone) pending.allowSceneActivation = true;
                Release();
            }
            if (material) Destroy(material);
        }
    }
}
