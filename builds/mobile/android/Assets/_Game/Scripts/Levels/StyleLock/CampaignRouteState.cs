using NordicPlatformer.World;
using NordicPlatformer.World.Mechanisms;
using UnityEngine;

namespace NordicPlatformer.Levels.StyleLock
{
    /// <summary>Explicit per-scene completion wiring. Secret coins remain optional in stages 2–5.</summary>
    public sealed class CampaignRouteState : MonoBehaviour, ILevelCompletionCondition
    {
        public string stageId;
        public WaterValveBridge2D waterBridge;
        public CounterweightLatch2D counterweight;
        public AndSealGate2D sealGate;
        public SummitGuardian2D guardian;
        public bool IsSatisfied => stageId == "L02" ? waterBridge != null && waterBridge.IsDocked && counterweight != null && counterweight.IsLatched :
            stageId == "L03" ? sealGate != null && sealGate.IsOpen :
            stageId == "L04" ? true :
            stageId == "L05" && sealGate != null && sealGate.IsOpen && guardian != null && guardian.IsDefeated;
        public string Hint => waterBridge != null && !waterBridge.IsDocked ? "Vặn van nước để nối cầu qua thác." :
            counterweight != null && !counterweight.IsLatched ? "Đẩy xe lên tấm ép đối trọng." :
            sealGate != null && !sealGate.IsOpen ? "Đánh thức cả ấn Mặt Trời và Mặt Trăng." :
            guardian != null && !guardian.IsDefeated ? "Đánh bại Hộ vệ Đỉnh Ấn Cổ." : "Đường tới cổng rune đã mở.";
    }

}
