using System.Collections.Generic;
using NordicPlatformer.Combat;
using NordicPlatformer.Enemies;
using NordicPlatformer.Input;
using NordicPlatformer.Player;
using NordicPlatformer.World.Midgard;
using UnityEngine;
namespace NordicPlatformer.World.Map1
{
    public sealed class Map1Hint : MonoBehaviour
    {
        public MidgardRun run;
        [TextArea] public string message;
        public enum Lesson { Legacy, Jump, Bounce, WallJump, Attack, MovePast, Rope }
        public Lesson lesson;
        public Transform anchor;
        public Vector2 anchorOffset = Vector2.up;
        public float finishX;
        public MidgardInteractable bounce;
        public bool requireStrongBounce;
        public MidgardRailCart cart;
        public EnemyHealth enemy;
        public MidgardRope[] ropes = System.Array.Empty<MidgardRope>();

        private readonly HashSet<Collider2D> visitors = new();
        private PlayerMovement player;
        private PlayerAttack attack;
        private bool finished;
        private bool bouncedNormally;
        private int enemyHealth;
        private bool climbed;
        private MidgardRope jumpedFrom;

        public bool IsShowing => !finished && visitors.Count > 0 && player != null;

        private void OnEnable()
        {
            if (lesson == Lesson.Bounce && bounce != null) bounce.Activated += Bounced;
            if (lesson == Lesson.Rope && ropes != null)
                foreach (var rope in ropes)
                    if (rope != null) rope.DirectionalJump += RopeJumped;
        }

        private void OnDisable()
        {
            if (bounce != null) bounce.Activated -= Bounced;
            if (ropes != null)
                foreach (var rope in ropes)
                    if (rope != null) rope.DirectionalJump -= RopeJumped;
            Unbind();
            visitors.Clear();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (finished) return;
            var visitor = other.GetComponentInParent<PlayerMovement>();
            if (visitor == null) return;
            if (lesson == Lesson.Legacy)
            {
                if (run != null && !run.worldTutorials) run.Notify(message);
                finished = true;
                return;
            }
            if (!visitors.Add(other) || player != null) return;
            player = visitor;
            player.Jumped += Jumped;
            if (lesson == Lesson.Attack)
            {
                attack = player.GetComponent<PlayerAttack>();
                if (enemy != null) enemyHealth = enemy.Current;
                if (attack != null) attack.AttackImpact += AttackLanded;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!visitors.Remove(other) || visitors.Count != 0) return;
            Unbind();
            jumpedFrom = null;
        }

        private void Unbind()
        {
            if (player != null) player.Jumped -= Jumped;
            if (attack != null) attack.AttackImpact -= AttackLanded;
            player = null;
            attack = null;
        }

        private void Jumped()
        {
            if (lesson == Lesson.Jump || (lesson == Lesson.WallJump && player.WallJumping)) Complete();
        }

        private void Bounced()
        {
            if (!IsShowing) return;
            if (bounce.LastBounceWasSuper) Complete();
            else bouncedNormally = true;
        }

        private void AttackLanded()
        {
            if (enemy == null || enemy.Current < enemyHealth) Complete();
        }

        private void RopeJumped(MidgardRope rope)
        {
            if (IsShowing) jumpedFrom = rope;
        }

        private void Complete()
        {
            finished = true;
            Unbind();
            visitors.Clear();
        }

        public bool TryGetPrompt(PlayerInputReader input, out Vector3 point, out string caption,
            out string firstKey, out string secondKey)
        {
            point = (anchor != null ? anchor.position : transform.position) + (Vector3)anchorOffset;
            caption = message;
            firstKey = secondKey = string.Empty;
            if (!IsShowing) return false;

            switch (lesson)
            {
                case Lesson.Jump:
                case Lesson.WallJump:
                    firstKey = input.Keycap("Jump");
                    break;
                case Lesson.Attack:
                    firstKey = input.Keycap("Attack");
                    break;
                case Lesson.MovePast:
                    if (player.transform.position.x >= finishX)
                    {
                        Complete();
                        return false;
                    }
                    firstKey = input.Keycap("Move");
                    break;
                case Lesson.Bounce:
                    if (cart != null && !cart.Activated) return false;
                    bool strong = requireStrongBounce || bouncedNormally;
                    if (strong && player.Diving) return false;
                    caption = strong ? message : "Nhảy lên trống";
                    firstKey = input.Keycap(strong ? "Dive" : "Jump");
                    if (strong && player.Grounded)
                    {
                        secondKey = firstKey;
                        firstKey = input.Keycap("Jump");
                    }
                    break;
                case Lesson.Rope:
                    return TryGetRopePrompt(input, out point, out caption, out firstKey, out secondKey);
            }
            return firstKey.Length > 0;
        }

        private bool TryGetRopePrompt(PlayerInputReader input, out Vector3 point, out string caption,
            out string firstKey, out string secondKey)
        {
            MidgardRope active = null;
            MidgardRope nearest = null;
            float distance = float.PositiveInfinity;
            foreach (var rope in ropes)
            {
                if (rope == null || !rope.isActiveAndEnabled) continue;
                if (rope.Attached) active = rope;
                float gap = (rope.Hand - (Vector2)player.transform.position).sqrMagnitude;
                if (gap >= distance) continue;
                distance = gap;
                nearest = rope;
            }
            var target = active != null ? active : nearest;
            point = target != null ? (Vector3)target.Hand + Vector3.up * .55f : transform.position;
            caption = firstKey = secondKey = string.Empty;
            if (target == null || (active == null && distance > 3.2f * 3.2f)) return false;
            if (active != null && jumpedFrom != null && active != jumpedFrom)
            {
                Complete();
                return false;
            }
            if (active == null)
            {
                if (jumpedFrom != null && !player.Grounded) return false;
                jumpedFrom = null;
                caption = "Bám dây";
                firstKey = input.Keycap("Grab");
            }
            else
            {
                climbed |= Mathf.Abs(player.RopeClimbSpeed) > .1f;
                if (climbed && ropes.Length == 1)
                {
                    Complete();
                    return false;
                }
                caption = climbed ? "+ hướng: Chuyển dây" : "Leo dây";
                firstKey = climbed ? input.Keycap("Jump") : input.Keycap("Climb", arrows: true);
                if (!climbed && !input.UsingGamepad) secondKey = input.Keycap("Climb", negative: true, arrows: true);
            }
            return firstKey.Length > 0;
        }
    }
}
