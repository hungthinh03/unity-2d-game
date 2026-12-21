using NordicPlatformer.Combat;
using UnityEngine;

namespace NordicPlatformer.Player
{
    [DisallowMultipleComponent, RequireComponent(typeof(Health))]
    public sealed class PlayerShieldFeedback : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer aura;

        private const float FormTime = .66f;
        private const float BreakTime = .28f;
        private static readonly int FieldId = Shader.PropertyToID("_Field");
        private enum Phase { Hidden, Forming, Held, Breaking }
        private Phase phase;
        private float elapsed;
        private Health health;
        private MaterialPropertyBlock properties;

        private void Awake()
        {
            health = GetComponent<Health>();
            properties = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            health.ShieldGranted += Form;
            health.ShieldBlocked += Break;
            health.Restored += Hide;
            SetPhase(health.Shielded ? Phase.Held : Phase.Hidden);
        }

        private void OnDisable()
        {
            health.ShieldGranted -= Form;
            health.ShieldBlocked -= Break;
            health.Restored -= Hide;
            Hide();
        }

        private void Form() => SetPhase(Phase.Forming);
        private void Break() => SetPhase(Phase.Breaking);
        private void Hide() => SetPhase(Phase.Hidden);

        private void SetPhase(Phase next)
        {
            phase = next;
            elapsed = 0f;
            aura.enabled = phase != Phase.Hidden;
            if (aura.enabled) Draw();
        }

        private void Update()
        {
            if (phase == Phase.Hidden || phase == Phase.Held || Time.deltaTime == 0f) return;
            elapsed += Time.deltaTime;
            if (phase == Phase.Forming && elapsed >= FormTime) SetPhase(Phase.Held);
            else if (phase == Phase.Breaking && elapsed >= BreakTime) Hide();
            else Draw();
        }

        private void Draw()
        {
            float rim = 1f, flash = 0f, fracture = 0f, crest = 0f;
            if (phase == Phase.Forming)
            {
                flash = 1f - Mathf.SmoothStep(0f, 1f, elapsed / .19f);
                float opening = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.04f, .31f, elapsed));
                rim = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.12f, .55f, elapsed));
                crest = opening * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.34f, FormTime, elapsed)));
            }
            else if (phase == Phase.Breaking)
            {
                fracture = Mathf.Clamp01(elapsed / BreakTime);
                flash = .35f * (1f - Mathf.SmoothStep(0f, 1f, fracture * 4f));
            }
            properties.SetVector(FieldId, new Vector4(rim, flash, fracture, crest));
            aura.SetPropertyBlock(properties);
        }
    }
}
