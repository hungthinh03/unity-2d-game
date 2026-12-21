using System;
using System.Collections;
using NordicPlatformer.Progression;
using NordicPlatformer.UI;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace NordicPlatformer.Core
{
    [DisallowMultipleComponent]
    public sealed class ThemeManager : MonoBehaviour
    {
        public const string Feed = "chu-de";
        private const string Preference = "Woody.Theme";
        public static AudioClip GameplayMusic { get; private set; }
        public ThemeData Current { get; private set; }
        private ThemeData[] themes;
        private AdafruitIOManager io;
        private ThemeScenery scenery;
        private ChristmasHarborTitle menuTitle;
        private int revision;

        [Serializable]
        private sealed class DataPoint { public string value = ""; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartFromLevel()
        {
            GameplayMusic = null;
            // Direct play from a campaign scene in the Editor bypasses the menu prefab.
            if (AdafruitIOManager.Instance == null &&
                StageCatalog.FindByScenePath(SceneManager.GetActiveScene().path) != null)
                new GameObject("AdafruitIOManager").AddComponent<AdafruitIOManager>();
        }

        private void Start()
        {
            io = GetComponent<AdafruitIOManager>();
            if (io != AdafruitIOManager.Instance) return;
            themes = Resources.LoadAll<ThemeData>("WoodyThemes");
            Current = Resolve(PlayerPrefs.GetString(Preference, "thuong")) ?? Resolve("thuong");
            SceneManager.sceneLoaded += BindScene;
            BindScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
            io.Subscribe(Feed, OnMessage);
            io.FeedSubscribed += OnSubscribed;
            StartCoroutine(Refresh(++revision));
        }

        private ThemeData Resolve(string value)
        {
            string key = value?.Trim();
            return Array.Find(themes, t => string.Equals(t.key, key, StringComparison.OrdinalIgnoreCase));
        }

        private void OnSubscribed(string feed)
        {
            if (feed == Feed) StartCoroutine(Refresh(++revision));
        }

        private IEnumerator Refresh(int requestRevision)
        {
            using var request = io.GetLastTheme();
            if (request == null) yield break;
            yield return request.SendWebRequest();
            // A live command or a newer reconnect takes precedence over this snapshot.
            if (requestRevision != revision) yield break;
            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("[Chủ đề] Chưa tải được chu-de, giữ chủ đề đã lưu.");
                yield break;
            }
            try { OnMessage(JsonUtility.FromJson<DataPoint>(request.downloadHandler.text)?.value); }
            catch (ArgumentException) { Debug.LogWarning("[Chủ đề] Phản hồi REST không hợp lệ."); }
        }

        private void OnMessage(string value)
        {
            var theme = Resolve(value);
            if (theme == null) return;
            ++revision;
            ApplyTheme(theme);
        }

        public void ApplyTheme(ThemeData theme)
        {
            if (theme == null || theme == Current) return;
            Current = theme;
            PlayerPrefs.SetString(Preference, theme.key);
            PlayerPrefs.Save();
            ChristmasTrimmings.Apply(SceneManager.GetActiveScene(), theme.uiTrimmings);
            if (menuTitle != null) menuTitle.Show(theme.mainMenuArtwork);
            if (scenery != null)
            {
                GameplayMusic = theme.music;
                scenery.Show(theme, true);
            }
            Debug.Log("[Chủ đề] " + theme.key);
        }

        private void BindScene(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive && scene != SceneManager.GetActiveScene()) return;
            GameplayMusic = null;
            scenery = null;
            menuTitle = null;
            if (Current != null) ChristmasTrimmings.Apply(scene, Current.uiTrimmings);
            var menu = FindAnyObjectByType<MainMenuUI>();
            if (menu != null && menu.gameObject.scene == scene && Current != null)
            {
                if (!menu.TryGetComponent(out menuTitle))
                    menuTitle = menu.gameObject.AddComponent<ChristmasHarborTitle>();
                menuTitle.Show(Current.mainMenuArtwork);
                return;
            }
            if (StageCatalog.FindByScenePath(scene.path) == null || Current == null) return;
            var camera = Camera.main;
            if (camera == null || camera.gameObject.scene != scene) return;
            GameplayMusic = Current.music;
            scenery = camera.gameObject.AddComponent<ThemeScenery>();
            scenery.Show(Current, false);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= BindScene;
            if (io == null) return;
            io.FeedSubscribed -= OnSubscribed;
            io.Unsubscribe(Feed, OnMessage);
            GameplayMusic = null;
        }
    }
}
