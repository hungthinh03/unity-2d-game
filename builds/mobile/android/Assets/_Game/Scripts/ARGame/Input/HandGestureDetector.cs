using System;
using System.Collections.Generic;
using UnityEngine;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Bộ phân tích vận tốc đầu ngón trỏ (trung bình trượt 5 khung) và cử chỉ tay MediaPipe.
    /// Viết thuần C# để kiểm thử đơn vị không cần webcam thật.
    /// </summary>
    public sealed class HandGestureAnalyzer
    {
        private struct HandSample
        {
            public double time;
            public Vector2 indexTip;
            public Vector2 palmCenter;
            public float palmSize;
        }

        private sealed class HandTrackerState
        {
            public readonly Queue<HandSample> samples = new Queue<HandSample>(8);
            public bool armedPrimary = true;
            public double lastTriggerTime = -1.0;
            public double rearmedTime = -1.0;
            public bool seenThisFrame;
            public ARHandData latestHand;
        }

        private readonly ARGestureConfig config;
        private readonly HandTrackerState leftState = new HandTrackerState();
        private readonly HandTrackerState rightState = new HandTrackerState();

        private double lastHandsSeenTime = -1.0;
        private double previousFrameTime = -1.0;
        private double nextJumpTime;
        private double nextThrowTime;
        private double nextPauseTime;
        private double nextResumeTime;
        private double nextHakiTime;
        private double nextQuizTime;
        private float bothOpenElapsed;
        private float bothFistElapsed;
        private float handsTouchElapsed;
        private float headLeftElapsed;
        private float headRightElapsed;
        private bool pauseArmed = true;
        private bool resumeArmed = true;
        private bool hakiArmed = true;
        private bool quizArmed = true;
        private bool isQuizSelectionActive;
        private bool handsLost;
        private bool hasAnySampledHands;

        public event Action OnJump;
        public event Action OnDoubleJump;
        public event Action OnThrow;
        public event Action OnPause;
        public event Action OnResume;
        public event Action OnHaki;
        public event Action<ARQuizAnswer> OnQuizSelect;
        public event Action<bool> OnHandsVisibilityChanged;

        public bool CanTriggerAirJump { get; set; }
        public bool CanTriggerHaki { get; set; } = true;
        public bool AreHandsTouching { get; private set; }
        public float HeadTiltNormalized { get; private set; }
        public float QuizProgressA => isQuizSelectionActive ? Mathf.Clamp01(headLeftElapsed / QuizHoldThreshold) : 0f;
        public float QuizProgressB => isQuizSelectionActive ? Mathf.Clamp01(headRightElapsed / QuizHoldThreshold) : 0f;
        public bool IsQuizSelectionActive
        {
            get => isQuizSelectionActive;
            set
            {
                if (isQuizSelectionActive == value) return;
                isQuizSelectionActive = value;
                headLeftElapsed = 0f;
                headRightElapsed = 0f;
                quizArmed = true;
            }
        }
        private float QuizHoldThreshold => config.headTiltHoldSeconds > 0.01f ? config.headTiltHoldSeconds : 0.20f;
        public bool HandsLost => handsLost;
        public bool HasValidHands => !handsLost && hasAnySampledHands;

        public HandGestureAnalyzer(ARGestureConfig config)
        {
            this.config = config != null ? config : ScriptableObject.CreateInstance<ARGestureConfig>();
        }

        public void ResetState(double nowSeconds = 0.0)
        {
            leftState.samples.Clear();
            rightState.samples.Clear();
            leftState.armedPrimary = true;
            rightState.armedPrimary = true;
            leftState.lastTriggerTime = -1.0;
            rightState.lastTriggerTime = -1.0;
            leftState.rearmedTime = -1.0;
            rightState.rearmedTime = -1.0;
            leftState.seenThisFrame = false;
            rightState.seenThisFrame = false;
            bothOpenElapsed = 0f;
            bothFistElapsed = 0f;
            handsTouchElapsed = 0f;
            headLeftElapsed = 0f;
            headRightElapsed = 0f;
            pauseArmed = true;
            resumeArmed = true;
            hakiArmed = true;
            quizArmed = true;
            AreHandsTouching = false;
            HeadTiltNormalized = 0f;
            handsLost = false;
            hasAnySampledHands = false;
            lastHandsSeenTime = nowSeconds;
            previousFrameTime = nowSeconds;
            nextJumpTime = 0.0;
            nextThrowTime = 0.0;
            nextPauseTime = 0.0;
            nextResumeTime = 0.0;
            nextHakiTime = 0.0;
            nextQuizTime = 0.0;
        }

        public void ProcessFrame(ARHandFrame frame, double nowSeconds, bool allowHandLostCheck = true)
        {
            float frameDt = previousFrameTime >= 0.0
                ? Mathf.Clamp((float)(nowSeconds - previousFrameTime), 0.005f, 0.12f)
                : 0.033f;
            previousFrameTime = nowSeconds;

            leftState.seenThisFrame = false;
            rightState.seenThisFrame = false;

            if (frame != null && frame.hands != null && frame.hands.Length > 0)
            {
                if (lastHandsSeenTime < 0.0) lastHandsSeenTime = nowSeconds;

                for (int i = 0; i < frame.hands.Length; i++)
                {
                    var hand = frame.hands[i];
                    if (!hand.IsValid) continue;

                    ARHandSide logicalSide = config.swapLeftRightHands
                        ? (hand.side == ARHandSide.Left ? ARHandSide.Right : ARHandSide.Left)
                        : hand.side;

                    var target = logicalSide == ARHandSide.Left ? leftState : rightState;
                    target.seenThisFrame = true;
                    target.latestHand = hand;
                    PushSample(target, nowSeconds, hand.GetLandmark(8), hand.palmCenter, hand.palmSize);
                }
            }

            bool anySeen = leftState.seenThisFrame || rightState.seenThisFrame;
            if (anySeen)
            {
                lastHandsSeenTime = nowSeconds;
                hasAnySampledHands = true;
                if (handsLost)
                {
                    handsLost = false;
                    OnHandsVisibilityChanged?.Invoke(true);
                }
            }
            else if (allowHandLostCheck && hasAnySampledHands)
            {
                double missingDuration = nowSeconds - lastHandsSeenTime;
                if (!handsLost && missingDuration > config.handLostTimeout)
                {
                    handsLost = true;
                    leftState.samples.Clear();
                    rightState.samples.Clear();
                    bothOpenElapsed = 0f;
                    bothFistElapsed = 0f;
                    OnHandsVisibilityChanged?.Invoke(false);
                }
            }

            if (!leftState.seenThisFrame && leftState.samples.Count > 0 &&
                nowSeconds - GetLastSampleTime(leftState) > 0.35)
            {
                leftState.samples.Clear();
                leftState.armedPrimary = true;
            }
            if (!rightState.seenThisFrame && rightState.samples.Count > 0 &&
                nowSeconds - GetLastSampleTime(rightState) > 0.35)
            {
                rightState.samples.Clear();
                rightState.armedPrimary = true;
            }

            EvaluateHeadTilt(frame, nowSeconds, frameDt);
            EvaluateGestures(nowSeconds, frameDt);
        }

        private void EvaluateHeadTilt(ARHandFrame frame, double now, float frameDt)
        {
            bool hasHead = frame != null && frame.head.ok;
            float rawTilt = hasHead ? Mathf.Clamp(frame.head.tilt, -1f, 1f) : 0f;
            HeadTiltNormalized = hasHead ? rawTilt : Mathf.MoveTowards(HeadTiltNormalized, 0f, frameDt * 3f);

            if (!isQuizSelectionActive || !hasHead)
            {
                headLeftElapsed = Mathf.Max(0f, headLeftElapsed - frameDt * 4f);
                headRightElapsed = Mathf.Max(0f, headRightElapsed - frameDt * 4f);
                if (Mathf.Abs(HeadTiltNormalized) < 0.14f) quizArmed = true;
                return;
            }

            float thresh = config.headTiltThreshold > 0.01f ? config.headTiltThreshold : 0.26f;
            float holdSec = QuizHoldThreshold;
            float strongThresh = thresh * 1.45f;

            if (Mathf.Abs(rawTilt) <= thresh * 0.52f)
            {
                quizArmed = true;
            }

            if (rawTilt <= -thresh)
            {
                float rate = rawTilt <= -strongThresh ? 2.0f : 1.0f;
                headLeftElapsed += frameDt * rate;
                headRightElapsed = 0f;
                if (quizArmed && headLeftElapsed >= holdSec && now >= nextQuizTime)
                {
                    quizArmed = false;
                    headLeftElapsed = 0f;
                    nextQuizTime = now + 0.65;
                    OnQuizSelect?.Invoke(ARQuizAnswer.A);
                }
            }
            else if (rawTilt >= thresh)
            {
                float rate = rawTilt >= strongThresh ? 2.0f : 1.0f;
                headRightElapsed += frameDt * rate;
                headLeftElapsed = 0f;
                if (quizArmed && headRightElapsed >= holdSec && now >= nextQuizTime)
                {
                    quizArmed = false;
                    headRightElapsed = 0f;
                    nextQuizTime = now + 0.65;
                    OnQuizSelect?.Invoke(ARQuizAnswer.B);
                }
            }
            else
            {
                headLeftElapsed = Mathf.Max(0f, headLeftElapsed - frameDt * 3.0f);
                headRightElapsed = Mathf.Max(0f, headRightElapsed - frameDt * 3.0f);
            }
        }

        public bool TryGetHandAnchor(ARHandSide logicalSide, int landmarkIndex, out Vector2 normalizedPos)
        {
            var state = logicalSide == ARHandSide.Left ? leftState : rightState;
            if (state.seenThisFrame && state.latestHand.IsValid)
            {
                normalizedPos = state.latestHand.GetLandmark(landmarkIndex);
                return true;
            }
            normalizedPos = Vector2.zero;
            return false;
        }

        private void PushSample(HandTrackerState state, double now, Vector2 indexTip, Vector2 palmCenter, float palmSize)
        {
            int maxWindow = Mathf.Clamp(config.smoothingWindow, 2, 12);
            if (state.samples.Count > 0)
            {
                double lastT = GetLastSampleTime(state);
                if (now - lastT < 0.002)
                {
                    // Avoid zero-dt duplicates when multiple packets coalesce at the same timestamp
                    now = lastT + 0.016;
                }
            }
            state.samples.Enqueue(new HandSample
            {
                time = now,
                indexTip = indexTip,
                palmCenter = palmCenter,
                palmSize = palmSize
            });
            while (state.samples.Count > maxWindow)
            {
                state.samples.Dequeue();
            }
        }

        private static double GetLastSampleTime(HandTrackerState state)
        {
            double t = 0.0;
            foreach (var s in state.samples) t = s.time;
            return t;
        }

        private void EvaluateGestures(double now, float frameDt)
        {
            // 0. Touching both hands together -> Conqueror's Haki shockwave (prioritized during unpaused gameplay)
            bool handsTouching = AreTwoHandsTouching();
            AreHandsTouching = handsTouching;
            float hakiHold = config.hakiTouchHoldSeconds > 0.01f ? config.hakiTouchHoldSeconds : 0.08f;
            if (handsTouching && CanTriggerHaki)
            {
                handsTouchElapsed += Mathf.Max(frameDt, GetRecentDt(leftState));
                bothOpenElapsed = 0f;
                SuppressActionGestures(now, 0.26);
                if (hakiArmed && handsTouchElapsed >= hakiHold && now >= nextHakiTime)
                {
                    hakiArmed = false;
                    handsTouchElapsed = 0f;
                    nextHakiTime = now + 0.90;
                    SuppressActionGestures(now, 0.36);
                    OnHaki?.Invoke();
                    return;
                }
            }
            else
            {
                handsTouchElapsed = Mathf.Max(0f, handsTouchElapsed - frameDt * 4.0f);
                if (!handsTouching && handsTouchElapsed <= 0.01f) hakiArmed = true;
            }

            // 1. Both open palms held apart -> Pause (tolerates brief 1-frame recognition flicker)
            bool bothOpen = (!CanTriggerHaki || !handsTouching)
                && leftState.seenThisFrame && rightState.seenThisFrame
                && leftState.latestHand.openPalm && rightState.latestHand.openPalm;
            if (bothOpen)
            {
                bothOpenElapsed += GetRecentDt(leftState);
                bothFistElapsed = 0f;
                if (pauseArmed && bothOpenElapsed >= config.pauseHoldSeconds && now >= nextPauseTime)
                {
                    pauseArmed = false;
                    bothOpenElapsed = 0f;
                    nextPauseTime = now + Mathf.Max(0.8f, config.eventCooldown);
                    SuppressActionGestures(now, 0.38);
                    OnPause?.Invoke();
                    return;
                }
            }
            else
            {
                bothOpenElapsed = Mathf.Max(0f, bothOpenElapsed - frameDt * 2.5f);
                if (!leftState.seenThisFrame || !rightState.seenThisFrame ||
                    !leftState.latestHand.openPalm || !rightState.latestHand.openPalm)
                {
                    if (bothOpenElapsed <= 0.01f) pauseArmed = true;
                }
            }

            // 1b. Both closed fists held -> Resume (and suppress release-throw/jump right after unpause)
            bool bothFists = leftState.seenThisFrame && rightState.seenThisFrame
                && IsClosedFist(leftState.latestHand) && IsClosedFist(rightState.latestHand);
            float resumeHold = config.resumeHoldSeconds > 0.01f ? config.resumeHoldSeconds : 0.28f;
            if (bothFists)
            {
                bothFistElapsed += GetRecentDt(leftState);
                bothOpenElapsed = 0f;
                if (resumeArmed && bothFistElapsed >= resumeHold && now >= nextResumeTime)
                {
                    resumeArmed = false;
                    bothFistElapsed = 0f;
                    nextResumeTime = now + Mathf.Max(0.8f, config.eventCooldown);
                    SuppressActionGestures(now, 0.40);
                    OnResume?.Invoke();
                    return;
                }
            }
            else
            {
                bothFistElapsed = Mathf.Max(0f, bothFistElapsed - frameDt * 2.5f);
                if (!leftState.seenThisFrame || !rightState.seenThisFrame ||
                    !IsClosedFist(leftState.latestHand) || !IsClosedFist(rightState.latestHand))
                {
                    if (bothFistElapsed <= 0.01f) resumeArmed = true;
                }
            }

            if (config.singleHandCombinedMode)
            {
                var active = leftState.seenThisFrame ? leftState : (rightState.seenThisFrame ? rightState : null);
                if (active != null)
                {
                    if (TryComputeJumpKinematics(active, out float burstUpVy, out float latestUpVy, out float risingDy))
                    {
                        EvaluateJumpFromVelocity(active, burstUpVy, latestUpVy, risingDy, now);
                    }
                    EvaluateThrowForHand(active, rightState, requireLateralDominant: true, now);
                }
                return;
            }

            // 2. Left hand upward flick -> Jump / Double Jump (burst-based rising streak ignores prior downstroke)
            if (leftState.seenThisFrame && TryComputeJumpKinematics(leftState, out float jumpBurstVy, out float jumpLatestVy, out float jumpRisingDy))
            {
                EvaluateJumpFromVelocity(leftState, jumpBurstVy, jumpLatestVy, jumpRisingDy, now);
            }

            // 3. Right hand forward push (positive palm expansion) or quick flick -> Throw
            if (rightState.seenThisFrame)
            {
                EvaluateThrowForHand(rightState, rightState, requireLateralDominant: false, now);
            }
        }

        private void EvaluateThrowForHand(HandTrackerState sampleState, HandTrackerState armState, bool requireLateralDominant, double now)
        {
            if (!TryComputeThrowKinematics(
                    sampleState, armState,
                    out float burstPalmRate, out float burstRelGrowth, out float burstPalmDelta,
                    out float burstFlickSpeed, out float burstFlickDisp,
                    out float latestPalmRate, out float latestSpeed, out Vector2 burstVel))
            {
                return;
            }

            float relThresh = Mathf.Clamp(config.throwPalmDeltaThreshold * 0.95f, 0.12f, 0.45f);
            bool palmTriggered = burstPalmDelta >= 0.015f
                && (burstPalmRate >= config.throwPalmDeltaThreshold || burstRelGrowth >= relThresh);

            bool flickDirOk = requireLateralDominant
                ? (Mathf.Abs(burstVel.x) >= Mathf.Abs(burstVel.y) * 1.15f)
                : (Mathf.Abs(burstVel.x) >= Mathf.Abs(burstVel.y) * 0.65f || burstVel.y > -0.22f);
            bool flickTriggered = burstFlickDisp >= 0.028f
                && burstFlickSpeed >= config.throwFlickSpeedThreshold
                && flickDirOk;

            if (armState.armedPrimary && (palmTriggered || flickTriggered) && now >= nextThrowTime)
            {
                armState.armedPrimary = false;
                armState.lastTriggerTime = now;
                nextThrowTime = now + config.eventCooldown;
                OnThrow?.Invoke();
            }
            else if (!armState.armedPrimary &&
                     (latestPalmRate < config.throwPalmDeltaThreshold * 0.45f) &&
                     (latestSpeed < config.throwFlickSpeedThreshold * 0.45f || latestPalmRate <= -0.04f))
            {
                armState.armedPrimary = true;
                armState.rearmedTime = now;
            }
        }

        private static bool TryComputeThrowKinematics(
            HandTrackerState sampleState,
            HandTrackerState armState,
            out float burstPalmRate,
            out float burstRelGrowth,
            out float burstPalmDelta,
            out float burstFlickSpeed,
            out float burstFlickDisp,
            out float latestPalmRate,
            out float latestSpeed,
            out Vector2 burstVel)
        {
            burstPalmRate = 0f;
            burstRelGrowth = 0f;
            burstPalmDelta = 0f;
            burstFlickSpeed = 0f;
            burstFlickDisp = 0f;
            latestPalmRate = 0f;
            latestSpeed = 0f;
            burstVel = Vector2.zero;
            if (sampleState.samples.Count < 2) return false;

            HandSample[] arr = sampleState.samples.ToArray();
            int n = arr.Length;
            float lastDt = (float)(arr[n - 1].time - arr[n - 2].time);
            if (lastDt <= 0.0005f || lastDt > 0.30f) return false;

            Vector2 lastTipVel = (arr[n - 1].indexTip - arr[n - 2].indexTip) / lastDt;
            Vector2 lastPalmVel = (arr[n - 1].palmCenter - arr[n - 2].palmCenter) / lastDt;
            Vector2 lastVel = lastTipVel.sqrMagnitude >= lastPalmVel.sqrMagnitude ? lastTipVel : lastPalmVel;
            latestSpeed = lastVel.magnitude;
            latestPalmRate = (arr[n - 1].palmSize - arr[n - 2].palmSize) / lastDt;

            double minTime = Math.Max(arr[n - 1].time - 0.18, Math.Max(armState.lastTriggerTime, armState.rearmedTime));

            // 1. Forward push burst: track consecutive positive palm expansion ignoring prior pull-back.
            int palmStart = n - 1;
            for (int i = n - 1; i >= 1; i--)
            {
                if (arr[i - 1].time < minTime) break;
                float segDt = (float)(arr[i].time - arr[i - 1].time);
                if (segDt <= 0.0005f || segDt > 0.30f) break;

                float segPalmRate = (arr[i].palmSize - arr[i - 1].palmSize) / segDt;
                if (segPalmRate < 0.02f)
                {
                    if (palmStart == n - 1) palmStart = i - 1;
                    break;
                }
                palmStart = i - 1;
            }
            if (palmStart < n - 1)
            {
                float pDt = Mathf.Max(0.005f, (float)(arr[n - 1].time - arr[palmStart].time));
                burstPalmDelta = Mathf.Max(0f, arr[n - 1].palmSize - arr[palmStart].palmSize);
                float basePalm = Mathf.Max(0.04f, arr[palmStart].palmSize);
                burstPalmRate = Mathf.Max(latestPalmRate, burstPalmDelta / pDt);
                burstRelGrowth = burstPalmDelta / basePalm;
            }
            else if (latestPalmRate > 0f)
            {
                burstPalmDelta = Mathf.Max(0f, arr[n - 1].palmSize - arr[n - 2].palmSize);
                float basePalm = Mathf.Max(0.04f, arr[n - 2].palmSize);
                burstPalmRate = latestPalmRate;
                burstRelGrowth = burstPalmDelta / basePalm;
            }

            // 2. Quick flick burst: walk backward along consistent direction ignoring prior backswing wind-up.
            int flickStart = n - 1;
            for (int i = n - 1; i >= 1; i--)
            {
                if (arr[i - 1].time < minTime) break;
                float segDt = (float)(arr[i].time - arr[i - 1].time);
                if (segDt <= 0.0005f || segDt > 0.30f) break;

                Vector2 segTipV = (arr[i].indexTip - arr[i - 1].indexTip) / segDt;
                Vector2 segPalmV = (arr[i].palmCenter - arr[i - 1].palmCenter) / segDt;
                Vector2 segV = segTipV.sqrMagnitude >= segPalmV.sqrMagnitude ? segTipV : segPalmV;
                if (segV.magnitude < 0.06f || Vector2.Dot(segV, lastVel) <= 0f)
                {
                    if (flickStart == n - 1) flickStart = i - 1;
                    break;
                }
                flickStart = i - 1;
            }
            if (flickStart < n - 1)
            {
                float fDt = Mathf.Max(0.005f, (float)(arr[n - 1].time - arr[flickStart].time));
                Vector2 dTip = arr[n - 1].indexTip - arr[flickStart].indexTip;
                Vector2 dPalm = arr[n - 1].palmCenter - arr[flickStart].palmCenter;
                Vector2 net = dTip.sqrMagnitude >= dPalm.sqrMagnitude ? dTip : dPalm;
                burstVel = net / fDt;
                burstFlickDisp = net.magnitude;
                burstFlickSpeed = Mathf.Max(latestSpeed, burstFlickDisp / fDt);
            }
            else
            {
                burstVel = lastVel;
                burstFlickDisp = Mathf.Max((arr[n - 1].indexTip - arr[n - 2].indexTip).magnitude, (arr[n - 1].palmCenter - arr[n - 2].palmCenter).magnitude);
                burstFlickSpeed = latestSpeed;
            }

            return true;
        }

        private static bool TryComputeJumpKinematics(HandTrackerState state, out float burstUpVy, out float latestUpVy, out float risingDy)
        {
            burstUpVy = 0f;
            latestUpVy = 0f;
            risingDy = 0f;
            if (state.samples.Count < 2) return false;

            HandSample[] arr = state.samples.ToArray();
            int n = arr.Length;
            float lastDt = (float)(arr[n - 1].time - arr[n - 2].time);
            if (lastDt <= 0.0005f || lastDt > 0.30f) return false;

            float lastTipVy = (arr[n - 1].indexTip.y - arr[n - 2].indexTip.y) / lastDt;
            float lastPalmVy = (arr[n - 1].palmCenter.y - arr[n - 2].palmCenter.y) / lastDt;
            latestUpVy = Mathf.Max(lastTipVy, lastPalmVy);

            // Walk backward over the latest consecutive rising streak (tolerate up to 1 brief tracking jitter plateau
            // between rising segments while still breaking immediately on downward backswings or sustained pauses).
            int startIdx = n - 1;
            int jitterGapsUsed = 0;
            double minTime = Math.Max(arr[n - 1].time - 0.18, Math.Max(state.lastTriggerTime, state.rearmedTime));
            for (int i = n - 1; i >= 1; i--)
            {
                if (arr[i - 1].time < minTime) break;
                float segDt = (float)(arr[i].time - arr[i - 1].time);
                if (segDt <= 0.0005f || segDt > 0.30f) break;

                float tipVy = (arr[i].indexTip.y - arr[i - 1].indexTip.y) / segDt;
                float palmVy = (arr[i].palmCenter.y - arr[i - 1].palmCenter.y) / segDt;
                float segUp = Mathf.Max(tipVy, palmVy);
                if (segUp < 0.04f)
                {
                    if (jitterGapsUsed == 0 && segUp >= -0.12f && i >= 2 && arr[i - 2].time >= minTime)
                    {
                        float prevDt = (float)(arr[i - 1].time - arr[i - 2].time);
                        if (prevDt > 0.0005f && prevDt <= 0.30f)
                        {
                            float prevUp = Mathf.Max(
                                (arr[i - 1].indexTip.y - arr[i - 2].indexTip.y) / prevDt,
                                (arr[i - 1].palmCenter.y - arr[i - 2].palmCenter.y) / prevDt);
                            if (prevUp >= 0.12f)
                            {
                                jitterGapsUsed++;
                                startIdx = i - 1;
                                continue;
                            }
                        }
                    }
                    if (startIdx == n - 1) startIdx = i - 1;
                    break;
                }
                startIdx = i - 1;
            }

            if (startIdx >= n - 1)
            {
                float sTipDy = arr[n - 1].indexTip.y - arr[n - 2].indexTip.y;
                float sPalmDy = arr[n - 1].palmCenter.y - arr[n - 2].palmCenter.y;
                risingDy = Mathf.Max(0f, Mathf.Max(sTipDy, sPalmDy));
                float sDx = Mathf.Max(Mathf.Abs(arr[n - 1].indexTip.x - arr[n - 2].indexTip.x), Mathf.Abs(arr[n - 1].palmCenter.x - arr[n - 2].palmCenter.x));
                if (risingDy < sDx * 0.55f) risingDy = 0f;
                burstUpVy = latestUpVy;
                return true;
            }

            float totalDt = Mathf.Max(0.005f, (float)(arr[n - 1].time - arr[startIdx].time));
            float tipDy = arr[n - 1].indexTip.y - arr[startIdx].indexTip.y;
            float palmDy = arr[n - 1].palmCenter.y - arr[startIdx].palmCenter.y;
            risingDy = Mathf.Max(0f, Mathf.Max(tipDy, palmDy));
            float streakDx = Mathf.Max(Mathf.Abs(arr[n - 1].indexTip.x - arr[startIdx].indexTip.x), Mathf.Abs(arr[n - 1].palmCenter.x - arr[startIdx].palmCenter.x));
            if (risingDy < streakDx * 0.55f) risingDy = 0f;
            burstUpVy = Mathf.Max(latestUpVy, risingDy / totalDt);
            return true;
        }

        private void EvaluateJumpFromVelocity(HandTrackerState state, float burstUpVy, float latestUpVy, float risingDy, double now)
        {
            const float MinJumpDisplacement = 0.024f;
            if (state.armedPrimary && burstUpVy >= config.jumpVelocityThreshold && risingDy >= MinJumpDisplacement && now >= nextJumpTime)
            {
                state.armedPrimary = false;
                state.lastTriggerTime = now;
                nextJumpTime = now + config.eventCooldown;
                if (CanTriggerAirJump)
                {
                    OnDoubleJump?.Invoke();
                }
                else
                {
                    OnJump?.Invoke();
                }
            }
            else if (!state.armedPrimary && (latestUpVy <= config.jumpRearmVelocity || burstUpVy <= config.jumpRearmVelocity))
            {
                state.armedPrimary = true;
                state.rearmedTime = now;
            }
        }

        private void SuppressActionGestures(double now, double duration)
        {
            double until = now + duration;
            if (nextJumpTime < until) nextJumpTime = until;
            if (nextThrowTime < until) nextThrowTime = until;
            leftState.rearmedTime = now;
            rightState.rearmedTime = now;
        }

        public static bool IsClosedFist(ARHandData hand)
        {
            if (!hand.IsValid || hand.openPalm) return false;
            if (hand.closedFist) return true;
            if (hand.landmarks == null || hand.landmarks.Length < 21) return false;

            Vector2 wrist = hand.landmarks[0];
            float palmRef = Vector2.Distance(wrist, hand.landmarks[9]);
            if (palmRef < 0.02f) return false;

            int curled = 0;
            int[] tips = { 8, 12, 16, 20 };
            int[] pips = { 6, 10, 14, 18 };
            int[] mcps = { 5, 9, 13, 17 };
            for (int i = 0; i < 4; i++)
            {
                float dTip = Vector2.Distance(wrist, hand.landmarks[tips[i]]);
                float dPip = Vector2.Distance(wrist, hand.landmarks[pips[i]]);
                float dMcpTip = Vector2.Distance(hand.landmarks[mcps[i]], hand.landmarks[tips[i]]);
                if (dTip <= dPip * 1.05f || dMcpTip <= palmRef * 0.65f) curled++;
            }

            bool thumbIn =
                Vector2.Distance(hand.landmarks[4], hand.landmarks[9]) < palmRef * 0.95f ||
                Vector2.Distance(hand.landmarks[4], hand.landmarks[17]) < palmRef * 1.10f ||
                Vector2.Distance(hand.landmarks[4], hand.landmarks[6]) < palmRef * 0.72f;
            return curled >= 4 && thumbIn;
        }

        private bool AreTwoHandsTouching()
        {
            if (!leftState.seenThisFrame || !rightState.seenThisFrame) return false;
            var left = leftState.latestHand;
            var right = rightState.latestHand;
            if (!left.IsValid || !right.IsValid) return false;

            float avgPalm = Mathf.Max(0.055f, 0.5f * (left.palmSize + right.palmSize));
            float indexTipDist = Vector2.Distance(left.GetLandmark(8), right.GetLandmark(8));
            float middleTipDist = Vector2.Distance(left.GetLandmark(12), right.GetLandmark(12));
            float thumbTipDist = Vector2.Distance(left.GetLandmark(4), right.GetLandmark(4));
            float palmDist = Vector2.Distance(left.palmCenter, right.palmCenter);

            float tipThresh = Mathf.Clamp(avgPalm * 0.78f, 0.055f, 0.145f);
            float palmThresh = Mathf.Clamp(avgPalm * 1.18f, 0.085f, 0.22f);
            float minTipDist = Mathf.Min(indexTipDist, Mathf.Min(middleTipDist, thumbTipDist));
            return minTipDist <= tipThresh || palmDist <= palmThresh;
        }

        private static float GetRecentDt(HandTrackerState state)
        {
            if (state.samples.Count < 2) return 0.033f;
            HandSample[] arr = state.samples.ToArray();
            float dt = (float)(arr[arr.Length - 1].time - arr[arr.Length - 2].time);
            return Mathf.Clamp(dt, 0.005f, 0.1f);
        }
    }

    public sealed class HandGestureDetector : MonoBehaviour, IGestureSource
    {
        [SerializeField] private ARGestureConfig config;

        private HandGestureAnalyzer analyzer;

        public event Action OnJump;
        public event Action OnDoubleJump;
        public event Action OnThrow;
        public event Action OnPause;
        public event Action OnResume;
        public event Action OnHaki;
        public event Action<ARQuizAnswer> OnQuizSelect;
        public event Action<bool> OnHandsVisibilityChanged;

        public ARGestureConfig Config => config;
        public bool HandsLost => analyzer != null && analyzer.HandsLost;
        public bool HasValidHands => analyzer != null && analyzer.HasValidHands;
        public bool AreHandsTouching => analyzer != null && analyzer.AreHandsTouching;
        public float HeadTiltNormalized => analyzer != null ? analyzer.HeadTiltNormalized : 0f;
        public float QuizProgressA => analyzer != null ? analyzer.QuizProgressA : 0f;
        public float QuizProgressB => analyzer != null ? analyzer.QuizProgressB : 0f;
        public bool IsQuizSelectionActive
        {
            get => analyzer != null && analyzer.IsQuizSelectionActive;
            set { EnsureAnalyzer(); analyzer.IsQuizSelectionActive = value; }
        }
        public bool CanTriggerAirJump
        {
            get => analyzer != null && analyzer.CanTriggerAirJump;
            set { if (analyzer != null) analyzer.CanTriggerAirJump = value; }
        }
        public bool CanTriggerHaki
        {
            get => analyzer == null || analyzer.CanTriggerHaki;
            set { EnsureAnalyzer(); analyzer.CanTriggerHaki = value; }
        }

        private void Awake()
        {
            EnsureAnalyzer();
        }

        public void SetConfig(ARGestureConfig cfg)
        {
            config = cfg;
            EnsureAnalyzer();
        }

        public void ResetDetector()
        {
            EnsureAnalyzer();
            analyzer.ResetState(Time.realtimeSinceStartupAsDouble);
        }

        public void FeedFrame(ARHandFrame frame, bool allowHandLostCheck, double sampleTimeOverride = -1.0)
        {
            EnsureAnalyzer();
            double sampleTime = sampleTimeOverride >= 0.0 ? sampleTimeOverride : Time.realtimeSinceStartupAsDouble;
            analyzer.ProcessFrame(frame, sampleTime, allowHandLostCheck);
        }

        public bool TryGetHandAnchor(ARHandSide logicalSide, int landmarkIndex, out Vector2 normalizedPos)
        {
            if (analyzer != null) return analyzer.TryGetHandAnchor(logicalSide, landmarkIndex, out normalizedPos);
            normalizedPos = Vector2.zero;
            return false;
        }

        private void EnsureAnalyzer()
        {
            if (analyzer != null) return;
            if (config == null) config = ScriptableObject.CreateInstance<ARGestureConfig>();
            config.LoadUserPreferences();
            analyzer = new HandGestureAnalyzer(config);
            analyzer.OnJump += () => OnJump?.Invoke();
            analyzer.OnDoubleJump += () => OnDoubleJump?.Invoke();
            analyzer.OnThrow += () => OnThrow?.Invoke();
            analyzer.OnPause += () => OnPause?.Invoke();
            analyzer.OnResume += () => OnResume?.Invoke();
            analyzer.OnHaki += () => OnHaki?.Invoke();
            analyzer.OnQuizSelect += answer => OnQuizSelect?.Invoke(answer);
            analyzer.OnHandsVisibilityChanged += visible => OnHandsVisibilityChanged?.Invoke(visible);
        }
    }
}
