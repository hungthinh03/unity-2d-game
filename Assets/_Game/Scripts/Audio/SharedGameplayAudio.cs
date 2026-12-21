using NordicPlatformer.Combat;
using NordicPlatformer.Core;
using NordicPlatformer.Player;
using NordicPlatformer.World.Checkpoints;
using NordicPlatformer.World.Midgard;
using UnityEngine;

namespace NordicPlatformer.Audio
{
    /// <summary>Plays shared gameplay feedback SFX (damage, shield, checkpoints, springs, goal, results) across campaign stages.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(GameSession))]
    public sealed class SharedGameplayAudio : MonoBehaviour
    {
        private const string PrefMuted = "Nordic_Audio_Muted";

        [Header("Scene References")]
        [SerializeField] private PlayerMovement hero;
        [SerializeField] private Checkpoint[] checkpoints = new Checkpoint[0];
        [SerializeField] private MidgardInteractable[] springs = new MidgardInteractable[0];

        [Header("Shared Feedback Clips")]
        [SerializeField] private AudioClip shieldForm;
        [SerializeField] private AudioClip shieldBreak;
        [SerializeField] private AudioClip hurt;
        [SerializeField] private AudioClip spring;
        [SerializeField] private AudioClip ropeGrip;
        [SerializeField] private AudioClip checkpoint;
        [SerializeField] private AudioClip goalRune;
        [SerializeField] private AudioClip results;

        private GameSession session;
        private Health health;
        private AudioSource eventsVoice;
        private SessionState state;
        private bool onRope;

        public PlayerMovement Hero { get => hero; set => hero = value; }
        public Checkpoint[] Checkpoints { get => checkpoints; set => checkpoints = value; }
        public MidgardInteractable[] Springs { get => springs; set => springs = value; }
        public AudioClip ShieldFormClip => shieldForm;
        public AudioClip ShieldBreakClip => shieldBreak;
        public AudioClip HurtClip => hurt;
        public AudioClip SpringClip => spring;
        public AudioClip RopeGripClip => ropeGrip;
        public AudioClip CheckpointClip => checkpoint;
        public AudioClip GoalRuneClip => goalRune;
        public AudioClip ResultsClip => results;

        public void ConfigureClips(
            AudioClip shieldFormClip,
            AudioClip shieldBreakClip,
            AudioClip hurtClip,
            AudioClip springClip,
            AudioClip ropeGripClip,
            AudioClip checkpointClip,
            AudioClip goalRuneClip,
            AudioClip resultsClip)
        {
            shieldForm = shieldFormClip;
            shieldBreak = shieldBreakClip;
            hurt = hurtClip;
            spring = springClip;
            ropeGrip = ropeGripClip;
            checkpoint = checkpointClip;
            goalRune = goalRuneClip;
            results = resultsClip;
        }

        private void Awake()
        {
            session = GetComponent<GameSession>();
            if (hero == null) hero = FindAnyObjectByType<PlayerMovement>();
            if (hero != null) health = hero.GetComponent<Health>();

            var voiceNode = new GameObject("Shared Gameplay Actions");
            voiceNode.transform.SetParent(transform, false);
            eventsVoice = voiceNode.AddComponent<AudioSource>();
            eventsVoice.playOnAwake = false;
            eventsVoice.loop = false;
            eventsVoice.spatialBlend = 0f;
            eventsVoice.ignoreListenerPause = true;
        }

        private void OnEnable()
        {
            if (health == null && hero != null) health = hero.GetComponent<Health>();
            if (health != null)
            {
                health.ShieldGranted += OnShieldForm;
                health.ShieldBlocked += OnShieldBreak;
                health.Damaged += OnHurt;
            }
            if (springs != null)
                foreach (var pad in springs)
                    if (pad != null) pad.Activated += OnSpring;
            if (checkpoints != null)
                foreach (var stone in checkpoints)
                    if (stone != null) stone.FirstActivated += OnCheckpoint;
            if (session != null)
            {
                session.Changed += OnSessionChanged;
                state = session.State;
            }
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.ShieldGranted -= OnShieldForm;
                health.ShieldBlocked -= OnShieldBreak;
                health.Damaged -= OnHurt;
            }
            if (springs != null)
                foreach (var pad in springs)
                    if (pad != null) pad.Activated -= OnSpring;
            if (checkpoints != null)
                foreach (var stone in checkpoints)
                    if (stone != null) stone.FirstActivated -= OnCheckpoint;
            if (session != null)
                session.Changed -= OnSessionChanged;
            if (eventsVoice != null)
                eventsVoice.Stop();
            onRope = false;
        }

        private void LateUpdate()
        {
            if (state != SessionState.Playing || Time.deltaTime <= 0f || hero == null) return;
            bool attached = hero.RopeAttached;
            if (attached && !onRope) PlayOneShot(ropeGrip, .39f);
            onRope = attached;
        }

        private void OnShieldForm() => PlayOneShot(shieldForm, .70f);
        private void OnShieldBreak() => PlayOneShot(shieldBreak, .82f);
        private void OnHurt() => PlayOneShot(hurt, .64f);
        private void OnSpring() => PlayOneShot(spring, .65f);
        private void OnCheckpoint() => PlayOneShot(checkpoint, .65f);

        private void OnSessionChanged()
        {
            if (session == null || state == session.State) return;
            state = session.State;
            if (state == SessionState.Playing) return;
            onRope = false;
            if (eventsVoice != null) eventsVoice.Stop();
            if (state == SessionState.Completing) PlayOneShot(goalRune, .72f);
            else if (state == SessionState.Completed) PlayOneShot(results, .68f);
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (clip == null || eventsVoice == null || PlayerPrefs.GetInt(PrefMuted, 0) == 1) return;
            eventsVoice.PlayOneShot(clip, volume);
        }
    }
}
