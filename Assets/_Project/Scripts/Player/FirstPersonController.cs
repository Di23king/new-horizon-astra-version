using UnityEngine;
using UnityEngine.InputSystem;

namespace NewHorizon.Player
{
    /// <summary>
    /// Контроллер игрока от первого лица (New Input System):
    /// ходьба (WASD), бег (Shift), прыжок (Space), гравитация, coyote time, jump buffer.
    /// Действия создаются в коде — ассет .inputactions появится на Этапе 3 для ребиндинга.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Скорости")]
        [SerializeField] float walkSpeed = 4f;
        [SerializeField] float runSpeed = 7f;

        [Header("Прыжок и гравитация")]
        [SerializeField] float jumpVelocity = 7f;
        [SerializeField] float gravity = -18f;
        [SerializeField] float groundedStick = -2f;

        [Header("Комфорт ввода")]
        [SerializeField] float coyoteTime = 0.1f;
        [SerializeField] float jumpBufferTime = 0.12f;

        CharacterController _controller;
        Vector3 _verticalVelocity;
        float _coyoteCounter;
        float _jumpBufferCounter;

        InputAction _move;
        InputAction _jump;
        InputAction _sprint;

        public bool IsGrounded { get; private set; }
        public bool IsSprinting { get; private set; }

        void Awake()
        {
            _controller = GetComponent<CharacterController>();
            BuildActions();
        }

        void OnEnable()
        {
            _move?.Enable();
            _jump?.Enable();
            _sprint?.Enable();
        }
        void OnDisable()
        {
            _move?.Disable();
            _jump?.Disable();
            _sprint?.Disable();
        }

        void OnDestroy()
        {
            _move?.Dispose();
            _jump?.Dispose();
            _sprint?.Dispose();
        }

        void BuildActions()
        {
            _move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");

            _jump = new InputAction("Jump", InputActionType.Button, binding: "<Keyboard>/space");
            _sprint = new InputAction("Sprint", InputActionType.Button, binding: "<Keyboard>/leftShift");
        }

        void Update()
        {
            float dt = Time.deltaTime;

            IsGrounded = _controller.isGrounded;
            if (IsGrounded)
            {
                _coyoteCounter = coyoteTime;
                if (_verticalVelocity.y < 0f) _verticalVelocity.y = groundedStick;
            }
            else
            {
                _coyoteCounter -= dt;
            }

            if (_jump.WasPressedThisFrame()) _jumpBufferCounter = jumpBufferTime;
            else _jumpBufferCounter -= dt;

            if (_jumpBufferCounter > 0f && _coyoteCounter > 0f)
            {
                _verticalVelocity.y = jumpVelocity;
                _jumpBufferCounter = 0f;
                _coyoteCounter = 0f;
            }

            Vector2 input = _move.ReadValue<Vector2>();
            IsSprinting = _sprint.IsPressed();
            float speed = IsSprinting ? runSpeed : walkSpeed;

            Vector3 horizontal = (transform.right * input.x + transform.forward * input.y) * speed;
            _verticalVelocity.y += gravity * dt;

            _controller.Move((horizontal + _verticalVelocity) * dt);
        }
    }
}
