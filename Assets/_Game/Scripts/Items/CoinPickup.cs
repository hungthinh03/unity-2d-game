using NordicPlatformer.Audio;
using NordicPlatformer.Core;
using NordicPlatformer.Progression;
using NordicPlatformer.World.Checkpoints;
using NordicPlatformer.World.Midgard;
using UnityEngine;

namespace NordicPlatformer.Items
{
    public sealed class CoinPickup : MonoBehaviour
    {
        [SerializeField] private int value = 1;
        [SerializeField] private bool secret;
        [SerializeField] private int secretIndex;
        [SerializeField] private MidgardRun run;
        [SerializeField] private MidgardDreamTrial dream;
        public bool IsSecret => secret;
        public int SecretIndex => secretIndex;
        public MidgardDreamTrial Dream => dream;
        private bool collected;

        private void Start()
        {
            if (secret || dream != null) return;
            var face = transform.Find("Visual");
            if (face != null && face.TryGetComponent<SpriteRenderer>(out var renderer))
                gameObject.AddComponent<TrailCoinMotion>().Bind(renderer);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponentInParent<RespawnController>();
            if (collected || player == null || player.Session == null || player.Session.State != SessionState.Playing) return;
            if(dream!=null&&!dream.Active)return;
            collected = true;

            if(dream!=null) { CoinAudio.Play(secret); dream.Collect(); }
            else if (secret)
            {
                var tracker = CampaignRunTracker.Ensure(player.Session);
                int before = run != null ? run.SecretMask : tracker != null ? tracker.SecretsMask : 0;
                TryGetComponent<SecretCoinVisual>(out var secretVisual);
                if (run != null) run.Secret(secretIndex, secretVisual == null);
                else tracker?.RecordSecret(secretIndex);
                int after = run != null ? run.SecretMask : tracker != null ? tracker.SecretsMask : 1;
                if (after != before)
                {
                    CoinAudio.Play(true);
                    if (secretVisual != null)
                        secretVisual.Collect(player.Session, (after & 1) + ((after >> 1) & 1) + ((after >> 2) & 1));
                }
            }
            else
            {
                CoinAudio.Play(false);
                player.Session.CollectRegularCoin(value);
                var visual = transform.Find("Visual");
                if (visual != null && visual.TryGetComponent<SpriteRenderer>(out var art) && art.sprite != null)
                    CoinPickupFlash.Emit(player.Session, art.bounds.center, art.bounds.size.x);
                else
                    CoinPickupFlash.Emit(player.Session, transform.position, .42f);
            }
            gameObject.SetActive(false);
        }
        public void ResetPickup(){collected=false;gameObject.SetActive(true);}
    }
}
