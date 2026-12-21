using NordicPlatformer.Core;
using UnityEngine;

namespace NordicPlatformer.UI
{
    public sealed class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] private GameSession session;
        [SerializeField] private SceneLoader loader;
        public void Resume() { UIClickAudio.Play(); session.Resume(); }
        public void Restart() { UIClickAudio.Play(); loader.Restart(); }
        public void Menu() { UIClickAudio.Play(); loader.MainMenu(); }
    }
}
