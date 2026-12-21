using NordicPlatformer.Player;
using UnityEngine;
namespace NordicPlatformer.World.Midgard
{
    public sealed class MidgardSecretVeil : MonoBehaviour
    {
        public SpriteRenderer[] visuals;
        public PlayerMovement player;
        public Vector2 area = new Vector2(7, 5);
        private void Update()
        {
            if (player == null) return;
            Vector2 delta = player.transform.position - transform.position;
            float target = Mathf.Abs(delta.x) < area.x / 2 && Mathf.Abs(delta.y) < area.y / 2 ? .2f : 1;
            foreach (var sr in visuals) { Color c = sr.color; c.a = Mathf.MoveTowards(c.a, target, Time.deltaTime * 3); sr.color = c; }
        }
    }
}
