using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    /// <summary>Hiệu ứng thời tiết và sinh động trên nền Main Menu: tuyết rơi xuống đầu cú &amp; phủi tuyết, khói nhà xa, ánh đèn lấp ló, suối chảy tí tách.</summary>
    public sealed class TitleScreenWeather : MaskableGraphic
    {
        private float motionTime;
        private const float ArtWidth = 1672f, ArtHeight = 941f;

        private static readonly Vector2[] VillageLights =
        {
            new Vector2(1102f, 540f), new Vector2(1142f, 540f), new Vector2(1202f, 535f),
            new Vector2(1288f, 534f), new Vector2(1338f, 526f), new Vector2(1390f, 524f),
            new Vector2(1425f, 513f), new Vector2(1466f, 512f), new Vector2(1552f, 516f)
        };

        private static readonly Vector2[] Chimneys =
        {
            new Vector2(1368f, 466f),
            new Vector2(1457f, 463f),
            new Vector2(1565f, 487f)
        };

        private static readonly Vector2[] SnowBranches =
        {
            new Vector2(175f, 112f), new Vector2(288f, 149f), new Vector2(108f, 385f),
            new Vector2(787f, 407f), new Vector2(1621f, 413f)
        };

        public float MotionTime => motionTime;

        public void SetTime(float time)
        {
            motionTime = time;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            StarrySkyAndShootingStars(mesh);
            BranchSnow(mesh);
            AmbientSnowAndEmbers(mesh);
            VillageSmokePlumes(mesh);
            VillageFlickerLights(mesh);
            StreamBrookRipples(mesh);
        }

        private void AmbientSnowAndEmbers(VertexHelper mesh)
        {
            for (int i = 0; i < 62; i++)
            {
                float seed = Hash(i * 17 + 4), speed = Mathf.Lerp(10f, 25f, Hash(i + 61));
                float x = Hash(i * 13 + 9) * ArtWidth + Mathf.Sin(motionTime * 0.35f + i * 2.1f) * 16f;
                float y = Mathf.Repeat(seed * ArtHeight + motionTime * speed, ArtHeight);
                float radius = Mathf.Lerp(1.1f, 3.1f, Hash(i * 7 + 2));
                Disk(mesh, x, y, radius, radius, new Color(0.82f, 0.92f, 1f, 0.26f + radius * 0.025f));
            }

            for (int i = 0; i < 10; i++)
            {
                float age = Mathf.Repeat(motionTime * 0.27f + Hash(i * 31 + 7), 1f);
                float x = 587f + (Hash(i + 40) - 0.5f) * 56f + Mathf.Sin(age * 8f + i) * 12f;
                float y = 779f - age * 175f;
                Disk(mesh, x, y, 1.7f, 3.0f, new Color(1f, 0.56f, 0.12f, Mathf.Sin(age * Mathf.PI) * 0.80f));
            }
        }

        private void VillageSmokePlumes(VertexHelper mesh)
        {
            for (int c = 0; c < Chimneys.Length; c++)
            {
                Vector2 origin = Chimneys[c];
                for (int i = 0; i < 7; i++)
                {
                    float age = Mathf.Repeat(motionTime * 0.20f + i / 7f + c * 0.31f, 1f);
                    float driftX = -20f * age + Mathf.Sin(motionTime * 0.9f + age * 4.5f + c * 1.7f) * (3.5f + age * 4f);
                    float riseY = -62f * age;
                    float rx = Mathf.Lerp(3.2f, 11.5f, age);
                    float ry = Mathf.Lerp(2.8f, 9.0f, age);
                    float alpha = Mathf.Sin(age * Mathf.PI) * (c == 0 ? 0.28f : 0.34f);
                    Disk(mesh, origin.x + driftX, origin.y + riseY, rx, ry, new Color(0.80f, 0.86f, 0.94f, alpha));
                }
            }
        }

        private void VillageFlickerLights(VertexHelper mesh)
        {
            for (int i = 0; i < VillageLights.Length; i++)
            {
                float speedA = 2.4f + (i % 4) * 0.55f;
                float speedB = 5.3f + (i % 3) * 0.70f;
                float wave = 0.55f + 0.28f * Mathf.Sin(motionTime * speedA + i * 1.7f) + 0.17f * Mathf.Cos(motionTime * speedB + i * 2.3f);
                float alpha = Mathf.Lerp(0.14f, 0.44f, Mathf.Clamp01(wave));
                bool prominent = (i >= 4 && i <= 8);
                float rOuter = prominent ? 13.5f : 9.5f;
                float rCore = prominent ? 5.2f : 3.6f;

                Disk(mesh, VillageLights[i].x, VillageLights[i].y, rOuter, rOuter * 1.1f, new Color(1f, 0.70f, 0.24f, alpha));
                Disk(mesh, VillageLights[i].x, VillageLights[i].y, rCore, rCore, new Color(1f, 0.92f, 0.65f, alpha * 0.95f));

                // Shimmering reflection bars beneath lakeside cottages
                if (i >= 2 && i <= 7)
                {
                    float baseWaterY = 584f + (i - 2) * 5f;
                    for (int j = 0; j < 4; j++)
                    {
                        float rx = VillageLights[i].x - 6f + Mathf.Sin(motionTime * 1.3f + j * 1.6f + i) * 4.5f;
                        float ra = (0.09f + 0.08f * wave) * (1f - j * 0.18f);
                        Disk(mesh, rx, baseWaterY + j * 12f, 13f - j * 1.6f, 1.3f, new Color(1f, 0.78f, 0.36f, ra));
                    }
                }
            }
        }

        private void StreamBrookRipples(VertexHelper mesh)
        {
            // 1) Cascading white-cyan water ribbons falling cleanly beneath the stone arch bridge
            for (int i = 0; i < 12; i++)
            {
                float age = Mathf.Repeat(motionTime * 1.35f + Hash(i * 19 + 4), 1f);
                float x = Mathf.Lerp(1390f, 1495f, Hash(i * 23 + 1)) + Mathf.Sin(age * 4f + i) * 1.5f;
                float y = Mathf.Lerp(738f, 796f, age);
                float a = Mathf.Sin(age * Mathf.PI) * 0.46f;
                Disk(mesh, x, y, 2.4f, 8.5f, new Color(0.86f, 0.96f, 1f, a));
            }

            // 2) Babbling droplet splashes ("tí tách") around bridge cascade pool & foreground rocky stones
            for (int i = 0; i < 18; i++)
            {
                float rate = 1.15f + Hash(i * 13 + 7) * 0.65f;
                float age = Mathf.Repeat(motionTime * rate + Hash(i * 37 + 3), 1f);
                bool upperPool = i < 10;
                float bx = upperPool
                    ? Mathf.Lerp(1368f, 1508f, Hash(i * 29 + 2))
                    : Mathf.Lerp(1275f, 1605f, Hash(i * 31 + 5));
                float by = upperPool
                    ? Mathf.Lerp(788f, 822f, Hash(i * 41 + 6))
                    : Mathf.Lerp(828f, 902f, Hash(i * 43 + 9));

                float hopX = (Hash(i * 17 + 8) - 0.5f) * 14f * age;
                float hopY = -Mathf.Sin(age * Mathf.PI) * Mathf.Lerp(5f, 12f, Hash(i * 11 + 3));
                float r = Mathf.Lerp(1.5f, 2.7f, Hash(i * 7 + 4));
                float alpha = Mathf.Sin(age * Mathf.PI) * 0.72f;
                Disk(mesh, bx + hopX, by + hopY, r, r, new Color(0.92f, 0.98f, 1f, alpha));
            }

            // 3) Gliding surface current streaks along the stony brook paths
            for (int i = 0; i < 16; i++)
            {
                float age = Mathf.Repeat(motionTime * 0.58f + Hash(i * 53 + 2), 1f);
                bool leftFork = (i % 2 == 0);
                float sx = leftFork ? Mathf.Lerp(1425f, 1248f, age) : Mathf.Lerp(1478f, 1645f, age);
                float sy = Mathf.Lerp(812f, 922f, age) + Mathf.Sin(motionTime * 2.2f + i) * 1.5f;
                float len = Mathf.Lerp(8f, 16f, Hash(i * 21 + 1));
                float alpha = Mathf.Sin(age * Mathf.PI) * 0.34f;
                Disk(mesh, sx, sy, len, 1.4f, new Color(0.84f, 0.95f, 1f, alpha));
            }
        }

        private void BranchSnow(VertexHelper mesh)
        {
            // Staggered small bursts shed from the foliage; original gentle motion
            for (int branch = 0; branch < SnowBranches.Length; branch++)
            {
                float interval = 12f + branch * 1.73f;
                float localTime = motionTime - (2.4f + branch * 2.37f);
                if (localTime < 0f) continue;
                int cycle = Mathf.FloorToInt(localTime / interval);
                float delay = Hash(branch * 211 + cycle * 73 + 11) * 2f;
                float age = Mathf.Repeat(localTime, interval) - delay;
                if (age < 0f || age >= 3.8f) continue;
                float emittedAt = motionTime - age;
                var origin = SnowBranches[branch] + TitleScreenWind.Offset(SnowBranches[branch].x, SnowBranches[branch].y, emittedAt);
                int count = 7 + (int)(Hash(branch * 41 + cycle * 37 + 6) * 4);
                float drift = 7f + TitleScreenWind.Breeze(emittedAt, branch) * 5f;
                for (int flake = 0; flake < count; flake++)
                {
                    int seed = branch * 137 + flake * 19 + cycle * 53;
                    float life = 2.3f + Hash(seed + 3) * 1.2f;
                    float t = age - Hash(seed + 7) * 0.3f;
                    if (t < 0f || t >= life) continue;
                    float radius = Mathf.Lerp(1.4f, 3.3f, Hash(seed + 4));
                    float x = origin.x + (Hash(seed) - 0.5f) * 26f
                        + (drift + (Hash(seed + 2) - 0.5f) * 5f) * t
                        + (Mathf.Sin(t * 1.8f + flake) - Mathf.Sin(flake)) * 3f;
                    float y = origin.y + t * (10f + Hash(seed + 1) * 12f) + t * t * 18f;
                    float opacity = Mathf.Clamp01(t / 0.18f) * (1f - Mathf.SmoothStep(0f, 1f, t / life)) * 0.5f;
                    Disk(mesh, x, y, radius, radius * 0.75f, new Color(0.87f, 0.94f, 1f, opacity));
                }
            }
        }

        private void StarrySkyAndShootingStars(VertexHelper mesh)
        {
            // Subtle twinkling stars along clear upper dark twilight sky (avoids wordmark & left pine crown)
            for (int i = 0; i < 18; i++)
            {
                float sx = Mathf.Lerp(430f, 1590f, Hash(i * 47 + 3));
                float sy = Mathf.Lerp(12f, sx > 1250f ? 115f : 72f, Hash(i * 29 + 11));
                float speed = 1.6f + Hash(i * 19 + 5) * 1.9f;
                float twinkle = 0.5f + 0.5f * Mathf.Sin(motionTime * speed + i * 2.1f);
                float alpha = Mathf.Lerp(0.08f, 0.42f, twinkle * twinkle);
                float r = Mathf.Lerp(1.1f, 2.0f, Hash(i * 13 + 7));
                Disk(mesh, sx, sy, r, r, new Color(0.88f, 0.94f, 1f, alpha));
            }

            // Three staggered shooting stars streaking smoothly across clear upper sky zones
            DrawShootingStar(mesh, new Vector2(1595f, 24f), new Vector2(1245f, 134f), 5.4f, 1.15f, 0.35f, 108f);
            DrawShootingStar(mesh, new Vector2(1170f, 14f), new Vector2(745f,  74f),  7.6f, 1.05f, 2.75f, 122f);
            DrawShootingStar(mesh, new Vector2(1455f, 20f), new Vector2(1150f, 94f),  9.4f, 0.98f, 5.20f, 96f);
        }

        private void DrawShootingStar(VertexHelper mesh, Vector2 start, Vector2 end, float interval, float duration, float delay, float tailLength)
        {
            float tLocal = motionTime - delay;
            if (tLocal < 0f) return;

            float age = Mathf.Repeat(tLocal, interval);
            if (age >= duration) return;

            float p = Mathf.Clamp01(age / duration);
            // Graceful acceleration/ease across the night sky
            float travel = p * (1.18f - 0.18f * p);
            Vector2 dir = (end - start).normalized;
            Vector2 head = Vector2.Lerp(start, end, Mathf.Clamp01(travel));

            float visibility = Mathf.Clamp01(p / 0.12f) * Mathf.Clamp01((1f - p) / 0.28f);
            float activeTail = tailLength * Mathf.Clamp01(p / 0.22f) * Mathf.Lerp(1f, 0.45f, Mathf.Clamp01((p - 0.55f) / 0.45f));
            Vector2 tailTip = head - dir * activeTail;

            var rect = rectTransform.rect;
            Vector2 pHead = new Vector2(rect.xMin + head.x / ArtWidth * rect.width, rect.yMax - head.y / ArtHeight * rect.height);
            Vector2 pTail = new Vector2(rect.xMin + tailTip.x / ArtWidth * rect.width, rect.yMax - tailTip.y / ArtHeight * rect.height);
            Vector2 seg = pHead - pTail;
            if (seg.sqrMagnitude < 0.0001f) return;

            Vector2 perp = new Vector2(-seg.y, seg.x).normalized;
            float unitScale = rect.height / ArtHeight;

            // Tapered luminous comet tail (10 smooth segments from faint indigo tail to glowing white-gold head)
            const int segs = 10;
            for (int s = 0; s < segs; s++)
            {
                float t0 = s / (float)segs;
                float t1 = (s + 1) / (float)segs;
                Vector2 c0 = Vector2.Lerp(pTail, pHead, t0);
                Vector2 c1 = Vector2.Lerp(pTail, pHead, t1);
                float w0 = Mathf.Lerp(0.15f, 2.5f, t0 * t0) * unitScale;
                float w1 = Mathf.Lerp(0.15f, 2.5f, t1 * t1) * unitScale;

                Color col0 = Color.Lerp(new Color(0.56f, 0.78f, 1f, 0f), new Color(1f, 0.96f, 0.84f, 0.92f * visibility), t0 * t0);
                Color col1 = Color.Lerp(new Color(0.56f, 0.78f, 1f, 0f), new Color(1f, 0.96f, 0.84f, 0.92f * visibility), t1 * t1);

                int idx = mesh.currentVertCount;
                mesh.AddVert(c0 - perp * w0, col0, Vector2.zero);
                mesh.AddVert(c0 + perp * w0, col0, Vector2.zero);
                mesh.AddVert(c1 + perp * w1, col1, Vector2.zero);
                mesh.AddVert(c1 - perp * w1, col1, Vector2.zero);
                mesh.AddTriangle(idx, idx + 1, idx + 2);
                mesh.AddTriangle(idx, idx + 2, idx + 3);
            }

            // Radiant meteor head glow + subtle 4-point star flare & wake stardust
            Disk(mesh, head.x, head.y, 7.2f, 7.2f, new Color(0.68f, 0.88f, 1f, 0.36f * visibility));
            Disk(mesh, head.x, head.y, 3.0f, 3.0f, new Color(1f, 0.97f, 0.88f, 0.96f * visibility));
            Disk(mesh, head.x, head.y, 9.0f, 1.3f, new Color(1f, 0.98f, 0.90f, 0.55f * visibility));
            Disk(mesh, head.x, head.y, 1.3f, 9.0f, new Color(1f, 0.98f, 0.90f, 0.55f * visibility));

            for (int m = 0; m < 5; m++)
            {
                float back = Mathf.Lerp(12f, activeTail * 0.85f, (m + 0.5f) / 5f);
                float side = Mathf.Sin(m * 3.1f + motionTime * 8f) * 2.4f;
                Vector2 mote = head - dir * back + new Vector2(-dir.y, dir.x) * side;
                float r = Mathf.Lerp(1.6f, 0.8f, m / 4f);
                float a = Mathf.Lerp(0.62f, 0.16f, m / 4f) * visibility;
                Disk(mesh, mote.x, mote.y, r, r, new Color(0.95f, 0.96f, 1f, a));
            }
        }

        private static float Hash(int seed) => Mathf.Repeat(Mathf.Sin(seed * 127.1f + 311.7f) * 43758.5453f, 1f);

        private void Disk(VertexHelper mesh, float x, float y, float rx, float ry, Color tint)
        {
            var rect = rectTransform.rect;
            Vector2 center = new Vector2(rect.xMin + x / ArtWidth * rect.width, rect.yMax - y / ArtHeight * rect.height);
            int start = mesh.currentVertCount;
            mesh.AddVert(center, tint, new Vector2(0.5f, 0.5f));
            var edge = tint;
            edge.a = 0f;
            const int segments = 8;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                mesh.AddVert(center + new Vector2(
                    Mathf.Cos(angle) * rx / ArtWidth * rect.width,
                    Mathf.Sin(angle) * ry / ArtHeight * rect.height), edge, new Vector2(0.5f, 0.5f));
            }
            for (int i = 0; i < segments; i++)
            {
                mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % segments);
            }
        }
    }
}
