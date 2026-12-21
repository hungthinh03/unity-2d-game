using NordicPlatformer.Core;
using NordicPlatformer.Combat;
using NordicPlatformer.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.World.Midgard
{
    public sealed class MidgardRun : MonoBehaviour
    {
        public GameSession session;
        public Health health;
        public TMP_Text status;
        public Text result;
        public int coinTarget = 80;
        public float speedTarget = 130;
        public string levelTitle = "RỪNG MIDGARD";
        public float Elapsed { get; private set; }
        public int SecretMask { get; private set; }
        public int Secrets => (SecretMask & 1) + ((SecretMask >> 1) & 1) + ((SecretMask >> 2) & 1);
        public bool DreamCompleted { get; set; }
        public MidgardDreamTrial dream;
        private string notice;
        private float noticeUntil;
        public bool queueNotices;
        public bool worldTutorials;
        private readonly System.Collections.Generic.Queue<string> pendingNotices = new System.Collections.Generic.Queue<string>();
        public event System.Action SecretsChanged;
        public void Secret(int index, bool announce = true)
        {
            int clampedIndex = Mathf.Clamp(index, 0, 2);
            int bit = 1 << clampedIndex;
            if ((SecretMask & bit) != 0) return;
            SecretMask |= bit;
            CampaignRunTracker.Ensure(session)?.RecordSecret(clampedIndex);
            SecretsChanged?.Invoke();
            if (announce) Notify("Đã tìm thấy đồng xu bí mật " + Secrets + "/3");
        }
        public void Notify(string text)
        {
            if(string.IsNullOrWhiteSpace(text)) return;
            if(queueNotices)
            {
                // TriggerStay (e.g. dream entrance) must not extend or fill the queue each frame.
                if((notice==text && noticeUntil>Time.time) || pendingNotices.Contains(text)) return;
                if(noticeUntil>Time.time) { if(pendingNotices.Count<4) pendingNotices.Enqueue(text); return; }
                notice=text; noticeUntil=Time.time+4;
            }
            else { notice=text; noticeUntil=Time.unscaledTime+4; }
        }
        private void Update()
        {
            if (session == null) return;
            if (session.State == SessionState.Playing) Elapsed += Time.deltaTime;
            if(queueNotices && session.State == SessionState.Playing && Time.time>=noticeUntil && pendingNotices.Count>0)
            { notice=pendingNotices.Dequeue();noticeUntil=Time.time+4; }
            if (status != null && (session.State == SessionState.Completing || session.State == SessionState.Completed))
                ShowStatus(null);
            else if (status != null)
            {
                string message = null;
                if ((queueNotices ? Time.time : Time.unscaledTime) < noticeUntil)
                    message = notice;
                else if (dream != null && dream.Active)
                    message = $"MỘNG CẢNH · {Mathf.CeilToInt(dream.Remaining)} giây · {dream.Collected}/25 xu";
                ShowStatus(message);
            }
            if (session.State == SessionState.Completed && result != null)
                result.text = levelTitle + "\n" + Mark(session.CollectedCoins >= coinTarget) + " Xu đã nhặt: " + session.CollectedCoins + "/" + coinTarget +
                    "   " + Mark(Secrets == 3) + " Bí mật: " + Secrets + "/3\n" + Mark(Elapsed <= speedTarget) + " Thời gian: " +
                    Mathf.FloorToInt(Elapsed / 60) + ":" + Mathf.FloorToInt(Elapsed % 60).ToString("00") + " / "+Mathf.FloorToInt(speedTarget/60)+":"+Mathf.FloorToInt(speedTarget%60).ToString("00")+"\n" +
                    (dream == null ? "Đã đến cổng đích" : DreamCompleted ? "Đã hoàn thành Mộng Cảnh" : "Mộng Cảnh: chưa đủ 25 xu");
        }

        private void ShowStatus(string message)
        {
            if (status.rectTransform.parent is not RectTransform panel) return;
            bool visible = !string.IsNullOrEmpty(message);
            if (panel.gameObject.activeSelf != visible) panel.gameObject.SetActive(visible);
            if (!visible || status.text == message) return;

            status.text = message;
            const float horizontalPadding = 48;
            float width = Mathf.Clamp(Mathf.Ceil(status.GetPreferredValues(message).x) + horizontalPadding, 340, 980);
            float height = status.GetPreferredValues(message, width - horizontalPadding, 0).y + 20;
            panel.sizeDelta = new Vector2(width, Mathf.Max(58, Mathf.Ceil(height)));
        }
        private static string Mark(bool complete) => complete ? "✓" : "·";
    }
}
