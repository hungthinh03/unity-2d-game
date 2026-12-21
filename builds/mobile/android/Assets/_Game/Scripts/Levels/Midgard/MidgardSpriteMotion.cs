using NordicPlatformer.Combat;
using NordicPlatformer.Player;
using UnityEngine;

namespace NordicPlatformer.World.Midgard
{
    public sealed class MidgardSpriteMotion : MonoBehaviour
    {
        public SpriteRenderer visual;
        public Sprite[] frames;
        public float framesPerSecond = 8;
        public PlayerAttack axeAttack;
        private void LateUpdate()
        {
            if (visual == null) return;
            if (frames != null && frames.Length > 0) visual.sprite = frames[Mathf.FloorToInt(Time.time * framesPerSecond) % frames.Length];
            if (axeAttack == null) return;
            visual.enabled = axeAttack.IsAttacking;
            float face = axeAttack.StrikeFacing;
            float t = axeAttack.StrikeProgress;
            float contact = axeAttack.StrikeImpactDelay / axeAttack.StrikeDuration;
            float swing = t < contact ? Mathf.Lerp(50, -65, t / contact) : Mathf.Lerp(-65, -115, (t-contact)/(1-contact));
            transform.localPosition = new Vector3(face * .65f, .15f, 0);
            transform.localRotation = Quaternion.Euler(0, 0, (swing + (axeAttack.ComboStep == 3 ? 35 : 0)) * face);
            var scale = transform.localScale; scale.x = Mathf.Abs(scale.x) * face; transform.localScale = scale;
        }
    }
}
