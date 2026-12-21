using System;
using UnityEngine;

namespace NordicPlatformer.ARGame
{
    public enum ARHandSide
    {
        Left = 0,
        Right = 1
    }

    public enum ARGestureType
    {
        None = 0,
        Jump = 1,
        DoubleJump = 2,
        Throw = 3,
        Pause = 4,
        Resume = 5,
        QuizLeft = 6,
        QuizRight = 7,
        Haki = 8
    }

    [Serializable]
    public struct ARHeadData
    {
        public bool ok;
        public float x;
        public float y;
        public float tilt; // -1 (Left / A) .. +1 (Right / B)
    }

    [Serializable]
    public struct ARHandData
    {
        public ARHandSide side;
        public float score;
        public bool openPalm;
        public bool closedFist;
        public float palmSize;
        public Vector2 palmCenter;
        public Vector2[] landmarks;
        public float[] landmarkZ;

        public bool IsValid => landmarks != null && landmarks.Length >= 21;

        public Vector2 GetLandmark(int index)
        {
            if (landmarks == null || index < 0 || index >= landmarks.Length) return palmCenter;
            return landmarks[index];
        }
    }

    public sealed class ARHandFrame
    {
        public int seq;
        public double timestampSeconds;
        public bool cameraOk;
        public int width;
        public int height;
        public float fps;
        public bool mirror;
        public ARHeadData head;
        public ARHandData[] hands = Array.Empty<ARHandData>();

        public bool TryGetHand(ARHandSide side, out ARHandData hand)
        {
            if (hands != null)
            {
                for (int i = 0; i < hands.Length; i++)
                {
                    if (hands[i].side == side && hands[i].IsValid)
                    {
                        hand = hands[i];
                        return true;
                    }
                }
            }
            hand = default;
            return false;
        }
    }
}
