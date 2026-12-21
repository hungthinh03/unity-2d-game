using System.Collections;
using NordicPlatformer.Audio;
using NordicPlatformer.Core;
using NordicPlatformer.Progression;
using NordicPlatformer.World.Checkpoints;
using UnityEngine;

namespace NordicPlatformer.World
{
    public sealed class LevelGoal : MonoBehaviour
    {
        [SerializeField] private DragonGoalVfx activation;
        public bool requireSecrets;
        public MonoBehaviour[] completionConditions = new MonoBehaviour[0];
        private bool activating;
        public DragonGoalVfx Activation => activation;
        private void OnTriggerEnter2D(Collider2D other)
        {
            // Unity sends 2D trigger messages to disabled behaviours too.
            if (!isActiveAndEnabled) return;
            var session = other.GetComponentInParent<RespawnController>()?.Session;
            if (activating || session == null || session.State != SessionState.Playing) return;
            if(requireSecrets)
            {
                var run=FindFirstObjectByType<NordicPlatformer.World.Midgard.MidgardRun>();
                if(run==null||run.Secrets<3)
                {
                    run?.Notify("Cổng rune cần đủ 3 xu bí mật · đã tìm "+run.Secrets+"/3");
                    GetComponent<NordicPlatformer.World.Map1.Map1SecretReturn>()?.Offer(other.GetComponentInParent<RespawnController>());
                    return;
                }
            }
            foreach (var source in completionConditions)
            {
                var condition = source as ILevelCompletionCondition;
                if (condition == null || !condition.IsSatisfied)
                {
                    FindFirstObjectByType<NordicPlatformer.World.Midgard.MidgardRun>()?.Notify(condition?.Hint ?? "Cổng chưa nhận đủ tín hiệu.");
                    return;
                }
            }
            StartCoroutine(Finish(session));
        }

        private IEnumerator Finish(GameSession session)
        {
            if (!session.BeginCompletion(transform.position)) yield break;
            activating = true;

            // Dừng nhạc nền khi chạm vào cột rồng cuối và mở menu hoàn thành màn chơi
            var music = LobbyMusicPlayer.Instance;
            if (music != null)
            {
                music.StopForLevelCompletion();
            }

            // Zoom camera và căn góc nhìn vào điểm mốc (chia đôi màn hình: mốc bên trái, bảng kết quả bên phải)
            var cam = UnityEngine.Object.FindFirstObjectByType<NordicPlatformer.CameraSystem.CameraFollow2D>();
            if (cam != null)
            {
                float goalScale = Mathf.Max(1f, Mathf.Abs(transform.lossyScale.y));
                cam.FocusOnGoal(transform.position, 4f * goalScale, 1.2f);
            }

            // Ẩn bảng hiển thị tiến độ xu cổng nếu có để khung cảnh điểm mốc thông thoáng
            var gateReadout = GetComponentInChildren<NordicPlatformer.World.Map1.Map1GateProgress>();
            if (gateReadout != null)
            {
                gateReadout.gameObject.SetActive(false);
            }

            // Đặt nhân vật đứng bên cạnh điểm mốc, hướng mặt về phía bia đá / cột rồng
            var player = UnityEngine.Object.FindFirstObjectByType<NordicPlatformer.Player.PlayerMovement>();
            if (player != null)
            {
                var pose = player.transform.position;
                float poseX = transform.position.x - 1.8f;
                var filter = new ContactFilter2D { useLayerMask = true, layerMask = player.GroundMask, useTriggers = false };
                var hits = new RaycastHit2D[1];
                if (player.TryGetComponent<CapsuleCollider2D>(out var capsule) &&
                    Physics2D.Raycast(new Vector2(poseX, transform.position.y + 1f), Vector2.down, filter, hits, 4f) > 0)
                {
                    float feetToPivot = pose.y - capsule.bounds.min.y;
                    pose = new Vector3(poseX, hits[0].point.y + feetToPivot, pose.z);
                }
                var rb = player.Body;
                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                    rb.simulated = false;
                }
                player.transform.position = pose;
                var s = player.transform.localScale;
                if (s.x < 0) player.transform.localScale = new Vector3(-s.x, s.y, s.z);
                var anim = player.GetComponentInChildren<Animator>();
                if (anim != null)
                {
                    anim.SetInteger(Animator.StringToHash("Motion"), 0);
                    anim.Play("Idle", 0, 0f);
                    anim.Update(0f);
                }
            }

            if (activation != null && activation.Ready) activation.Begin(session.CompletionStartedAt.Value);

            // Use the same real-time clock as the result overlay while gameplay is frozen.
            double showPanelAt = session.CompletionStartedAt.Value + GameSession.CompletionPanelDelay;
            while (session != null && session.State == SessionState.Completing &&
                   Time.unscaledTimeAsDouble < showPanelAt)
                yield return null;
            if (session != null && session.State == SessionState.Completing)
            {
                var run = FindFirstObjectByType<NordicPlatformer.World.Midgard.MidgardRun>();
                var tracker = CampaignRunTracker.Ensure(session);
                tracker?.Commit(run != null ? Mathf.RoundToInt(run.Elapsed * 1000f) : Mathf.RoundToInt(tracker.ElapsedSeconds * 1000f),
                    session.CollectedCoins, run != null ? run.SecretMask : tracker.SecretsMask, run != null ? run.DreamCompleted : tracker.DreamCompleted);
                session.Complete();
            }
        }

        private void OnDisable() { StopAllCoroutines(); activating = false; }
    }
}
