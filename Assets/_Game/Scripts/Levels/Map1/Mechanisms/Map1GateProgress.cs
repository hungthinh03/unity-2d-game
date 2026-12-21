using NordicPlatformer.World.Midgard;
using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    /// <summary>Three fixed sockets identify the required secrets without creating extra pickups.</summary>
    public sealed class Map1GateProgress : MonoBehaviour
    {
        public MidgardRun run;
        public SpriteRenderer[] sockets;
        public TextMesh caption;
        private int previousMask = -1;
        public int DisplayedMask => previousMask;

        private void Awake()
        {
            // Bỏ hoàn toàn phần hiển thị cổng đã mở / 3 vòng xu theo yêu cầu giao diện
            for (int i = 0; i < transform.childCount; i++)
            {
                transform.GetChild(i).gameObject.SetActive(false);
            }
            gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (run == null || previousMask == run.SecretMask) return;
            previousMask = run.SecretMask;
            for (int i = 0; i < sockets.Length; i++)
                if (sockets[i] != null) sockets[i].color = (previousMask & (1 << i)) != 0
                    ? new Color(1, .86f, .43f) : new Color(.24f, .34f, .36f, .85f);
            if (caption != null) caption.text = run.Secrets == 3 ? "CỔNG ĐÃ MỞ · TIẾN LÊN" : "CỔNG LÀNG · " + run.Secrets + "/3 XU BÍ MẬT";
        }
    }
}
