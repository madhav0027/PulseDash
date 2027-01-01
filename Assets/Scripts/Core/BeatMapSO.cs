using System;
using System.Collections.Generic;
using UnityEngine;

namespace PulseDash
{

    public enum SpawnType
    {
        HazardWall,
        BeatGate
    }

    [Serializable]
    public struct BeatEvent
    {
        public float beat;       // Exact beat index (e.g., 4.0, 4.5, 8.0)
        [Range(-1, 1)]
        public int lane;         
        public SpawnType type;
    }

    [CreateAssetMenu(fileName = "BeatMapSO", menuName = "Scriptable Objects/BeatMapSO")]
    public class BeatMapSO : ScriptableObject
    {
        public string trackTitle = "PulseDash Theme";
        public AudioClip audioClip;
        public float bpm = 120f;
        public float firstBeatOffsetSeconds = 0f;
        public float runDurationSeconds = 90f;
        public List<BeatEvent> events = new();
    }
}
