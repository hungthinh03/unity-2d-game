using UnityEngine;
using UnityEngine.InputSystem;

namespace NordicPlatformer.Input
{
    public static class InputBindingPreferences
    {
        private const string Key = "Nordic.InputBindings.v1";
        public static event System.Action Changed;

        public static void Load(InputActionAsset actions)
        {
            var gameplay = actions.FindActionMap("Gameplay", true);
            gameplay.RemoveAllBindingOverrides();
            string json = PlayerPrefs.GetString(Key, string.Empty);
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                gameplay.LoadBindingOverridesFromJson(json);
            }
            catch (System.Exception error)
            {
                gameplay.RemoveAllBindingOverrides();
                Debug.LogWarning("Could not load input bindings: " + error.Message);
            }
        }

        public static void Save(InputActionAsset actions)
        {
            PlayerPrefs.SetString(Key, actions.FindActionMap("Gameplay", true).SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
