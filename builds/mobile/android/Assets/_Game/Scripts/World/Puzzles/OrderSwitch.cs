
using NordicPlatformer.World.Checkpoints;
using UnityEngine;

namespace NordicPlatformer.World.Puzzles
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class OrderSwitch : MonoBehaviour
    {
        [Header("Puzzle Configuration")]
        [SerializeField] private OrderDoor orderDoor;

        [Min(1)]
        [SerializeField] private int order = 1;

        [Header("Switch Visuals")]
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Sprite dormantSprite;
        [SerializeField] private Sprite activatedSprite;
        [SerializeField] private float pressDepression = 0.06f;

        [Header("Rune")]
        [SerializeField] private Rune rune;

        [Header("Audio")]
        [SerializeField] private AudioClip activateSound;
        [SerializeField] private AudioSource audioSource;

        private bool activated;
        private Vector3 initialVisualPos;
        private bool cached;

        public int Order => order;
        public bool Activated => activated;
        public SpriteRenderer Visual => visual;

        private void Awake()
        {
            CachePos();
            ResetSwitch();
        }

        private void CachePos()
        {
            if (cached) return;

            if (visual != null)
            {
                initialVisualPos = visual.transform.localPosition;

                if (dormantSprite != null && visual.sprite == null)
                    visual.sprite = dormantSprite;
            }

            cached = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TriggerSwitch(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TriggerSwitch(other);
        }

        private void TriggerSwitch(Collider2D other)
        {
            if (activated || other == null)
                return;

            if (other.GetComponentInParent<RespawnController>() == null)
                return;

            activated = true;

            // Activate switch visual
            if (visual != null)
            {
                CachePos();

                if (activatedSprite != null)
                    visual.sprite = activatedSprite;

                visual.color = Color.white;

                visual.transform.localPosition =
                    initialVisualPos + new Vector3(0, -pressDepression, 0);
            }

            // Activate associated Rune
            SetRuneTriggered(true);

            // Play activation sound
            if (audioSource != null && activateSound != null)
                audioSource.PlayOneShot(activateSound);

            // Notify OrderDoor
            if (orderDoor != null)
                orderDoor.RegisterActivation(this);
        }

        // ==========================================
        // RUNE MANAGEMENT
        // ==========================================

        private void SetRuneTriggered(bool triggered)
        {
            if (rune != null)
                rune.SetTriggered(triggered);
        }

        // ==========================================
        // SWITCH RESET
        // ==========================================

        public void ResetSwitch()
        {
            activated = false;

            // Reset switch visual
            if (visual != null)
            {
                CachePos();

                if (dormantSprite != null)
                    visual.sprite = dormantSprite;

                visual.color = Color.white;
                visual.transform.localPosition = initialVisualPos;
            }

            // Reset associated Rune
            SetRuneTriggered(false);
        }

        private void OnEnable()
        {
            ResetSwitch();
        }
    }
}
