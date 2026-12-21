using UnityEngine;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Tính toán 4 dây rối có dao động lò xo nhẹ từ đầu ngón tay trên webcam xuống các khớp Woody (Đầu, 2 Tay, Chân),
    /// đồng bộ cả 4 LineRenderer trong thế giới 2D lẫn lớp vẽ dây xuyên khung UI.
    /// </summary>
    public sealed class PuppetStringRenderer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ARWoodyPuppetController woody;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private RectTransform webcamFeedRect;
        [SerializeField] private RectTransform uiOverlayRect;
        [SerializeField] private UIPuppetStringGraphic uiStringGraphic;
        [SerializeField] private CompositeGestureSource gestureComponent;

        [Header("String Physics & Visuals")]
        [SerializeField] private Color iceCordColor = new Color(0.84f, 0.94f, 1f, 0.78f);
        [SerializeField] private Color ropeCordColor = new Color(0.95f, 0.85f, 0.65f, 0.72f);
        [SerializeField] private float lineWidthWorld = 0.03f;
        [SerializeField] private float cordWidthPx = 2.0f;

        private IGestureSource gestureSource;
        private readonly LineRenderer[] worldStrings = new LineRenderer[4];
        private readonly UIPuppetStringGraphic.Cord[] uiCords = new UIPuppetStringGraphic.Cord[4];
        private readonly Vector2[] topSmoothPoints = new Vector2[4];
        private float swayVelocity;
        private float swayOffset;
        private float prevWoodyY;

        public void Configure(
            ARWoodyPuppetController puppet,
            Camera gameplayCamera,
            RectTransform webcamRect,
            RectTransform stringCanvasRect,
            UIPuppetStringGraphic overlayGraphic,
            CompositeGestureSource gestures)
        {
            woody = puppet;
            worldCamera = gameplayCamera;
            webcamFeedRect = webcamRect;
            uiOverlayRect = stringCanvasRect;
            uiStringGraphic = overlayGraphic;
            gestureComponent = gestures;
            gestureSource = gestures;
        }

        private void Awake()
        {
            if (gestureSource == null) gestureSource = gestureComponent;
            EnsureWorldLineRenderers();
        }

        private void LateUpdate()
        {
            if (woody == null || worldCamera == null || uiOverlayRect == null) return;

            float dt = Time.deltaTime;
            float woodyY = woody.transform.position.y;
            float dy = dt > 0.0001f ? (woodyY - prevWoodyY) / dt : 0f;
            prevWoodyY = woodyY;

            // Spring oscillation reacting to vertical jump motion + breeze
            float breeze = Mathf.Sin(Time.time * 2.8f) * 10f;
            float targetSway = Mathf.Clamp(-dy * 2.2f + breeze, -42f, 42f);
            swayOffset = Mathf.SmoothDamp(swayOffset, targetSway, ref swayVelocity, 0.14f);

            Transform[] puppetJoints =
            {
                woody.HeadAnchor,
                woody.LegsAnchor,
                woody.FrontArmAnchor,
                woody.BackArmAnchor
            };

            // Finger landmarks: Left Index Tip (8 -> Head), Left Middle Tip (12 -> Legs),
            // Right Index Tip (8 -> FrontArm), Right Ring/Pinky Tip (20 -> BackArm)
            (ARHandSide side, int lm, Vector2 fallbackNorm)[] handBindings =
            {
                (ARHandSide.Left, 8, new Vector2(0.32f, 0.56f)),
                (ARHandSide.Left, 12, new Vector2(0.24f, 0.44f)),
                (ARHandSide.Right, 8, new Vector2(0.68f, 0.56f)),
                (ARHandSide.Right, 20, new Vector2(0.76f, 0.46f))
            };

            for (int i = 0; i < 4; i++)
            {
                Vector2 topLocal = ComputeTopLocalPoint(i, handBindings[i].side, handBindings[i].lm, handBindings[i].fallbackNorm, dt);
                Vector3 worldEnd = puppetJoints[i] != null ? puppetJoints[i].position : woody.transform.position;
                Vector2 botLocal = WorldToOverlayLocal(worldEnd);

                Color c = (i % 2 == 0) ? iceCordColor : ropeCordColor;
                float phaseSign = (i % 2 == 0) ? 1f : -0.8f;

                uiCords[i] = new UIPuppetStringGraphic.Cord
                {
                    startLocal = topLocal,
                    endLocal = botLocal,
                    sag = swayOffset * phaseSign + Mathf.Sin(Time.time * 3.5f + i) * 6f,
                    width = cordWidthPx,
                    cordColor = c
                };

                // Also update the 4 world-space LineRenderers inside gameplay frame
                var lr = worldStrings[i];
                if (lr != null)
                {
                    Vector3 topWorld = worldCamera.ScreenToWorldPoint(
                        new Vector3(OverlayLocalToScreen(topLocal).x, OverlayLocalToScreen(topLocal).y, Mathf.Abs(worldCamera.transform.position.z)));
                    topWorld.z = 0f;
                    Vector3 botWorld = new Vector3(worldEnd.x, worldEnd.y, 0f);
                    Vector3 midWorld = (topWorld + botWorld) * 0.5f + new Vector3(swayOffset * 0.01f * phaseSign, 0f, 0f);

                    for (int p = 0; p < lr.positionCount; p++)
                    {
                        float t = p / (float)(lr.positionCount - 1);
                        float u = 1f - t;
                        lr.SetPosition(p, u * u * topWorld + 2f * u * t * midWorld + t * t * botWorld);
                    }
                }
            }

            if (uiStringGraphic != null)
            {
                uiStringGraphic.SetCords(uiCords);
            }
        }

        private Vector2 ComputeTopLocalPoint(int index, ARHandSide side, int landmarkIdx, Vector2 fallbackNorm, float dt)
        {
            Vector2 norm = fallbackNorm;
            if (gestureSource != null && gestureSource.TryGetHandAnchor(side, landmarkIdx, out Vector2 tracked))
            {
                norm = tracked;
            }
            else
            {
                // Gentle idle puppeteer sway when waiting for hands
                norm.x += Mathf.Sin(Time.time * 1.4f + index * 1.1f) * 0.015f;
                norm.y += Mathf.Cos(Time.time * 1.9f + index * 0.7f) * 0.02f;
            }

            Vector2 targetLocal;
            if (webcamFeedRect != null)
            {
                Rect wr = webcamFeedRect.rect;
                Vector3 localInWebcam = new Vector3(wr.xMin + norm.x * wr.width, wr.yMin + norm.y * wr.height, 0f);
                Vector3 worldUi = webcamFeedRect.TransformPoint(localInWebcam);
                targetLocal = uiOverlayRect.InverseTransformPoint(worldUi);
            }
            else
            {
                Rect ov = uiOverlayRect.rect;
                targetLocal = new Vector2(ov.xMin + norm.x * ov.width, ov.yMax - 40f);
            }

            if (topSmoothPoints[index] == Vector2.zero)
            {
                topSmoothPoints[index] = targetLocal;
            }
            else
            {
                float blend = 1f - Mathf.Exp(-18f * Mathf.Max(0.001f, dt));
                topSmoothPoints[index] = Vector2.Lerp(topSmoothPoints[index], targetLocal, blend);
            }
            return topSmoothPoints[index];
        }

        private Vector2 WorldToOverlayLocal(Vector3 worldPos)
        {
            Vector3 screenPt = worldCamera.WorldToScreenPoint(worldPos);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(uiOverlayRect, screenPt, null, out Vector2 localPt);
            return localPt;
        }

        private Vector2 OverlayLocalToScreen(Vector2 localPt)
        {
            Vector3 worldUi = uiOverlayRect.TransformPoint(localPt);
            return RectTransformUtility.WorldToScreenPoint(null, worldUi);
        }

        private void EnsureWorldLineRenderers()
        {
            Shader spriteShader = Shader.Find("Sprites/Default");
            Material mat = spriteShader != null ? new Material(spriteShader) : null;
            for (int i = 0; i < 4; i++)
            {
                if (worldStrings[i] != null) continue;
                var go = new GameObject($"WorldPuppetString_{i}");
                go.transform.SetParent(transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.positionCount = 6;
                lr.startWidth = lineWidthWorld;
                lr.endWidth = lineWidthWorld * 0.8f;
                lr.useWorldSpace = true;
                lr.sortingOrder = 25;
                if (mat != null) lr.sharedMaterial = mat;
                Color c = (i % 2 == 0) ? iceCordColor : ropeCordColor;
                c.a = 0.25f;
                lr.startColor = c;
                lr.endColor = c;
                worldStrings[i] = lr;
            }
        }
    }
}
