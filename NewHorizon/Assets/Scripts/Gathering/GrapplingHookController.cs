using UnityEngine;
using NewHorizon.Ocean;

namespace NewHorizon.Gathering
{
    public class GrapplingHookController : MonoBehaviour
    {
        [Header("Hook Parameters")]
        [SerializeField] private float maxRange = 28f;
        [SerializeField] private float throwSpeed = 34f;
        [SerializeField] private float retractSpeed = 24f;
        [SerializeField] private float catchRadius = 1.6f;

        private enum HookState { Idle, FlyingOut, Retracting }
        private HookState _state = HookState.Idle;

        private GameObject _hookHead;
        private LineRenderer _ropeLine;
        private Vector3 _hookPos;
        private Vector3 _hookVel;
        private float _traveled;
        private FloatingResource _caughtTarget;
        private Transform _cameraTransform;

        public bool IsBusy => _state != HookState.Idle;

        private void Awake()
        {
            _cameraTransform = Camera.main != null ? Camera.main.transform : transform;
            BuildHookVisuals();
        }

        private void BuildHookVisuals()
        {
            _hookHead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _hookHead.name = "GrappleHookProjectile";
            Destroy(_hookHead.GetComponent<Collider>());
            _hookHead.transform.localScale = Vector3.one * 0.18f;
            _hookHead.SetActive(false);

            var ropeGo = new GameObject("GrappleRopeLine");
            ropeGo.transform.SetParent(transform, false);
            _ropeLine = ropeGo.AddComponent<LineRenderer>();
            _ropeLine.positionCount = 2;
            _ropeLine.startWidth = 0.025f;
            _ropeLine.endWidth = 0.02f;
            Shader lit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (lit != null)
            {
                _ropeLine.material = new Material(lit) { color = new Color(0.76f, 0.67f, 0.48f) };
            }
            _ropeLine.enabled = false;
        }

        public void CastHook(Transform originCamera)
        {
            if (_state != HookState.Idle) return;
            _cameraTransform = originCamera != null ? originCamera : _cameraTransform;

            _hookPos = _cameraTransform.position + _cameraTransform.forward * 0.8f + _cameraTransform.right * 0.25f;
            _hookVel = (_cameraTransform.forward + Vector3.up * 0.14f).normalized * throwSpeed;
            _traveled = 0f;
            _caughtTarget = null;
            _state = HookState.FlyingOut;

            _hookHead.SetActive(true);
            _hookHead.transform.position = _hookPos;
            _ropeLine.enabled = true;
        }

        private void Update()
        {
            if (_state == HookState.Idle) return;

            Vector3 handOrigin = _cameraTransform.position + _cameraTransform.right * 0.28f - _cameraTransform.up * 0.22f;

            if (_state == HookState.FlyingOut)
            {
                _hookVel += Physics.gravity * 0.45f * Time.deltaTime;
                Vector3 step = _hookVel * Time.deltaTime;
                _hookPos += step;
                _traveled += step.magnitude;

                // Check for floating resource hits
                Collider[] hits = Physics.OverlapSphere(_hookPos, catchRadius);
                foreach (var col in hits)
                {
                    var fr = col.GetComponent<FloatingResource>();
                    if (fr != null && fr.CanInteract(gameObject))
                    {
                        _caughtTarget = fr;
                        _caughtTarget.StartHookPull(transform, retractSpeed);
                        _state = HookState.Retracting;
                        break;
                    }
                }

                float waterH = OceanSurface.Instance != null ? OceanSurface.Instance.GetWaveHeight(_hookPos) : 0f;
                if (_hookPos.y <= waterH)
                {
                    _hookPos.y = waterH;
                    _hookVel.y = 0f;
                    _hookVel *= 0.92f;
                }

                if (_traveled >= maxRange)
                {
                    _state = HookState.Retracting;
                }
            }
            else if (_state == HookState.Retracting)
            {
                Vector3 targetPos = _caughtTarget != null ? _caughtTarget.transform.position : handOrigin;
                if (_caughtTarget != null)
                {
                    _hookPos = _caughtTarget.transform.position;
                }
                else
                {
                    _hookPos = Vector3.MoveTowards(_hookPos, handOrigin, retractSpeed * Time.deltaTime);
                }

                if (_caughtTarget == null && Vector3.Distance(_hookPos, handOrigin) < 0.75f)
                {
                    FinishHook();
                    return;
                }
                if (_caughtTarget != null && Vector3.Distance(_caughtTarget.transform.position, transform.position) < 1.5f)
                {
                    FinishHook();
                    return;
                }
            }

            _hookHead.transform.position = _hookPos;
            _ropeLine.SetPosition(0, handOrigin);
            _ropeLine.SetPosition(1, _hookPos);
        }

        private void FinishHook()
        {
            _state = HookState.Idle;
            _caughtTarget = null;
            _hookHead.SetActive(false);
            _ropeLine.enabled = false;
        }
    }
}
