using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.Progression
{
    /// <summary>Displays saved clears on the five-stage selection screen.</summary>
    public sealed class CampaignProgressView : MonoBehaviour
    {
        private void OnEnable() { CampaignProgress.Changed += Refresh; Refresh(); }
        private void OnDisable() => CampaignProgress.Changed -= Refresh;
        private void Start() => Refresh();

        public void Refresh()
        {
            var summary = transform.Find("Subtitle")?.GetComponent<Text>();
            if (summary != null) summary.text = $"Đã hoàn thành {CampaignProgress.CompletedCount}/5 ải — có thể chơi lại mọi màn";

            for (int stage = 1; stage <= StageCatalog.Count; stage++)
            {
                var label = transform.Find("Level" + stage + "/Label")?.GetComponent<Text>();
                if (label == null) continue;
                string title = $"ẢI {stage}  •  {StageCatalog.Get(stage).Name.ToUpperInvariant()}";
                label.text = CampaignProgress.IsCompleted(stage) ? title + "  [ĐÃ QUA]" : title;
            }
        }
    }
}
