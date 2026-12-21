using NordicPlatformer.Combat;
using NordicPlatformer.Core;
using NordicPlatformer.Player;
using NordicPlatformer.World.Checkpoints;
using NordicPlatformer.World.Midgard;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    [DisallowMultipleComponent, RequireComponent(typeof(GameSession))]
    public sealed class WalkthroughAudio : MonoBehaviour
    {
        public PlayerMovement hero;
        public OpeningSkyLift lift;
        public Map1CavePassage caveEntrance;
        public MidgardInteractable[] springs;
        public Checkpoint[] checkpoints;
        public Transform[] gulls, flock;
        public Collider2D[] skiffs;
        public Collider2D[] woodDecks;
        public MastWheelMechanism mastWheel;

        public AudioClip shieldForm, shieldBreak, hurt, spring, ropeGrip, checkpoint;
        public AudioClip waves, gullCall, flockCall, cartRoll, liftDescent, goalRune, results;
        public AudioClip meadowWind, meadowBirds, villageBirds, skiffWater, brushFall, caveDrop;
        public AudioClip deckWaterA, deckWaterB;
        public AudioClip woodTreadLeft, woodTreadRight, wheelStrike, wheelTurning;

        private GameSession session;
        private Health health;
        private AudioSource eventsVoice, animal, surf, mechanism;
        private AudioSource wind, birds, hullWater;
        private AudioSource deckWater;
        private AudioSource footsteps, wheel;
        private float strideRemaining;
        private bool rightFoot;
        private float distanceToNextWash;
        private bool useSecondWash;
        private SessionState state;
        private bool onRope;
        private float nextCall;
        private float nextBirdCall;
        private bool awaitingCaveLanding;

        private void Awake()
        {
            session = GetComponent<GameSession>();
            health = hero.GetComponent<Health>();
            eventsVoice = Voice("Map1 actions", false);
            animal = Voice("Map1 wildlife", false);
            surf = Voice("Map1 surf", true);
            mechanism = Voice("Map1 machinery", true);
            wind = Voice("Map1 meadow wind", true);
            birds = Voice("Map1 field birds", false);
            hullWater = Voice("Map1 water against boats", true);
            deckWater = Voice("Map1 water under moving deck", false);
            footsteps = Voice("Map1 wooden treads", false);
            wheel = Voice("Map1 mast wheel", true);
        }

        private AudioSource Voice(string label, bool loop)
        {
            var node = new GameObject(label);
            node.transform.SetParent(transform, false);
            var source = node.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            return source;
        }

        private void OnEnable()
        {
            health.ShieldGranted += Form;
            if (mastWheel) mastWheel.PadActivated += StrikeWheel;
            health.ShieldBlocked += Block;
            health.Damaged += Hurt;
            health.Restored += ResetMotionSounds;
            caveEntrance.FallingThroughGrass += Rustle;
            caveEntrance.EnteredCave += EnterCave;
            foreach (var pad in springs) if (pad) pad.Activated += Bounce;
            foreach (var stone in checkpoints) stone.FirstActivated += CheckpointReached;
            session.Changed += ChangeState;
            state = session.State;
            nextCall = Time.time + 2.5f;
        }

        private void OnDisable()
        {
            health.ShieldGranted -= Form;
            if (mastWheel) mastWheel.PadActivated -= StrikeWheel;
            health.ShieldBlocked -= Block;
            health.Damaged -= Hurt;
            health.Restored -= ResetMotionSounds;
            caveEntrance.FallingThroughGrass -= Rustle;
            caveEntrance.EnteredCave -= EnterCave;
            awaitingCaveLanding = false;
            foreach (var pad in springs) if (pad) pad.Activated -= Bounce;
            foreach (var stone in checkpoints) if (stone) stone.FirstActivated -= CheckpointReached;
            session.Changed -= ChangeState;
            StopWorld();
            eventsVoice.Stop();
        }

        private void Form() => eventsVoice.PlayOneShot(shieldForm, .70f);
        private void Block() => eventsVoice.PlayOneShot(shieldBreak, .82f);
        private void Hurt() => eventsVoice.PlayOneShot(hurt, .64f);
        private void Bounce() => eventsVoice.PlayOneShot(spring, .65f);
        private void CheckpointReached() => eventsVoice.PlayOneShot(checkpoint, .65f);

        private void Rustle() => eventsVoice.PlayOneShot(brushFall, .48f);

        private void StrikeWheel()
        {
            if (state == SessionState.Playing && wheelStrike) eventsVoice.PlayOneShot(wheelStrike, .57f);
        }

        private void EnterCave()
        {
            awaitingCaveLanding = true;
            wind.Stop();
            birds.Stop();
            animal.Stop();
            surf.Stop();
            hullWater.Stop();
        }

        private void ResetMotionSounds()
        {
            StopTreadsAndWheel();
            deckWater.Stop();
            distanceToNextWash = .22f;
            mechanism.Stop();
            onRope = false;
            awaitingCaveLanding = false;
        }

        private void StopWorld()
        {
            StopTreadsAndWheel();
            deckWater.Stop();
            distanceToNextWash = .22f;
            mechanism.Stop();
            onRope = false;
            animal.Stop();
            surf.Stop();
            wind.Stop();
            birds.Stop();
            hullWater.Stop();
        }

        private void ChangeState()
        {
            if (state == session.State) return;
            state = session.State;
            if (state == SessionState.Playing) return;
            StopWorld();
            eventsVoice.Stop();
            if (state == SessionState.Completing) eventsVoice.PlayOneShot(goalRune, .72f);
            if (state == SessionState.Completed) eventsVoice.PlayOneShot(results, .68f);
        }

        private void LateUpdate()
        {
            if (state != SessionState.Playing || Time.deltaTime <= 0f) return;
            var position = hero.Body.position;
            bool cave = position.x >= caveEntrance.roomBounds.xMin && position.x <= caveEntrance.roomBounds.xMax;
            float seaGain = cave ? 0f : .18f * (1f - Mathf.InverseLerp(550f, 625f, position.x));
            // The village returns to the bay around the tower on stilts.
            if (!cave && position.x > 850f)
                seaGain = .13f * Mathf.Clamp01(1f - Mathf.Abs(position.x - 922f) / 60f);
            Loop(surf, waves, seaGain, .32f);
            UpdateOutdoorSounds(position, cave);
            UpdateDeckWater();
            UpdateWoodTreads();
            if (mastWheel && wheelTurning)
            {
                float speed = mastWheel.isActiveAndEnabled ? mastWheel.SpinFraction : 0f;
                float distance = Vector2.Distance(position, mastWheel.transform.position);
                float gain = .37f * speed * (1f - Mathf.InverseLerp(4f, 18f, distance));
                wheel.pitch = Mathf.Lerp(.76f, 1f, speed);
                Loop(wheel, wheelTurning, gain, 2f);
            }
            if (awaitingCaveLanding && (!cave || hero.Grounded))
            {
                awaitingCaveLanding = false;
                if (cave) eventsVoice.PlayOneShot(caveDrop, .61f);
            }

            bool cartMoving = hero.CartEngaged && Mathf.Abs(hero.CartSpeed) > .1f;
            bool ridingLift = lift.State == OpeningSkyLift.LiftState.Descending &&
                Vector2.Distance(position, lift.transform.position) < 14f;
            Loop(mechanism, cartMoving ? cartRoll : liftDescent, cartMoving ? .49f : ridingLift ? .43f : 0f, 4f);

            bool attached = hero.RopeAttached;
            if (attached && !onRope) eventsVoice.PlayOneShot(ropeGrip, .39f);
            onRope = attached;
            if (cave) { if (animal.isPlaying) animal.Stop(); }
            else if (Time.time >= nextCall) Wildlife(position);
        }

        private void StopTreadsAndWheel()
        {
            footsteps.Stop();
            wheel.Stop();
            strideRemaining = .28f;
        }

        private void UpdateWoodTreads()
        {
            var floor = hero.GroundCollider;
            var body = hero.GroundBody;
            bool onBoat = body && body.TryGetComponent<Map1Mover>(out var mover) && mover.ambientBobbing;
            if (!floor || Mathf.Abs(session.Input.Horizontal) < .05f ||
                (!onBoat && (woodDecks == null || System.Array.IndexOf(woodDecks, floor) < 0)))
            {
                strideRemaining = .28f;
                return;
            }

            float speed = Mathf.Abs(hero.Body.linearVelocity.x - (body ? body.linearVelocity.x : 0f));
            if (speed < .5f) { strideRemaining = .28f; return; }
            strideRemaining -= speed * Time.deltaTime;
            if (strideRemaining > 0f) return;
            float pace = Mathf.InverseLerp(.5f, hero.Config.moveSpeed, speed);
            strideRemaining = Mathf.Lerp(1.15f, 2.25f, pace);
            var tread = rightFoot ? woodTreadRight : woodTreadLeft;
            rightFoot = !rightFoot;
            if (tread)
            {
                footsteps.clip = tread;
                footsteps.volume = Mathf.Lerp(.22f, .40f, pace) * (onBoat ? .76f : 1f);
                footsteps.Play();
            }
        }

        private void UpdateDeckWater()
        {
            float speed = 0f;
            var support = hero.GroundBody;
            if (support && Mathf.Abs(session.Input.Horizontal) > .05f &&
                support.TryGetComponent<Map1Mover>(out var deck) && deck.ambientBobbing)
                speed = Mathf.Abs(hero.Body.linearVelocity.x - deck.Velocity.x);

            if (speed < .5f)
            {
                distanceToNextWash = .22f;
                deckWater.volume = Mathf.MoveTowards(deckWater.volume, 0f, 3f * Time.deltaTime);
                if (deckWater.volume == 0f && deckWater.isPlaying) deckWater.Stop();
                return;
            }

            float pace = Mathf.InverseLerp(.5f, hero.Config.moveSpeed, speed);
            deckWater.volume = Mathf.Lerp(.16f, .32f, pace);
            distanceToNextWash -= speed * Time.deltaTime;
            if (distanceToNextWash > 0f || deckWater.isPlaying) return;
            deckWater.clip = useSecondWash ? deckWaterB : deckWaterA;
            useSecondWash = !useSecondWash;
            deckWater.Play();
            distanceToNextWash = Mathf.Max(1.8f, speed * .62f);
        }

        private void UpdateOutdoorSounds(Vector2 position, bool cave)
        {
            float x = position.x;
            bool village = x >= 840f;
            // Grass starts at the log landing. The stilt tower briefly opens back onto the sea.
            float field = village ? Mathf.Clamp01((x - 840f) / 9f) *
                Mathf.InverseLerp(4f, 24f, Mathf.Abs(x - 922f)) : Mathf.InverseLerp(505f, 530f, x);
            if (cave) field = 0f;
            Loop(wind, meadowWind, .19f * field, .24f);

            if (field < .1f)
            {
                birds.volume = Mathf.MoveTowards(birds.volume, 0f, Time.deltaTime * .5f);
                if (birds.volume == 0f && birds.isPlaying) birds.Stop();
                nextBirdCall = Time.time + 1.3f;
            }
            else
            {
                birds.volume = .21f * field;
                if (Time.time >= nextBirdCall)
                {
                    birds.clip = village ? villageBirds : meadowBirds;
                    birds.panStereo = Random.Range(-.32f, .32f);
                    birds.Play();
                    nextBirdCall = Time.time + Random.Range(12f, 21f);
                }
            }

            float nearHull = 0f;
            if (!cave && skiffs != null)
                foreach (var deck in skiffs)
                    if (deck && deck.isActiveAndEnabled)
                        nearHull = Mathf.Max(nearHull, 1f - Mathf.InverseLerp(1f, 9f,
                            Vector2.Distance(position, deck.ClosestPoint(position))));
            Loop(hullWater, skiffWater, .19f * nearHull, .32f);
        }

        private static void Loop(AudioSource source, AudioClip clip, float target, float fadeSpeed)
        {
            if (target > 0f && (!source.isPlaying || source.clip != clip))
            {
                source.clip = clip;
                source.volume = 0f;
                source.Play();
            }
            source.volume = Mathf.MoveTowards(source.volume, target, fadeSpeed * Time.deltaTime);
            if (target == 0f && source.volume == 0f && source.isPlaying) source.Stop();
        }

        private void Wildlife(Vector2 position)
        {
            var nearest = Closest(flock, position, 12f);
            bool bleat = nearest != null;
            if (!bleat) nearest = Closest(gulls, position, 25f);
            nextCall = Time.time + (nearest ? Random.Range(7.5f, 13f) : 1f);
            if (!nearest) return;
            float dx = nearest.position.x - position.x;
            animal.panStereo = Mathf.Clamp(dx / 25f, -.65f, .65f);
            animal.PlayOneShot(bleat ? flockCall : gullCall, bleat ? .28f : .21f);
        }

        private static Transform Closest(Transform[] group, Vector2 point, float range)
        {
            Transform nearest = null;
            float best = range * range;
            foreach (var item in group)
            {
                if (!item || !item.gameObject.activeInHierarchy) continue;
                float distance = ((Vector2)item.position - point).sqrMagnitude;
                if (distance >= best) continue;
                nearest = item;
                best = distance;
            }
            return nearest;
        }
    }
}
