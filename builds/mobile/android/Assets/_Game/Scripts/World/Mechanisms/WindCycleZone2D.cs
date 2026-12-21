using System.Collections.Generic;
using NordicPlatformer.World.Checkpoints;
using UnityEngine;

namespace NordicPlatformer.World.Mechanisms
{
    public enum WindPhase { Calm, Warning, Gust, Fade }

    public sealed class WindCycleZone2D : MonoBehaviour
    {
        internal static readonly List<WindCycleZone2D> ActiveZones = new List<WindCycleZone2D>();
        [SerializeField] private Collider2D zone;
        [SerializeField] private Vector2 direction = Vector2.right;
        [SerializeField, Range(0, 1.2f)] private float maxSpeed = 1.2f;
        [SerializeField] private Transform flag;
        [SerializeField] private Collider2D[] shelters = new Collider2D[0];
        [SerializeField] private RespawnController respawn;
        private RespawnController subscribed;
        private float elapsed;
        private Quaternion flagRest = Quaternion.identity;
        public WindPhase Phase => EvaluatePhase(elapsed);
        public float Strength => EvaluateStrength(elapsed);
        private void Awake() { flagRest = flag != null ? flag.localRotation : Quaternion.identity; }
        public static WindPhase EvaluatePhase(float seconds)
        {
            float t = Mathf.Repeat(seconds, 7f);
            return t < 3 ? WindPhase.Calm : t < 4 ? WindPhase.Warning : t < 6 ? WindPhase.Gust : WindPhase.Fade;
        }
        public static float EvaluateStrength(float seconds)
        {
            float t = Mathf.Repeat(seconds, 7f);
            if (t < 4) return 0;
            if (t < 6) return Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 4) / .25f));
            return 1f - Mathf.SmoothStep(0, 1, t - 6);
        }
        public void Configure(Collider2D volume, Vector2 forceDirection, float speed = 1.2f, Transform flagVisual = null, RespawnController controller = null)
        {
            Unbind(); zone = volume; direction = forceDirection.normalized; maxSpeed = Mathf.Clamp(speed, 0, 1.2f);
            flag = flagVisual; flagRest = flag != null ? flag.localRotation : Quaternion.identity; respawn = controller; Bind(); ResetPhase();
            if (zone != null) zone.isTrigger = true;
        }
        public void ConfigureShelters(Collider2D[] safeVolumes) => shelters = safeVolumes ?? new Collider2D[0];
        private void OnEnable() { if (!ActiveZones.Contains(this)) ActiveZones.Add(this); Bind(); }
        private void OnDisable() { ActiveZones.Remove(this); Unbind(); }
        private void Bind() { if (respawn != null && subscribed != respawn) { subscribed = respawn; subscribed.Respawned += ResetPhase; } }
        private void Unbind() { if (subscribed != null) subscribed.Respawned -= ResetPhase; subscribed = null; }
        public void ResetPhase() { elapsed = 0; if (flag != null) flag.localRotation = flagRest; }
        private void FixedUpdate()
        {
            if (respawn != null)
            {
                var input = respawn.GetComponent<NordicPlatformer.Input.PlayerInputReader>();
                if (input != null && !input.GameplayEnabled) return;
            }
            elapsed += Time.fixedDeltaTime;
            if (flag == null) return;
            bool reduced = PlayerPrefs.GetInt(NordicPlatformer.UI.WorldMapUI.MotionKey,0)==1;
            float angle = Phase == WindPhase.Warning ? 24 + (reduced ? 0 : 5 * Mathf.Sin(elapsed * 20)) : 55 * Strength;
            flag.localRotation = flagRest * Quaternion.Euler(0, 0, -Mathf.Sign(direction.x) * angle);
        }
        public float SampleHorizontal(Vector2 point)
        {
            if (zone == null || !zone.enabled || !zone.OverlapPoint(point)) return 0;
            foreach (var shelter in shelters)
                if (shelter != null && shelter.enabled && shelter.OverlapPoint(point)) return 0;
            return direction.x * maxSpeed * Strength;
        }
    }
}
