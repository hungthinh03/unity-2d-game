using UnityEngine;

namespace NordicPlatformer.UI
{
    [CreateAssetMenu(menuName = "Nordic/Shared UI and Item Art", fileName = "SharedArtCatalog")]
    public sealed class SharedArtCatalog : ScriptableObject
    {
        public Sprite panel, primaryButton, secondaryButton;
        public Sprite back, journal, settings, pause, restart, close, volume, muted, play;
        public Sprite regularCoin, secretCoin;
    }
}
