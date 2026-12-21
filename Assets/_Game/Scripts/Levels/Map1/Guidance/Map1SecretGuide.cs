using NordicPlatformer.World.Checkpoints;
using NordicPlatformer.World.Midgard;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    /// <summary>One safe-area hint at a time, once per run; revisiting a checkpoint does not spam it.</summary>
    public sealed class Map1SecretGuide : MonoBehaviour
    {
        public MidgardRun run;
        public RespawnController player;
        private int shown;
        private float nextHintAt;
        private void Start() => nextHintAt = Time.time + 4.5f;
        private void Update()
        {
            if(run == null || run.worldTutorials || player == null || run.session == null || run.session.State != NordicPlatformer.Core.SessionState.Playing || Time.time < nextHintAt) return;
            float x = player.transform.position.x;
            string hint = null; int bit = 0;
            if(x < 15 && (shown & 1) == 0) { bit = 1; hint = "Tìm 3 xu bí mật để mở cổng cuối làng."; }
            else if(x >= 114 && x <= 120 && (shown & 2) == 0 && (run.SecretMask & 1) == 0) { bit = 2; hint = "Tìm ánh xu trên gờ sáng trong hang."; }
            else if(x >= 264 && x <= 271 && (shown & 4) == 0 && (run.SecretMask & 2) == 0) { bit = 4; hint = "Đập nấm rồi bám dây lên tán cây tìm xu."; }
            else if(x >= 310 && x <= 318 && (shown & 8) == 0 && (run.SecretMask & 4) == 0) { bit = 8; hint = "Giữa chuỗi dây có gờ nghỉ và một xu bí mật."; }
            if(hint == null) return;
            shown |= bit; nextHintAt = Time.time + 7; run.Notify(hint);
        }
    }
}
