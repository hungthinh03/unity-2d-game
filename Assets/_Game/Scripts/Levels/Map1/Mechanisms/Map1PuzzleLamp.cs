using NordicPlatformer.World.Mechanisms;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class Map1PuzzleLamp : MonoBehaviour
    {
        [SerializeField] private PuzzleStateRegistry registry;
        [SerializeField] private string stateId;
        [SerializeField] private Sprite idle;
        [SerializeField] private Sprite lit;
        private SpriteRenderer lamp;

        public void Configure(PuzzleStateRegistry state, string id, Sprite off, Sprite on)
        {
            registry = state;
            stateId = id;
            idle = off;
            lit = on;
            GetComponent<SpriteRenderer>().sprite = off;
        }

        private void OnEnable()
        {
            lamp = GetComponent<SpriteRenderer>();
            if (!registry) return;
            registry.StateChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (registry) registry.StateChanged -= Refresh;
        }

        private void Refresh()
        {
            lamp.sprite = registry.IsSolved(stateId) ? lit : idle;
            lamp.color = Color.white;
        }
    }
}
