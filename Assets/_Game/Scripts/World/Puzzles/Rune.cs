
using UnityEngine;

namespace NordicPlatformer.World.Puzzles
{
    public sealed class Rune : MonoBehaviour
    {
        [Header("Visuals")]
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Sprite inactiveSprite;
        [SerializeField] private Sprite activeSprite;

        public bool IsTriggered { get; private set; }

        private void Awake()
        {
            SetTriggered(false);
        }

        public void SetTriggered(bool triggered)
        {
            IsTriggered = triggered;

            if (visual == null)
                return;

            visual.sprite = triggered ? activeSprite : inactiveSprite;
        }
    }
}
