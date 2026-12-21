using NordicPlatformer.Combat;
using NordicPlatformer.Player;
using NordicPlatformer.World.Checkpoints;
using UnityEngine;

namespace NordicPlatformer.Levels.StyleLock
{
    /// <summary>Playable E06 blockout. Its art is explicitly a reused stone-tinted prototype.</summary>
    public sealed class SummitGuardian2D : MonoBehaviour, IMeleeTarget
    {
        public PlayerMovement player;
        public RespawnController respawn;
        public SpriteRenderer visual, rune;
        public Collider2D leftDoor, rightDoor;
        public float arenaLeft = 412, arenaRight = 446, floor = 4;
        public int maximumHealth = 12;
        public bool IsDefeated { get; private set; }
        public int Health { get; private set; }
        public int Phase => Health > 8 ? 1 : Health > 4 ? 2 : 3;
        public bool Vulnerable => active && state == State.Recover;
        private enum State { Sleep, Windup, Impact, SecondWindup, Recover }
        private State state;
        private float clock, face = -1;
        private bool active, hit, firstHit, damagedThisOpening;
        private Color rest;
        private readonly Vector2[] waves = new Vector2[8];
        private readonly float[] waveLives = new float[8];
        private readonly SpriteRenderer[] waveVisuals = new SpriteRenderer[8];
        private void Awake()
        {
            rest = visual != null ? visual.color : Color.white;
            for (int i = 0; i < waves.Length; i++)
            {
                var go = new GameObject("TelegraphedGroundWave_" + i); go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = rune != null ? rune.sprite : visual != null ? visual.sprite : null;
                sr.sortingLayerName = "Actors"; sr.sortingOrder = 12; sr.color = new Color(1, .55f, .18f, .85f); sr.enabled = false;
                waveVisuals[i] = sr;
            }
            ResetEncounter();
        }
        private void OnEnable() { if (respawn != null) respawn.Respawned += ResetEncounter; }
        private void OnDisable() { if (respawn != null) respawn.Respawned -= ResetEncounter; }
        public void ResetEncounter()
        {
            Health = maximumHealth; IsDefeated = active = hit = false; state = State.Sleep; clock = 0;
            if (leftDoor != null) leftDoor.enabled = false;
            if (rightDoor != null) rightDoor.enabled = false;
            for (int i = 0; i < waveLives.Length; i++) { waveLives[i] = 0; if (waveVisuals[i] != null) waveVisuals[i].enabled = false; }
            if (visual != null) { visual.enabled = true; visual.color = rest; }
            if (rune != null) rune.color = new Color(.2f, .7f, .7f);
        }
        private void Update()
        {
            if (player == null || IsDefeated || Time.timeScale <= 0 || !player.enabled) return;
            if (!active)
            {
                // Door closes only after the whole hero has entered the safe floor, never on a threshold.
                if (player.transform.position.x < arenaLeft + 1.8f || player.transform.position.x > arenaRight - 1) return;
                active = true; if (leftDoor != null) leftDoor.enabled = true; if (rightDoor != null) rightDoor.enabled = true;
                Enter(State.Windup);
            }
            clock += Time.deltaTime;
            UpdateWaves();
            if (state == State.Windup || state == State.SecondWindup)
            {
                float duration = state == State.SecondWindup ? .65f : Phase == 1 ? 1.05f : .9f;
                if (visual != null) visual.color = Color.Lerp(rest, new Color(1, .42f, .16f), clock / duration);
                if (clock >= duration) { firstHit = state == State.Windup; Enter(State.Impact); }
            }
            else if (state == State.Impact)
            {
                if (!hit)
                {
                    hit = true;
                    Vector2 delta = player.transform.position - transform.position;
                    if (delta.x * face >= -.3f && Mathf.Abs(delta.x) < 3.4f && player.transform.position.y < floor + 2.1f)
                        player.GetComponent<Health>()?.Damage(1);
                    if (Phase >= 2) { SpawnWave(-1); SpawnWave(1); }
                }
                if (clock >= .22f) Enter(Phase == 3 && firstHit ? State.SecondWindup : State.Recover);
            }
            else if (state == State.Recover && clock >= (Phase == 1 ? 2.25f : 1.8f)) Enter(State.Windup);
            if (rune != null) rune.color = Vulnerable ? new Color(.45f, 1, .93f) : new Color(.25f, .42f, .45f);
        }
        private void Enter(State next)
        {
            state = next; clock = 0; hit = false;
            if (next == State.Windup || next == State.SecondWindup)
                face = player.transform.position.x < transform.position.x ? -1 : 1;
            if (next == State.Recover) { damagedThisOpening = false; if (visual != null) visual.color = rest; }
        }
        public void Hit(int damage)
        {
            if (!Vulnerable || damagedThisOpening || damage <= 0 || Time.timeScale <= 0) return;
            damagedThisOpening = true; Health = Mathf.Max(0, Health - Mathf.Min(2, damage));
            if (Health > 0) return;
            IsDefeated = true; active = false;
            if (leftDoor != null) leftDoor.enabled = false; if (rightDoor != null) rightDoor.enabled = false;
            for (int i = 0; i < waveLives.Length; i++) { waveLives[i] = 0; waveVisuals[i].enabled = false; }
            if (visual != null) visual.color = new Color(.5f, .62f, .6f, .45f);
            if (rune != null) rune.color = new Color(1, .85f, .42f);
        }
        private void SpawnWave(float direction)
        {
            for (int i = 0; i < waveLives.Length; i++)
            {
                if (waveLives[i] > 0) continue;
                waves[i] = new Vector2(transform.position.x + direction, direction); waveLives[i] = 4;
                var sr = waveVisuals[i]; sr.enabled = true; sr.transform.localScale = new Vector3(.5f, .5f, 1); return;
            }
        }
        private void UpdateWaves()
        {
            for (int i = 0; i < waveLives.Length; i++)
            {
                if (waveLives[i] <= 0) continue;
                waves[i].x += waves[i].y * 5 * Time.deltaTime; waveLives[i] -= Time.deltaTime;
                waveVisuals[i].transform.position = new Vector3(waves[i].x, floor + .35f, 0);
                if (waves[i].x < arenaLeft || waves[i].x > arenaRight || waveLives[i] <= 0)
                { waveLives[i] = 0; waveVisuals[i].enabled = false; continue; }
                if (Mathf.Abs(player.transform.position.x - waves[i].x) < .6f && player.transform.position.y < floor + 1.45f)
                { player.GetComponent<Health>()?.Damage(1); waveLives[i] = 0; waveVisuals[i].enabled = false; }
            }
        }
    }
}
