using NordicPlatformer.Player;
using UnityEngine;

namespace NordicPlatformer.Combat
{
    /// <summary>Smoke bursts and sound synchronized with each combo contact frame.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(PlayerAttack), typeof(PlayerMovement))]
    public sealed class PlayerPunchFeedback : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer effect;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioClip punchSound;
        [SerializeField, Min(.08f)] private float duration = .26f;
        [SerializeField] private Vector2 offset = new Vector2(.85f, .08f);
        [SerializeField, Range(0, 1)] private float volume = .6f;
        [SerializeField, Min(0)] private float soundStart = .24f;
        private PlayerAttack attack;
        private Health health;
        private float started, facing, strength = 1, effectDuration;
        private int firstFrame;
        private bool playing, audioPaused;

        private void Awake()
        {
            attack = GetComponent<PlayerAttack>();
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            attack.AttackStarted += Clear;
            attack.AttackImpact += OnAttack;
            attack.AttackCancelled += Clear;
            if (health != null) { health.Damaged += Clear; health.Restored += Clear; }
            Clear();
        }

        private void OnDisable()
        {
            if (attack != null) { attack.AttackStarted -= Clear; attack.AttackImpact -= OnAttack; attack.AttackCancelled -= Clear; }
            if (health != null) { health.Damaged -= Clear; health.Restored -= Clear; }
            Clear();
        }

        private void OnAttack()
        {
            if (health != null && health.Current <= 0) return;
            facing = attack.StrikeFacing;
            started = Time.time;
            int step = attack.ComboStep;
            strength = step == 3 ? 1.4f : step == 2 ? 1.1f : .88f;
            // Every hit owns one visual beat; its tail ends before the next wind-up.
            effectDuration = Mathf.Max(.04f, Mathf.Min(duration * (step == 3 ? 1.2f : 1f) / attack.AnimationRate,
                attack.StrikeDuration - attack.StrikeElapsed));
            if (effect != null && frames != null && frames.Length >= 4)
            {
                firstFrame = (step == 3 ? 2 : step == 2 ? 1 : 0) % (frames.Length / 4) * 4;
                playing = true;
                effect.enabled = true;
                // The supplied artwork points left. Keep the direction captured at the strike.
                effect.flipX = facing > 0;
                effect.transform.localPosition = new Vector3((offset.x + (step == 3 ? .13f : 0)) * facing, offset.y + (step == 3 ? .24f : 0), 0);
                effect.transform.localRotation = Quaternion.Euler(0, 0, step == 3 ? 30 * facing : step == 2 ? -8 * facing : 0);
                Render(0);
            }
            if (voice != null && punchSound != null)
            {
                // One dedicated voice prevents rapid attacks from stacking loud audio tails.
                voice.Stop();
                audioPaused = false;
                voice.clip = punchSound;
                voice.volume = Mathf.Clamp01(volume * (step == 3 ? 1.18f : 1f));
                voice.pitch = (step == 3 ? .88f : step == 2 ? .99f : 1.1f) + Random.Range(-.025f, .025f);
                // Skip the silence at the beginning of the supplied punch.mp3, without editing it.
                voice.time = Mathf.Clamp(soundStart, 0, Mathf.Max(0, punchSound.length - .02f));
                voice.Play();
            }
        }

        private void Update()
        {
            if (Time.timeScale == 0)
            {
                if (voice != null && voice.isPlaying && !audioPaused) { voice.Pause(); audioPaused = true; }
                return;
            }
            if (audioPaused) { if (voice != null) voice.UnPause(); audioPaused = false; }
            if (!playing) return;
            float progress = (Time.time - started) / Mathf.Max(.04f, effectDuration);
            if (progress >= 1) { playing = false; effect.enabled = false; }
            else Render(progress);
        }

        private void Render(float progress)
        {
            effect.sprite = frames[firstFrame + Mathf.Min(3, (int)(progress * 4))];
            float fade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.64f, 1, progress));
            effect.color = new Color(1, 1, 1, .9f * fade);
            effect.transform.localScale = Vector3.one * (strength * Mathf.Lerp(.92f, 1.06f, progress));
        }

        private void Clear()
        {
            playing = audioPaused = false;
            if (effect != null) { effect.enabled = false; effect.color = Color.white; effect.transform.localScale = Vector3.one; effect.transform.localRotation = Quaternion.identity; }
            if (voice != null) voice.Stop();
        }
    }
}
