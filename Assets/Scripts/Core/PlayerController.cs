using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PulseDash
{
    public class PlayerController : MonoBehaviour
    {
        [Header("Lane Movement")]
        [SerializeField] private float laneWidth = 3f;
        [SerializeField] private float laneSnapSpeed = 16f;
        [SerializeField] private float maxBankAngle = 18f;

        [Header("Beat Dash")]
        [SerializeField] private BeatConductor beatConductor;
        [SerializeField] private float inputBufferSeconds = 0.10f;
        [SerializeField] private float perfectWindowSeconds = 0.11f;
        [SerializeField] private float dashBoostScale = 1.25f;

        public int CurrentLane { get; private set; } // -1, 0, 1
        public bool IsDashing => _dashVisualTimer > 0f;

        private float _bufferedDashTimer;
        private float _dashVisualTimer;
        private Vector3 _baseScale;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        private void Update()
        {
            ReadInput();
            UpdateLanePosition();
            UpdateDashBuffer();
        }

        private void ReadInput()
        {
            bool moveLeft = false;
            bool moveRight = false;
            bool dashPressed = false;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                moveLeft = kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame;
                moveRight = kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame;
                dashPressed = kb.spaceKey.wasPressedThisFrame;
            }
#else
            moveLeft = Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow);
            moveRight = Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow);
            dashPressed = Input.GetKeyDown(KeyCode.Space);
#endif

            if (moveLeft) CurrentLane = Mathf.Max(-1, CurrentLane - 1);
            if (moveRight) CurrentLane = Mathf.Min(1, CurrentLane + 1);
            if (dashPressed) _bufferedDashTimer = inputBufferSeconds;
        }

        private void UpdateLanePosition()
        {
            float targetX = CurrentLane * laneWidth;
            Vector3 pos = transform.position;
            float newX = Mathf.Lerp(pos.x, targetX, 1f - Mathf.Exp(-laneSnapSpeed * Time.deltaTime));
            pos.x = newX;
            transform.position = pos;

            // Tilt slightly into the turn for game feel
            float deltaX = targetX - newX;
            float targetRoll = Mathf.Clamp(-deltaX * maxBankAngle, -maxBankAngle, maxBankAngle);
            Quaternion targetRot = Quaternion.Euler(0f, 0f, targetRoll);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-14f * Time.deltaTime));
        }

        private void UpdateDashBuffer()
        {
            if (_bufferedDashTimer > 0f)
            {
                _bufferedDashTimer -= Time.deltaTime;
                TryConsumeDash();
            }

            if (_dashVisualTimer > 0f)
            {
                _dashVisualTimer -= Time.deltaTime;
                transform.localScale = Vector3.Lerp(_baseScale * dashBoostScale, _baseScale, 1f - (_dashVisualTimer / 0.15f));
            }
            else
            {
                transform.localScale = _baseScale;
            }
        }

        private void TryConsumeDash()
        {
            _bufferedDashTimer = 0f;
            _dashVisualTimer = 0.15f;

            if (beatConductor != null && beatConductor.IsPlaying)
            {
                float error = beatConductor.GetNearestBeatErrorSeconds();
                if (error <= perfectWindowSeconds)
                {
                    Debug.Log($"[PulseDash] PERFECT BEAT DASH (err: {error * 1000f:0}ms)");
                }
            }
        }
    }
}
