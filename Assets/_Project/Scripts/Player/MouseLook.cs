using NewHorizon.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NewHorizon.Player
{
    /// <summary>
    /// Обзор мышью от первого лица: yaw — на тело игрока, pitch — на камеру.
    /// Стабильная камера: без тряски от волн и покачивания (по ТЗ).
    /// Чувствительность и инверсия Y берутся из GameSettings.
    /// Esc — освободить/захватить курсор.
    /// </summary>
    public class MouseLook : MonoBehaviour
    {
        [SerializeField] float pitchLimit = 85f;

        // Базовый масштаб: чувствительность 1.0 ≈ 0.18° на единицу движения мыши.
        const float BaseLookScale = 0.18f;

        Camera _camera;
        float _yaw;
        float _pitch;
        bool _cursorLocked = true;

        InputAction _look;

        void Awake()
        {
            _camera = GetComponentInChildren<Camera>();
            _look = new InputAction("Look", InputActionType.Value, expectedControlType: "Vector2");
            _look.AddBinding("<Mouse>/delta");
        }

        void OnEnable()
        {
            _look?.Enable();
            SetCursorLocked(true);
        }

        void OnDisable()
        {
            _look?.Disable();
            SetCursorLocked(false);
        }

        void OnDestroy() => _look?.Dispose();

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                SetCursorLocked(!_cursorLocked);

            if (!_cursorLocked || _camera == null) return;

            var settings = GameManager.Instance != null ? GameManager.Instance.Settings : null;
            float sensitivity = settings != null ? settings.mouseSensitivity : 1f;
            float invert = settings != null && settings.invertY ? -1f : 1f;

            Vector2 delta = _look.ReadValue<Vector2>();
            float scale = sensitivity * BaseLookScale;

            _yaw += delta.x * scale;
            _pitch += delta.y * scale * invert;
            _pitch = Mathf.Clamp(_pitch, -pitchLimit, pitchLimit);

            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            _camera.transform.localRotation = Quaternion.Euler(-_pitch, 0f, 0f);
        }

        void SetCursorLocked(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
