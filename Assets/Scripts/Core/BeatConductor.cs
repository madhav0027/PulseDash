using System;
using UnityEngine;

namespace PulseDash
{
    [RequireComponent(typeof(AudioSource))]
    public class BeatConductor : MonoBehaviour
    {
        [SerializeField] private BeatMapSO beatMap;
        [SerializeField] private double startDelaySeconds = 0.25;

        public BeatMapSO CurrentBeatMap => beatMap;
        public float SecondsPerBeat { get; private set; }
        public float SongPositionSeconds { get; private set; }
        public float SongPositionInBeats { get; private set; }
        public bool IsPlaying { get; private set; }

        public event Action<int> OnBeat;
        public event Action OnRunComplete;

        private AudioSource _audioSource;
        private double _dspSongStartTime;
        private int _lastBeatIndex = -1;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            if (beatMap != null)
            {
                SecondsPerBeat = 60f / Mathf.Max(1f, beatMap.bpm);
                _audioSource.clip = beatMap.audioClip;
            }
        }

        public void StartTrack()
        {
            if (beatMap == null || beatMap.audioClip == null) return;

            SecondsPerBeat = 60f / Mathf.Max(1f, beatMap.bpm);
            _audioSource.clip = beatMap.audioClip;

            _dspSongStartTime = AudioSettings.dspTime + startDelaySeconds;
            _audioSource.PlayScheduled(_dspSongStartTime);

            _lastBeatIndex = -1;
            IsPlaying = true;
        }

        public void StopTrack()
        {
            _audioSource.Stop();
            IsPlaying = false;
        }

        private void Update()
        {
            if (!IsPlaying) return;

            double elapsed = AudioSettings.dspTime - _dspSongStartTime - beatMap.firstBeatOffsetSeconds;
            SongPositionSeconds = (float)Math.Max(0.0, elapsed);
            SongPositionInBeats = SongPositionSeconds / SecondsPerBeat;

            int currentBeatIndex = Mathf.FloorToInt(SongPositionInBeats);
            if (currentBeatIndex > _lastBeatIndex)
            {
                _lastBeatIndex = currentBeatIndex;
                OnBeat?.Invoke(currentBeatIndex);
            }

            if (SongPositionSeconds >= beatMap.runDurationSeconds)
            {
                IsPlaying = false;
                OnRunComplete?.Invoke();
            }
        }

        /// <summary>Returns distance in seconds from the nearest beat (0 = perfect).</summary>
        public float GetNearestBeatErrorSeconds()
        {
            float nearestBeat = Mathf.Round(SongPositionInBeats);
            return Mathf.Abs(SongPositionInBeats - nearestBeat) * SecondsPerBeat;
        }
    }
}
