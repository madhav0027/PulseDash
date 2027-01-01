using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PulseDash
{
    public enum GameState
    {
        Ready,
        Playing,
        Finished
    }

    public class GameManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BeatConductor beatConductor;
        [SerializeField] private TrackSpawner trackSpawner;
        [SerializeField] private PlayerController player;

        [Header("Scoring")]
        [SerializeField] private int baseGatePoints = 250;
        [SerializeField] private int baseBeatSurvivalPoints = 50;
        [SerializeField] private float collisionBeatWindow = 0.22f;

        public GameState State { get; private set; } = GameState.Ready;
        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int MaxCombo { get; private set; }
        public int Multiplier => Combo >= 16 ? 4 : (Combo >= 6 ? 2 : 1);
        public string FinalRank { get; private set; } = "C";

        public event Action OnStateChanged;
        public event Action OnScoreChanged;

        private void OnEnable()
        {
            if (beatConductor != null)
            {
                beatConductor.OnBeat += HandleBeat;
                beatConductor.OnRunComplete += HandleRunComplete;
            }
        }

        private void OnDisable()
        {
            if (beatConductor != null)
            {
                beatConductor.OnBeat -= HandleBeat;
                beatConductor.OnRunComplete -= HandleRunComplete;
            }
        }

        public void StartRun()
        {
            Score = 0;
            Combo = 0;
            MaxCombo = 0;
            FinalRank = "C";
            State = GameState.Playing;

            if (trackSpawner != null) trackSpawner.ResetSpawner();
            if (beatConductor != null) beatConductor.StartTrack();

            OnStateChanged?.Invoke();
            OnScoreChanged?.Invoke();
        }

        private void Update()
        {
            if (State == GameState.Ready || State == GameState.Finished)
            {
                if (IsRestartPressed()) StartRun();
                return;
            }

            if (beatConductor == null || trackSpawner == null || player == null) return;

            if (trackSpawner.CheckCollisionAtBeat(
                player.CurrentLane,
                beatConductor.SongPositionInBeats,
                collisionBeatWindow,
                out SpawnType hitType))
            {
                if (hitType == SpawnType.BeatGate)
                {
                    Combo++;
                    if (Combo > MaxCombo) MaxCombo = Combo;
                    int dashBonus = player.IsDashing ? 2 : 1;
                    Score += baseGatePoints * Multiplier * dashBonus;
                }
                else
                {
                    // Booth rule: never end run early — reset combo/multiplier
                    Combo = 0;
                }

                OnScoreChanged?.Invoke();
            }
        }

        private void HandleBeat(int beatIndex)
        {
            if (State != GameState.Playing) return;
            Score += baseBeatSurvivalPoints * Multiplier;
            OnScoreChanged?.Invoke();
        }

        private void HandleRunComplete()
        {
            State = GameState.Finished;
            FinalRank = CalculateRank(Score);
            OnStateChanged?.Invoke();
            Debug.Log($"[PulseDash] RUN COMPLETE | Score: {Score} | MaxCombo: {MaxCombo} | Rank: {FinalRank}");
        }

        private string CalculateRank(int score)
        {
            if (score >= 45000) return "C9";
            if (score >= 32000) return "S";
            if (score >= 22000) return "A";
            if (score >= 12000) return "B";
            return "C";
        }

        private bool IsRestartPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Space);
#endif
        }
    }
}
