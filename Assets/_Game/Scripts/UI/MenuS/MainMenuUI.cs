using NordicPlatformer.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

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
            if (!cancel) return;
            if (arComingSoonDialog != null && arComingSoonDialog.activeSelf)
            {
                CloseARComingSoon();
            }
            else if (quitConfirmDialog != null && quitConfirmDialog.activeSelf)
            {
                CancelQuit();
            }
#endif
        }

        public void StartGame()
        {
            if (loader != null) loader.OpenLevelSelect();
        }

        public void OpenLevelSelect()
        {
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
