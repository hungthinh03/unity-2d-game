using UnityEngine;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Điều khiển bão tuyết (xiên 20°, tăng sau 600 m), chớp tia sét xanh ngẫu nhiên 8–15s (0.1s),
    /// và 30 đốm sáng vàng ấm bay lượn trên nền làng Viking.
    /// </summary>
    public sealed class ARWeatherController : MonoBehaviour
    {
        [SerializeField] private Camera worldCamera;
        [SerializeField] private ARGameSession session;
        [SerializeField] private SpriteRenderer lightningFlashOverlay;
        [SerializeField] private LineRenderer lightningBolt;
        [SerializeField] private ParticleSystem[] blizzardEmitters;
        [SerializeField] private ParticleSystem emberFireflies;

        private float nextLightningTimer = 9f;
        private float flashTimer;

        public void Configure(
            Camera cam,
            ARGameSession gameSession,
            SpriteRenderer flashOverlay,
            LineRenderer boltLine,
            ParticleSystem[] snowEmitters,
            ParticleSystem fireflies)
        {
            worldCamera = cam;
            session = gameSession;
            lightningFlashOverlay = flashOverlay;
            lightningBolt = boltLine;
            blizzardEmitters = snowEmitters;
            emberFireflies = fireflies;
            ResetWeather();
        }

        public void ResetWeather()
        {
            nextLightningTimer = Random.Range(8f, 14f);
            flashTimer = 0f;
            if (lightningFlashOverlay != null)
            {
                Color c = lightningFlashOverlay.color;
                c.a = 0f;
                lightningFlashOverlay.color = c;
            }
            if (lightningBolt != null) lightningBolt.enabled = false;
        }

        private void Update()
        {
            if (worldCamera != null)
            {
                Vector3 camPos = worldCamera.transform.position;
                transform.position = new Vector3(camPos.x, camPos.y, 0f);
            }

            if (session == null || !session.IsPlaying || session.IsPaused || session.IsGameOver)
                return;

            float dt = Time.deltaTime;

            // Increase blizzard emission smoothly past 600 m
            bool heavyBlizzard = session.DistanceMeters >= ARDifficulty.WallAndBlizzardUnlockMeters;
            if (blizzardEmitters != null)
            {
                float targetRatePerEmitter = heavyBlizzard ? 55f : 26f;
                for (int i = 0; i < blizzardEmitters.Length; i++)
                {
                    if (blizzardEmitters[i] == null) continue;
                    var em = blizzardEmitters[i].emission;
                    em.rateOverTime = targetRatePerEmitter;
                }
            }

            // Lightning flash every 8 - 15s (duration 0.1s)
            nextLightningTimer -= dt;
            if (nextLightningTimer <= 0f)
            {
                TriggerLightning();
                nextLightningTimer = Random.Range(8f, 15f);
            }

            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                float t = Mathf.Clamp01(flashTimer / 0.1f);
                if (lightningFlashOverlay != null)
                {
                    Color c = lightningFlashOverlay.color;
                    c.a = 0.28f * t;
                    lightningFlashOverlay.color = c;
                }
                if (lightningBolt != null && flashTimer <= 0f)
                {
                    lightningBolt.enabled = false;
                }
            }
        }

        private void TriggerLightning()
        {
            flashTimer = 0.1f;
            if (lightningFlashOverlay != null)
            {
                Color c = lightningFlashOverlay.color;
                c.a = 0.28f;
                lightningFlashOverlay.color = c;
            }

            if (lightningBolt != null && worldCamera != null)
            {
                Vector3 center = worldCamera.transform.position;
                float xBase = center.x + Random.Range(-8f, 9f);
                float yTop = center.y + 4.3f;
                const int pts = 7;
                lightningBolt.positionCount = pts;
                for (int i = 0; i < pts; i++)
                {
                    float frac = i / (float)(pts - 1);
                    float x = xBase + (i == 0 ? 0f : Random.Range(-0.75f, 0.75f));
                    float y = Mathf.Lerp(yTop, center.y - 1.2f, frac);
                    lightningBolt.SetPosition(i, new Vector3(x, y, 0f));
                }
                lightningBolt.enabled = true;
            }
        }
    }
}
