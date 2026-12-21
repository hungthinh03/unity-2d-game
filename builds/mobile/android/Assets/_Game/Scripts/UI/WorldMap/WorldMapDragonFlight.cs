using System;
using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    /// <summary>
    /// Time-sampled flight choreography: powered strokes, gliding, banked turns and breath.
    /// Painted front/back views preserve the silhouette while changing direction.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Image))]
    public sealed class WorldMapDragonFlight : MonoBehaviour
    {
        [Header("Articulated Rig (Optional / Legacy)")]
        public WorldMapDragonRigGraphic rig;

        [Header("Directional Sprite Animations")]
        public Sprite[] flyBasicFrames;
        public Sprite[] flyRightFrames;
        public Sprite[] flyLeftFrames;
        public Sprite[] flap60Frames;
        public Sprite[] turnFrames;
        public Sprite[] lightningFrames;

        [Header("Painted fire dragon")]
        public bool fireDragon;
        public Sprite[] frontTurnFrames;
        public Sprite[] backTurnFrames;
        public Sprite[] fireBreathFrames;
        public float fireArtScale=.43f;
        public string CurrentAnimation { get; private set; }
        public int CurrentFrame { get; private set; }
        public float CurrentWingbeatRate { get; private set; }
        public float CurrentFlightSpeed { get; private set; }

        [Header("Legacy Frames (Compatibility)")]
        public Sprite[] flyFrames;

        [Header("Animation Rates")]
        public float frameRate = 30f;
        public float lightningFrameRate = 30f;
        public float flapDuration = 1.6f;
        public float glideDuration = 0.35f;
        public float flightPixelScale = 1.0f;
        public float lightningPixelScale = 1.05f;

        [Header("Flight Area & Path")]
        public Vector2 center = new Vector2(610f, 315f);
        public Vector2 radius = new Vector2(170f, 16f);
        public float flightSpeed = 1.12f;
        public float maxBankAngle = 20f;

        // Circuit & Breath properties
        public float CircuitDuration => (Mathf.PI * 2f) / Mathf.Max(flightSpeed, 0.01f) * (fireDragon ? 1.4f : 1f);
        public float BreathDuration => fireDragon ? Mathf.Min(.8f,CircuitDuration*.15f) : .8f;
        public float BreathStart => CircuitDuration * 0.5f - BreathDuration * 0.5f;

        public bool IsBreathing { get; private set; }
        public bool IsGliding { get; private set; }
        public bool IsDischarging { get; private set; }
        public float CurrentHeading { get; private set; }

        private RectTransform rect;
        private Image image;

        private void Awake() => EnsureRefs();
        private void OnEnable() => EnsureRefs();

        private void EnsureRefs()
        {
            if (rect == null) rect = (RectTransform)transform;
            if (image == null) image = GetComponent<Image>();
            if (rig == null) rig = GetComponentInChildren<WorldMapDragonRigGraphic>(true);
        }

        private float GetTime()
        {
#if UNITY_EDITOR
            return Application.isPlaying ? Time.unscaledTime : (float)UnityEditor.EditorApplication.timeSinceStartup;
#else
            return Time.unscaledTime;
#endif
        }

        private void Update()
        {
            EnsureRefs();
            bool reduced = Application.isPlaying && WorldMapUI.ReducedMotion;
            ApplyPose(GetTime(), reduced);
        }

        public void ApplyPose(float time, bool reduced)
        {
            EnsureRefs();

            if(fireDragon) { ApplyFirePose(Mathf.Max(0,time),reduced);return; }

            // Disable 3D procedural rig and enable 2D image
            if (rig != null) rig.enabled = false;
            if (image != null)
            {
                image.enabled = true;
                image.preserveAspect = true;
            }

            if (reduced)
            {
                IsBreathing = false;
                IsGliding = false;
                IsDischarging = false;
                CurrentHeading = 0f;

                if (rect != null)
                {
                    rect.anchoredPosition = center;
                    rect.localRotation = Quaternion.identity;
                    rect.localScale = Vector3.one * flightPixelScale;
                }

                if (image != null)
                {
                    if (flyBasicFrames != null && flyBasicFrames.Length > 0)
                        image.sprite = flyBasicFrames[0];
                    else if (flyFrames != null && flyFrames.Length > 0)
                        image.sprite = flyFrames[0];
                }
                return;
            }

            float duration = CircuitDuration;
            float tau = time % duration;
            if (tau < 0f) tau += duration;

            // Continuous heading 0 to 360 degrees
            float heading = (tau / duration) * 360f;
            CurrentHeading = heading;
            float headingRad = heading * Mathf.Deg2Rad;

            // Trajectory: smooth horizontal orbit with gentle vertical wave
            float x = center.x + Mathf.Sin(headingRad) * radius.x;
            float y = center.y - Mathf.Cos(headingRad) * radius.y;

            // Smooth banking
            float bankAngle = maxBankAngle * Mathf.Sin(headingRad) * 0.5f;

            // Breath / Lightning timing during leftward pass (heading around 180 deg)
            float breathRel = (tau - BreathStart) / BreathDuration;
            float breathPhase;
            if (breathRel >= 0f && breathRel <= 1f)
            {
                breathPhase = breathRel;
                IsBreathing = true;
                IsDischarging = (breathPhase >= 0.2f && breathPhase <= 1f);
            }
            else
            {
                breathPhase = -1f;
                IsBreathing = false;
                IsDischarging = false;
            }

            // Gliding window during rightward pass
            float glideStart = 0.55f;
            bool glideActive = (tau >= glideStart && tau < glideStart + glideDuration);
            IsGliding = glideActive;

            // Scale
            float scale = IsBreathing ? lightningPixelScale : flightPixelScale;

            if (rect != null)
            {
                rect.anchoredPosition = new Vector2(x, y);
                rect.localRotation = Quaternion.Euler(0f, 0f, bankAngle);
                rect.localScale = Vector3.one * scale;
            }

            // Select 2D frame
            if (image != null)
            {
                image.sprite = SelectSprite(time, tau, heading, breathPhase);
            }
        }

        private void ApplyFirePose(float time,bool reduced)
        {
            if(rig!=null)rig.enabled=false;
            image.enabled=true;image.preserveAspect=true;image.useSpriteMesh=true;image.color=Color.white;
            IsBreathing=false;IsDischarging=false;IsGliding=reduced;
            CurrentWingbeatRate=0;CurrentFlightSpeed=0;
            if(reduced)
            {
                CurrentHeading=0;rect.anchoredPosition=center;
                rect.localRotation=Quaternion.identity;rect.localScale=Vector3.one;
                SetFireFrame(flyRightFrames,0,"Rest");return;
            }

            float duration=CircuitDuration,tau=Mathf.Repeat(time,duration);
            float phase=tau/duration*Mathf.PI*2;
            // Analytic timing keeps acceleration continuous even with skipped frames.
            float theta=phase+.10f*Mathf.Sin(2*phase);
            float angularSpeed=Mathf.PI*2/duration*(1+.20f*Mathf.Cos(2*phase));
            CurrentHeading=theta*Mathf.Rad2Deg;
            CurrentFlightSpeed=new Vector2(radius.x*Mathf.Cos(theta),radius.y*Mathf.Sin(theta)).magnitude*angularSpeed;
            float apex=duration*.25f,backApex=duration*.75f;
            float turnHalf=Mathf.Min(.55f,duration*.105f);
            // Scale the attack window as well, so high inspector speeds cannot overlap a turn.
            float breathLength=Mathf.Min(BreathDuration,duration*.15f);
            float breathStart=duration*.5f-breathLength*.5f;
            float breathEnd=breathStart+breathLength;
            float breathPhase=(tau-breathStart)/breathLength;
            float lift=0;
            if(Mathf.Abs(tau-apex)<turnHalf && HasFrames(frontTurnFrames))
            {
                IsGliding=true;
                SetFireFrame(frontTurnFrames,Mathf.RoundToInt((tau-apex+turnHalf)/(turnHalf*2)*(frontTurnFrames.Length-1)),"Front turn");
            }
            else if(Mathf.Abs(tau-backApex)<turnHalf && HasFrames(backTurnFrames))
            {
                IsGliding=true;
                SetFireFrame(backTurnFrames,Mathf.RoundToInt((tau-backApex+turnHalf)/(turnHalf*2)*(backTurnFrames.Length-1)),"Back turn");
            }
            else if(breathPhase>=0 && breathPhase<1 && HasFrames(fireBreathFrames))
            {
                IsBreathing=true;IsDischarging=breathPhase>=.25f && breathPhase<.875f;
                SetFireFrame(fireBreathFrames,Mathf.FloorToInt(breathPhase*fireBreathFrames.Length),"Fire breath");
            }
            else
            {
                bool right=Mathf.Cos(theta)>=0;
                var frames=right?flyRightFrames:flyLeftFrames;
                if(!HasFrames(frames))frames=flyBasicFrames;
                if(right)
                {
                    // One continuous leg crosses t=0; neither the wings nor the body reset there.
                    float legLength=duration*.5f-2*turnHalf;
                    float legTime=Mathf.Repeat(tau-backApex-turnHalf,duration);
                    float u=Mathf.Clamp01(legTime/legLength);
                    if(u<.40f)lift=Flap(frames,u/.40f,legLength*.40f,2,false);
                    else if(u<.75f)lift=Flap(frames,(u-.40f)/.35f,legLength*.35f,1,true);
                    else lift=Flap(frames,(u-.75f)/.25f,legLength*.25f,1,false);
                }
                else if(tau<breathStart)
                    lift=Flap(frames,(tau-apex-turnHalf)/(breathStart-apex-turnHalf),breathStart-apex-turnHalf,2,false);
                else
                    lift=Flap(frames,(tau-breathEnd)/(backApex-turnHalf-breathEnd),backApex-turnHalf-breathEnd,1,true);
            }

            rect.anchoredPosition=center+new Vector2(Mathf.Sin(theta)*radius.x,-Mathf.Cos(theta)*radius.y+lift);
            // Far and near passes differ in size. Banking never flattens or mirrors the art.
            float bank=Mathf.Sin(theta)*Mathf.Min(Mathf.Abs(maxBankAngle),24)*.5f;
            rect.localRotation=Quaternion.Euler(0,0,bank);
            rect.localScale=Vector3.one*(1-.075f*Mathf.Cos(theta));
        }

        private float Flap(Sprite[] frames,float progress,float seconds,int beats,bool allowGlide)
        {
            progress=Mathf.Clamp01(progress);
            float cycle=progress*beats;
            float stroke=Mathf.Repeat(cycle,1);
            float pose;
            string animation;
            CurrentWingbeatRate=beats/Mathf.Max(.01f,seconds);
            if(allowGlide)
            {
                // Arrive at the spread-wing pose before holding it, then complete the recovery.
                IsGliding=stroke>=.25f && stroke<.55f;
                pose=stroke<.25f?stroke:stroke<.55f?.25f:Mathf.Lerp(.25f,1,(stroke-.55f)/.45f);
                animation=IsGliding?"Glide":"Slow flight";
                if(IsGliding)CurrentWingbeatRate=0;
            }
            else
            {
                // The power stroke is shorter than the relaxed recovery stroke.
                pose=stroke<.38f?stroke/.38f*.5f:.5f+(stroke-.38f)/.62f*.5f;
                animation="Power flight";
            }
            int count=HasFrames(frames)?frames.Length:1;
            SetFireFrame(frames,Mathf.RoundToInt(pose*count)%count,animation);
            // Small lift follows the stroke; zero at every transition prevents body pops.
            return Mathf.Sin(pose*Mathf.PI*2)*(allowGlide?1f:2.6f)*Mathf.Sin(progress*Mathf.PI);
        }
        private static bool HasFrames(Sprite[] frames) => frames!=null && frames.Length>0;
        private void SetFireFrame(Sprite[] frames,int frame,string animation)
        {
            if(!HasFrames(frames))return;
            CurrentFrame=Mathf.Clamp(frame,0,frames.Length-1);CurrentAnimation=animation;
            var sprite=frames[CurrentFrame];if(sprite==null)return;
            image.sprite=sprite;
            rect.sizeDelta=sprite.rect.size*(fireArtScale*100/Mathf.Max(1,sprite.pixelsPerUnit));
            rect.pivot=new Vector2(sprite.pivot.x/sprite.rect.width,sprite.pivot.y/sprite.rect.height);
        }

        private Sprite SelectSprite(float time, float tau, float heading, float breathPhase)
        {
            // 1. Lightning / Breath Attack (Section 8: 60 frames)
            if (IsBreathing && lightningFrames != null && lightningFrames.Length > 0)
            {
                int frame = Mathf.Clamp(Mathf.FloorToInt(breathPhase * lightningFrames.Length), 0, lightningFrames.Length - 1);
                return lightningFrames[frame];
            }

            // 2. Turns at apexes (Section 7: 60 frames)
            // Right apex turn: heading around 90 deg (tau around duration * 0.25)
            // Left apex turn: heading around 270 deg (tau around duration * 0.75)
            float turnWindow = 0.22f; // seconds around apex
            float apex1 = CircuitDuration * 0.25f;
            float apex2 = CircuitDuration * 0.75f;

            if (turnFrames != null && turnFrames.Length >= 60)
            {
                if (Mathf.Abs(tau - apex1) < turnWindow)
                {
                    // Turning right to left: use frames 0 to 29
                    float u = Mathf.Clamp01((tau - (apex1 - turnWindow)) / (2f * turnWindow));
                    int frame = Mathf.Clamp(Mathf.FloorToInt(u * 30f), 0, 29);
                    return turnFrames[frame];
                }
                if (Mathf.Abs(tau - apex2) < turnWindow)
                {
                    // Turning left to right: use frames 30 to 59
                    float u = Mathf.Clamp01((tau - (apex2 - turnWindow)) / (2f * turnWindow));
                    int frame = Mathf.Clamp(30 + Mathf.FloorToInt(u * 30f), 30, 59);
                    return turnFrames[frame];
                }
            }

            // 3. Gliding: hold wings open
            if (IsGliding)
            {
                if (flap60Frames != null && flap60Frames.Length > 0)
                    return flap60Frames[10 % flap60Frames.Length]; // wings spread
                if (flyBasicFrames != null && flyBasicFrames.Length > 0)
                    return flyBasicFrames[10 % flyBasicFrames.Length];
            }

            // 4. Directional Flight
            // Heading: [0..90] and [270..360] -> moving Right
            // Heading: [90..270] -> moving Left
            bool movingRight = (heading <= 90f || heading >= 270f);

            if (movingRight)
            {
                if (flyRightFrames != null && flyRightFrames.Length > 0)
                {
                    int frame = Mathf.FloorToInt(time * frameRate) % flyRightFrames.Length;
                    return flyRightFrames[frame];
                }
            }
            else
            {
                if (flyLeftFrames != null && flyLeftFrames.Length > 0)
                {
                    int frame = Mathf.FloorToInt(time * frameRate) % flyLeftFrames.Length;
                    return flyLeftFrames[frame];
                }
            }

            // 5. High-FPS wing flap (Section 3: 60 frames)
            if (flap60Frames != null && flap60Frames.Length > 0)
            {
                int frame = Mathf.FloorToInt(time * 60f) % flap60Frames.Length;
                return flap60Frames[frame];
            }

            // 6. Basic Flight fallback
            if (flyBasicFrames != null && flyBasicFrames.Length > 0)
            {
                int frame = Mathf.FloorToInt(time * frameRate) % flyBasicFrames.Length;
                return flyBasicFrames[frame];
            }

            if (flyFrames != null && flyFrames.Length > 0)
            {
                int frame = Mathf.FloorToInt(time * frameRate) % flyFrames.Length;
                return flyFrames[frame];
            }

            return null;
        }
    }
}
