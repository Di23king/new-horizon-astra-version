using UnityEngine;
using UnityEngine.InputSystem;
using NewHorizon.Core;
using NewHorizon.Ocean;
using NewHorizon.Raft;
using NewHorizon.Survival;

namespace NewHorizon.Player
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(SurvivalStats))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;

        [Header("Camera & View")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private float lookSensitivity = 0.12f;
        [SerializeField] private float minPitch = -82f;
        [SerializeField] private float maxPitch = 82f;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 4.5f;
        [SerializeField] private float sprintSpeed = 7.2f;
        [SerializeField] private float crouchSpeed = 2.6f;
        [SerializeField] private float swimSpeed = 3.8f;
        [SerializeField] private float fastSwimSpeed = 5.6f;
        [SerializeField] private float groundAcceleration = 16f;
        [SerializeField] private float airAcceleration = 6f;
        [SerializeField] private float jumpHeight = 1.35f;
        [SerializeField] private float gravity = -20f;

        [Header("Crouch")]
        [SerializeField] private float standingHeight = 1.8f;
        [SerializeField] private float crouchingHeight = 1.1f;
        [SerializeField] private float standingEyeY = 1.62f;
        [SerializeField] private float crouchingEyeY = 0.96f;

        [Header("Headbob")]
        [SerializeField] private float headbobFrequency = 9.5f;
        [SerializeField] private float headbobAmplitude = 0.035f;

        public bool IsGrounded => _isGrounded;
        public bool IsSwimming { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsOnRaft => _activeRaft != null;
        public float HorizontalSpeed => new Vector3(_horizontalVelocity.x, 0f, _horizontalVelocity.z).magnitude;

        private CharacterController _cc;
        private SurvivalStats _stats;
        private PlayerHandsController _hands;

        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _jumpAction;
        private InputAction _sprintAction;
        private InputAction _crouchAction;
        private InputAction _primaryAction;
        private InputAction _pauseAction;

        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private float _pitch;
        private float _headbobTimer;
        private bool _isGrounded;
        private RaftController _activeRaft;
        private Vector3 _basePivotLocalPos;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _stats = GetComponent<SurvivalStats>();
            _hands = GetComponentInChildren<PlayerHandsController>();

            if (cameraPivot == null && Camera.main != null)
            {
                cameraPivot = Camera.main.transform;
            }
            if (cameraPivot != null)
            {
                _basePivotLocalPos = cameraPivot.localPosition;
            }

            SetupInputActions();
        }

        private void OnEnable()
        {
            EnableInputActions(true);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnDisable()
        {
            EnableInputActions(false);
        }

        private void SetupInputActions()
        {
            if (inputActions != null)
            {
                var map = inputActions.FindActionMap("Player", false);
                if (map != null)
                {
                    _moveAction = map.FindAction("Move");
                    _lookAction = map.FindAction("Look");
                    _jumpAction = map.FindAction("Jump");
                    _sprintAction = map.FindAction("Sprint");
                    _crouchAction = map.FindAction("Crouch");
                    _primaryAction = map.FindAction("PrimaryAction");
                    _pauseAction = map.FindAction("Pause");
                }
            }

            // Fallback procedural bindings if InputActionAsset was not assigned in Inspector
            if (_moveAction == null)
            {
                _moveAction = new InputAction("Move", InputActionType.Value);
                _moveAction.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/w")
                    .With("Down", "<Keyboard>/s")
                    .With("Left", "<Keyboard>/a")
                    .With("Right", "<Keyboard>/d");
            }
            if (_lookAction == null)
            {
                _lookAction = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
            }
            if (_jumpAction == null)
            {
                _jumpAction = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            }
            if (_sprintAction == null)
            {
                _sprintAction = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            }
            if (_crouchAction == null)
            {
                _crouchAction = new InputAction("Crouch", InputActionType.Button, "<Keyboard>/leftCtrl");
            }
            if (_primaryAction == null)
            {
                _primaryAction = new InputAction("PrimaryAction", InputActionType.Button, "<Mouse>/leftButton");
            }
            if (_pauseAction == null)
            {
                _pauseAction = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            }
        }

        private void EnableInputActions(bool enable)
        {
            InputAction[] all = { _moveAction, _lookAction, _jumpAction, _sprintAction, _crouchAction, _primaryAction, _pauseAction };
            foreach (var action in all)
            {
                if (action == null) continue;
                if (enable) action.Enable();
                else action.Disable();
            }
        }

        private void Update()
        {
            if (_pauseAction != null && _pauseAction.WasPressedThisFrame())
            {
                GameManager.Instance?.TogglePause();
            }

            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
            if (_stats != null && _stats.IsDead) return;
            if (Cursor.lockState != CursorLockMode.Locked) return;

            ApplyRaftPlatformDelta();
            HandleLook();
            HandleMovement();
            HandlePrimaryAction();
            UpdateCameraAndHeadbob();
        }

        private void ApplyRaftPlatformDelta()
        {
            if (_activeRaft == null) return;
            if (_activeRaft.FrameDeltaPosition.sqrMagnitude > 0f)
            {
                _cc.Move(_activeRaft.FrameDeltaPosition);
            }
        }

        private void HandleLook()
        {
            Vector2 lookInput = _lookAction != null ? _lookAction.ReadValue<Vector2>() : Vector2.zero;
            float userSens = GameManager.Instance != null ? GameManager.Instance.MouseSensitivity : 1.0f;

            float yawDelta = lookInput.x * lookSensitivity * userSens;
            float pitchDelta = lookInput.y * lookSensitivity * userSens;

            transform.Rotate(Vector3.up, yawDelta);
            _pitch = Mathf.Clamp(_pitch - pitchDelta, minPitch, maxPitch);

            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            if (_hands != null)
            {
                _hands.AddLookSway(lookInput * (lookSensitivity * userSens));
            }
        }

        private void HandleMovement()
        {
            Vector2 moveInput = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            bool wantsSprint = _sprintAction != null && _sprintAction.IsPressed() && moveInput.y > 0.1f;
            bool crouchToggle = _crouchAction != null && _crouchAction.IsPressed();
            bool jumpPressed = _jumpAction != null && _jumpAction.WasPressedThisFrame();

            OceanSurface ocean = OceanSurface.Instance;
            float waterHeight = ocean != null ? ocean.GetWaveHeight(transform.position) : -100f;
            bool submerged = transform.position.y + 0.9f < waterHeight && _activeRaft == null;
            IsSwimming = submerged;

            if (IsSwimming)
            {
                IsCrouching = false;
                IsSprinting = wantsSprint && _stats.CanSprint && _stats.ConsumeSprintStamina(Time.deltaTime, true);
                float targetSpeed = IsSprinting ? fastSwimSpeed : swimSpeed;

                Vector3 camForward = cameraPivot != null ? cameraPivot.forward : transform.forward;
                Vector3 camRight = cameraPivot != null ? cameraPivot.right : transform.right;
                Vector3 swimDir = (camForward * moveInput.y + camRight * moveInput.x);
                if (swimDir.sqrMagnitude > 1f) swimDir.Normalize();

                _horizontalVelocity = Vector3.Lerp(_horizontalVelocity, new Vector3(swimDir.x, 0f, swimDir.z) * targetSpeed, 6f * Time.deltaTime);

                // Buoyancy toward water surface while allowing diving/climbing onto raft
                float surfaceTargetY = waterHeight - 1.05f;
                float buoyVel = (surfaceTargetY - transform.position.y) * 5.5f;
                if (jumpPressed)
                {
                    // Boost upward to climb back onto the raft deck
                    _verticalVelocity = 6.2f;
                }
                else
                {
                    _verticalVelocity = Mathf.Lerp(_verticalVelocity, buoyVel + swimDir.y * targetSpeed * 0.6f, 6f * Time.deltaTime);
                }

                _cc.Move((_horizontalVelocity + Vector3.up * _verticalVelocity) * Time.deltaTime);
                _isGrounded = false;
                return;
            }

            IsCrouching = crouchToggle;
            IsSprinting = !IsCrouching && wantsSprint && _stats.CanSprint && _stats.ConsumeSprintStamina(Time.deltaTime, false);

            float moveSpeed = IsCrouching ? crouchSpeed : (IsSprinting ? sprintSpeed : walkSpeed);
            Vector3 desiredDir = (transform.right * moveInput.x + transform.forward * moveInput.y);
            if (desiredDir.sqrMagnitude > 1f) desiredDir.Normalize();

            float accel = _isGrounded ? groundAcceleration : airAcceleration;
            _horizontalVelocity = Vector3.Lerp(_horizontalVelocity, desiredDir * moveSpeed, 1f - Mathf.Exp(-accel * Time.deltaTime));

            if (_isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2.5f;
            }

            if (_isGrounded && jumpPressed && !IsCrouching)
            {
                if (_stats == null || _stats.ConsumeJumpStamina())
                {
                    _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    _isGrounded = false;
                }
            }

            _verticalVelocity += gravity * Time.deltaTime;
            Vector3 frameMove = (_horizontalVelocity + Vector3.up * _verticalVelocity) * Time.deltaTime;
            CollisionFlags flags = _cc.Move(frameMove);
            _isGrounded = (flags & CollisionFlags.Below) != 0;

            DetectRaftBelow();
        }

        private void DetectRaftBelow()
        {
            if (!_isGrounded)
            {
                _activeRaft = null;
                return;
            }

            Vector3 rayOrigin = transform.position + Vector3.up * 0.35f;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 1.25f))
            {
                _activeRaft = hit.collider.GetComponentInParent<RaftController>();
            }
            else
            {
                _activeRaft = null;
            }
        }

        private void HandlePrimaryAction()
        {
            if (_primaryAction != null && _primaryAction.WasPressedThisFrame())
            {
                _hands?.TriggerSwing();
            }
        }

        private void UpdateCameraAndHeadbob()
        {
            float targetHeight = IsCrouching ? crouchingHeight : standingHeight;
            _cc.height = Mathf.Lerp(_cc.height, targetHeight, 10f * Time.deltaTime);
            _cc.center = new Vector3(0f, _cc.height * 0.5f, 0f);

            if (cameraPivot == null) return;

            float targetEyeY = IsCrouching ? crouchingEyeY : standingEyeY;
            float bobOffset = 0f;

            if (_isGrounded && HorizontalSpeed > 0.25f)
            {
                float speedScale = IsSprinting ? 1.35f : (IsCrouching ? 0.65f : 1f);
                _headbobTimer += Time.deltaTime * headbobFrequency * speedScale;
                bobOffset = Mathf.Sin(_headbobTimer) * headbobAmplitude * speedScale;
            }
            else
            {
                _headbobTimer = 0f;
            }

            float currentY = Mathf.Lerp(_basePivotLocalPos.y, targetEyeY, 10f * Time.deltaTime);
            _basePivotLocalPos = new Vector3(0f, currentY, 0f);
            cameraPivot.localPosition = _basePivotLocalPos + new Vector3(0f, bobOffset, 0f);
        }
    }
}
