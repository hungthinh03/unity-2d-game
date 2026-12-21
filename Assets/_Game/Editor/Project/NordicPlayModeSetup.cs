using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NordicPlatformer.EditorTools
{
    [InitializeOnLoad]
    public static class NordicPlayModeSetup
    {
        private const string PrefKey = "NordicPlatformer_AlwaysStartFromMainMenu";
        public const string MainMenuScenePath = "Assets/_Game/Scenes/Menus/MainMenu.unity";

        static NordicPlayModeSetup()
        {
            EditorApplication.delayCall += EnsurePlayModeStartScene;
        }

        public static bool AlwaysStartFromMainMenu
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set
            {
                EditorPrefs.SetBool(PrefKey, value);
                EnsurePlayModeStartScene();
            }
        }

        [MenuItem("Tools/Nordic Platformer/Play Mode/Always Start From Main Menu", false, 10)]
        private static void ToggleAlwaysStartFromMainMenu()
        {
            AlwaysStartFromMainMenu = !AlwaysStartFromMainMenu;
            Debug.Log($"[NordicPlatformer] Luôn mở màn hình nền (MainMenu) khi chạy game: {AlwaysStartFromMainMenu}");
        }

        [MenuItem("Tools/Nordic Platformer/Play Mode/Always Start From Main Menu", true)]
        private static bool ToggleAlwaysStartFromMainMenuValidate()
        {
            Menu.SetChecked("Tools/Nordic Platformer/Play Mode/Always Start From Main Menu", AlwaysStartFromMainMenu);
            return true;
        }

        [MenuItem("Tools/Nordic Platformer/Play Mode/Set Main Menu As Start Scene Now", false, 11)]
        public static void EnsurePlayModeStartScene()
        {
            if (AlwaysStartFromMainMenu)
            {
                var menuScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath);
                if (menuScene != null && EditorSceneManager.playModeStartScene != menuScene)
                {
                    EditorSceneManager.playModeStartScene = menuScene;
                }
            }
            else
            {
                if (EditorSceneManager.playModeStartScene != null)
                {
                    EditorSceneManager.playModeStartScene = null;
                }
            }
        }
    }
}
