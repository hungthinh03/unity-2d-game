using NordicPlatformer.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using System.Collections.Generic;

namespace NordicPlatformer.UI
{
    public sealed class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private SceneLoader loader;
        [SerializeField] private GameObject quitConfirmDialog;
        [SerializeField] private GameObject arComingSoonDialog;

        private GameObject returnFocus;

        public GameObject QuitConfirmDialog => quitConfirmDialog;
        public GameObject ARComingSoonDialog => arComingSoonDialog;
        public Transform ActiveDialogTransform
        {
            get
            {
                if (arComingSoonDialog != null && arComingSoonDialog.activeInHierarchy) return arComingSoonDialog.transform;
                if (quitConfirmDialog != null && quitConfirmDialog.activeInHierarchy) return quitConfirmDialog.transform;
                return null;
            }
        }

        private void Awake()
        {
            if (loader == null)
            {
                loader = Object.FindAnyObjectByType<SceneLoader>();
            }
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            bool cancel = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);

            if (cancel)
            {
                if (arComingSoonDialog != null && arComingSoonDialog.activeSelf)
                    CloseARComingSoon();
                else if (quitConfirmDialog != null && quitConfirmDialog.activeSelf)
                    CancelQuit();
            }
#endif

            
            var touch = Touchscreen.current;
            if (touch == null || !touch.primaryTouch.press.wasPressedThisFrame) return;

            Vector2 pos = touch.primaryTouch.position.ReadValue();
            string top = "none";

            if (EventSystem.current != null)
            {
                var data = new PointerEventData(EventSystem.current) { position = pos };
                var results = new List<RaycastResult>();
                EventSystem.current.RaycastAll(data, results);
                if (results.Count > 0) top = results[0].gameObject.name;
            }

            Debug.Log($"TOUCH pos={pos} top={top}");
            
        }

        public void StartGame()
        {
            Debug.Log($"StartGame called, loader={(loader != null ? loader.name : "NULL")}");
            if (loader != null) loader.OpenLevelSelect();
        }

        public void OpenLevelSelect()
        {
            Debug.Log($"OpenLevelSelect: loader={(loader ? loader.name : "NULL")}");
            Debug.Log($"LevelSelect in build: {Application.CanStreamedLevelBeLoaded("Assets/_Game/Scenes/Menus/LevelSelect.unity")}");
            if (loader == null)
            {
                Debug.LogError("MainMenuUI: loader is null");
                return;
            }
            loader.OpenLevelSelect();
            if (loader != null) loader.OpenLevelSelect();
        }

        public void OpenARGame()
        {
            UIClickAudio.Play();
            if (loader != null) loader.OpenARGame();
        }

        public void ShowARComingSoon()
        {
            UIClickAudio.Play();
            if (quitConfirmDialog != null && quitConfirmDialog.activeSelf)
            {
                quitConfirmDialog.SetActive(false);
            }
            if (arComingSoonDialog != null)
            {
                returnFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                arComingSoonDialog.SetActive(true);
                arComingSoonDialog.transform.SetAsLastSibling();
                var closeButton = arComingSoonDialog.GetComponentInChildren<Button>(true);
                if (closeButton != null) closeButton.Select();
            }
        }

        public void CloseARComingSoon()
        {
            UIClickAudio.Play();
            if (arComingSoonDialog != null)
            {
                arComingSoonDialog.SetActive(false);
            }
            RestoreFocus();
        }

        public void ShowQuitConfirm()
        {
            UIClickAudio.Play();
            if (arComingSoonDialog != null && arComingSoonDialog.activeSelf)
            {
                arComingSoonDialog.SetActive(false);
            }
            if (quitConfirmDialog != null)
            {
                returnFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                quitConfirmDialog.SetActive(true);
                quitConfirmDialog.transform.SetAsLastSibling();
                var buttons = quitConfirmDialog.GetComponentsInChildren<Button>(true);
                if (buttons.Length > 0) buttons[buttons.Length - 1].Select();
            }
            else
            {
                Quit();
            }
        }

        public void CancelQuit()
        {
            UIClickAudio.Play();
            if (quitConfirmDialog != null)
            {
                quitConfirmDialog.SetActive(false);
            }
            RestoreFocus();
        }

        private void RestoreFocus()
        {
            if (EventSystem.current != null && returnFocus != null && returnFocus.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(returnFocus);
            }
            returnFocus = null;
        }

        public void ConfirmQuit()
        {
            UIClickAudio.Play();
            Quit();
        }

        public void Quit()
        {
            if (loader != null)
            {
                loader.Quit();
            }
            else
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }
    }
}
