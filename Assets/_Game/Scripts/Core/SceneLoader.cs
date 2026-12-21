using UnityEngine;
using UnityEngine.SceneManagement;
using NordicPlatformer.Progression;

namespace NordicPlatformer.Core
{
    public sealed class SceneLoader : MonoBehaviour
    {
        [SerializeField] private string movementScene = "Assets/_Game/Scenes/Tests/MovementTest.unity";
        [SerializeField] private string forestScene = "Assets/_Game/Scenes/Levels/Forest/LV_Forest_01.unity";
        [SerializeField] private string menuScene = "Assets/_Game/Scenes/Menus/MainMenu.unity";
        private const string levelSelectScene = "Assets/_Game/Scenes/Menus/LevelSelect.unity";
        public const string ARGameScenePath = "Assets/_Game/Scenes/Modes/LV_AR_SnowDragon.unity";
        private string FirstScene => forestScene == StageCatalog.OriginalForest ? GetLevelScenePath(1) : forestScene;
        public void StartGame() => Load(FirstScene);
        public void OpenLevelSelect() => Load(levelSelectScene);
        public void OpenARGame() => Load(ARGameScenePath);
        public static string GetLevelScenePath(int stage)
        {
            return StageCatalog.Get(stage).ScenePath;
        }
        public void LoadLevel1() => Load(GetLevelScenePath(1));
        public void LoadLevel(int stage) => Load(GetLevelScenePath(stage));
        public void LoadLevel2() => Load(GetLevelScenePath(2));
        public void LoadLevel3() => Load(GetLevelScenePath(3));
        public void LoadLevel4() => Load(GetLevelScenePath(4));
        public void LoadLevel5() => Load(GetLevelScenePath(5));
        public void NextLevel()
        {
            var current = StageCatalog.FindByScenePath(SceneManager.GetActiveScene().path);
            if (current == null) { Load(GetLevelScenePath(1)); return; }
            if (current.Number < StageCatalog.Count) Load(GetLevelScenePath(current.Number + 1)); else OpenLevelSelect();
        }
        public void Restart()
        {
            var current = SceneManager.GetActiveScene().path;
            Load(string.IsNullOrEmpty(current) || current == menuScene ? FirstScene : current);
        }
        public void MainMenu() => Load(menuScene);
        private static void Load(string scene) => SheepSceneTransition.Load(scene);
        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
