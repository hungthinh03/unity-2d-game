using NordicPlatformer.Player;
using NordicPlatformer.World.Checkpoints;
using NordicPlatformer.World.Platforms;
using UnityEngine;

namespace NordicPlatformer.World.Midgard
{
    public sealed class MidgardDreamTrial : MonoBehaviour
    {
        public GameObject pocket;
        public MidgardRun run;
        public Vector2 entry = new Vector2(120, 30), returnPoint = new Vector2(135, 24);
        public bool Active { get; private set; }
        public float Remaining { get; private set; }
        public int Collected { get; private set; }
        private PlayerMovement player;
        private Vector2 checkpoint;
        private Color cameraColor;
        private float cooldown;
        public void Collect() { if (Active) Collected = Mathf.Min(25, Collected + 1); }
        public void Enter(PlayerMovement visitor)
        {
            if (Active || Time.time < cooldown) return;
            player = visitor; checkpoint = player.GetComponent<RespawnController>().RespawnPoint;
            Active = true; Collected = 0; Remaining = 25; pocket.SetActive(true);
            foreach (var tile in pocket.GetComponentsInChildren<FallingPlatform2D>(true)) tile.ResetPlatform();
            foreach (var pickup in pocket.GetComponentsInChildren<MidgardInteractable>(true)) if (pickup.kind == MidgardObject.DreamCoin) pickup.ResetPickup();
            foreach(var pickup in pocket.GetComponentsInChildren<NordicPlatformer.Items.CoinPickup>(true))if(pickup.Dream==this)pickup.ResetPickup();
            player.GetComponent<RespawnController>().Respawned += Failed;
            if (Camera.main != null) { cameraColor = Camera.main.backgroundColor; Camera.main.backgroundColor = new Color(.20f, .07f, .33f); }
            Teleport(entry);
        }
        private void Update()
        {
            if (!Active) return;
            Remaining -= Time.deltaTime;
            if (Remaining <= 0 || player.Body.position.y < 26) Return(false);
        }
        private void Failed() => Return(false);
        public void Return(bool reachedExit)
        {
            if (!Active) return;
            bool complete = reachedExit && Collected == 25;
            Active = false; cooldown = Time.time + 2;
            player.GetComponent<RespawnController>().Respawned -= Failed;
            player.GetComponent<RespawnController>().SetCheckpoint(checkpoint);
            if (complete) { if (!run.DreamCompleted) run.session.AddCoin(25); run.DreamCompleted = true; }
            run.Notify(complete ? "Mộng Cảnh hoàn thành · +25 xu" : "Đã tỉnh giấc · có thể thử lại để lấy đủ 25 xu");
            pocket.SetActive(false); if (Camera.main != null) Camera.main.backgroundColor = cameraColor;
            Teleport(returnPoint);
        }
        private void Teleport(Vector2 point)
        {
            player.ResetMotion(); player.Body.position = point; player.transform.position = point;
            Physics2D.SyncTransforms(); player.GetComponent<RespawnController>().FollowCamera?.Snap();
        }
        private void OnDisable() { if (player != null) player.GetComponent<RespawnController>().Respawned -= Failed; }
    }
}
