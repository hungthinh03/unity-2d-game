using NordicPlatformer.World.Checkpoints;
using UnityEngine;

namespace NordicPlatformer.World.Puzzles
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class PressureSwitch : MonoBehaviour
    {
        [SerializeField] private RuneDoor door;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Sprite dormantSprite;
        [SerializeField] private Sprite activatedSprite;
        [SerializeField] private AudioClip activateSound;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private float pressDepression = 0.06f;

        private bool activated;
        private Vector3 initialVisualPos;
        private bool cached;

        public bool Activated => activated;
        public RuneDoor Door => door;
        public SpriteRenderer Visual => visual;
        public Sprite DormantSprite => dormantSprite;
        public Sprite ActivatedSprite => activatedSprite;

        private void Awake()
        {
            CachePos();
            if (door == null)
            {
                var allDoors = FindObjectsByType<RuneDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                float minDist = float.MaxValue;
                foreach (var d in allDoors)
                {
                    float dist = Vector3.Distance(transform.position, d.transform.position);
                    if (dist < minDist)
                    {
                        minDist = dist;
                        door = d;
                    }
                }
            }
            ResetState();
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
            if (activated || other == null || other.GetComponentInParent<RespawnController>() == null) return;
            activated = true;

            if (visual != null)
            {
                CachePos();
                if (activatedSprite != null)
                    visual.sprite = activatedSprite;
                visual.color = Color.white;
                visual.transform.localPosition = initialVisualPos + new Vector3(0, -pressDepression, 0);
            }

            if (audioSource != null && activateSound != null)
            {
                audioSource.PlayOneShot(activateSound);
            }

            if (door != null)
                door.SetOpen(true);
        }

        private void OnEnable()
        {
            ResetState();
        }

        private void ResetState()
        {
            activated = false;
            if (door != null) door.SetOpen(false);
            if (visual != null)
            {
                CachePos();
                if (dormantSprite != null)
                    visual.sprite = dormantSprite;
                visual.color = Color.white;
                visual.transform.localPosition = initialVisualPos;
            }
        }
    }
}
