using UnityEngine;
using NewHorizon.Inventory;

namespace NewHorizon.Player
{
    public class PlayerHandsController : MonoBehaviour
    {
        [Header("Hand Pivots")]
        [SerializeField] private Transform leftArmPivot;
        [SerializeField] private Transform rightArmPivot;
        [SerializeField] private Material skinMaterial;
        [SerializeField] private Material sleeveMaterial;

        [Header("Procedural Motion")]
        [SerializeField] private float swayAmount = 0.015f;
        [SerializeField] private float swaySmooth = 10f;
        [SerializeField] private float swingDuration = 0.32f;

        private FirstPersonController _player;
        private Vector3 _baseLocalPos;
        private Vector2 _lookSway;
        private float _walkCycle;
        private float _swingTimer = -1f;
        private GameObject _heldVisualRoot;
        private string _currentHeldId;

        private void Awake()
        {
            _player = GetComponentInParent<FirstPersonController>();
            _baseLocalPos = transform.localPosition;

            if (leftArmPivot == null || rightArmPivot == null)
            {
                BuildProceduralHands();
            }
        }

        private void BuildProceduralHands()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (skinMaterial == null && urpLit != null)
            {
                skinMaterial = new Material(urpLit) { color = new Color(0.84f, 0.67f, 0.55f) };
            }
            if (sleeveMaterial == null && urpLit != null)
            {
                sleeveMaterial = new Material(urpLit) { color = new Color(0.18f, 0.28f, 0.36f) };
            }

            leftArmPivot = CreateArm("LeftArmPivot", new Vector3(-0.30f, -0.27f, 0.36f), new Vector3(8f, 12f, -6f));
            rightArmPivot = CreateArm("RightArmPivot", new Vector3(0.32f, -0.26f, 0.38f), new Vector3(10f, -10f, 6f));
        }

        private Transform CreateArm(string pivotName, Vector3 localPos, Vector3 localEuler)
        {
            var pivot = new GameObject(pivotName).transform;
            pivot.SetParent(transform, false);
            pivot.localPosition = localPos;
            pivot.localRotation = Quaternion.Euler(localEuler);

            // Forearm sleeve
            var forearm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            forearm.name = "Forearm";
            Destroy(forearm.GetComponent<Collider>());
            forearm.transform.SetParent(pivot, false);
            forearm.transform.localPosition = new Vector3(0f, -0.02f, -0.10f);
            forearm.transform.localRotation = Quaternion.Euler(82f, 0f, 0f);
            forearm.transform.localScale = new Vector3(0.085f, 0.16f, 0.085f);
            if (sleeveMaterial != null) forearm.GetComponent<Renderer>().sharedMaterial = sleeveMaterial;

            // Hand
            var hand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hand.name = "Hand";
            Destroy(hand.GetComponent<Collider>());
            hand.transform.SetParent(pivot, false);
            hand.transform.localPosition = new Vector3(0f, 0.0f, 0.08f);
            hand.transform.localScale = new Vector3(0.085f, 0.065f, 0.12f);
            if (skinMaterial != null) hand.GetComponent<Renderer>().sharedMaterial = skinMaterial;

            return pivot;
        }

        public void AddLookSway(Vector2 delta)
        {
            _lookSway += new Vector2(-delta.x, -delta.y) * swayAmount;
            _lookSway.x = Mathf.Clamp(_lookSway.x, -0.05f, 0.05f);
            _lookSway.y = Mathf.Clamp(_lookSway.y, -0.05f, 0.05f);
        }

        public void TriggerSwing()
        {
            if (_swingTimer < 0f)
            {
                _swingTimer = 0f;
            }
        }

        public void SetEquippedItem(ItemDefinition item)
        {
            string nextId = item != null ? item.itemId : string.Empty;
            if (_currentHeldId == nextId) return;
            _currentHeldId = nextId;

            if (_heldVisualRoot != null)
            {
                Destroy(_heldVisualRoot);
                _heldVisualRoot = null;
            }

            if (item == null || rightArmPivot == null) return;

            _heldVisualRoot = new GameObject($"Held_{item.itemId}");
            _heldVisualRoot.transform.SetParent(rightArmPivot, false);
            _heldVisualRoot.transform.localPosition = new Vector3(0f, 0.04f, 0.14f);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material woodMat = lit != null ? new Material(lit) { color = new Color(0.50f, 0.32f, 0.17f) } : null;
            Material metalMat = lit != null ? new Material(lit) { color = item.iconColor } : null;

            switch (item.toolType)
            {
                case ToolType.Hook:
                    AddPart(_heldVisualRoot, PrimitiveType.Cylinder, new Vector3(0, 0.12f, 0.04f), new Vector3(0.025f, 0.16f, 0.025f), Vector3.zero, woodMat);
                    AddPart(_heldVisualRoot, PrimitiveType.Cube, new Vector3(0, 0.28f, 0.09f), new Vector3(0.03f, 0.04f, 0.14f), new Vector3(25, 0, 0), metalMat);
                    AddPart(_heldVisualRoot, PrimitiveType.Cube, new Vector3(0, 0.24f, 0.15f), new Vector3(0.025f, 0.09f, 0.03f), new Vector3(-20, 0, 0), metalMat);
                    break;
                case ToolType.Axe:
                case ToolType.Pickaxe:
                case ToolType.Hammer:
                    AddPart(_heldVisualRoot, PrimitiveType.Cylinder, new Vector3(0, 0.14f, 0.02f), new Vector3(0.026f, 0.20f, 0.026f), Vector3.zero, woodMat);
                    Vector3 headSize = item.toolType == ToolType.Hammer
                        ? new Vector3(0.09f, 0.07f, 0.14f)
                        : (item.toolType == ToolType.Pickaxe ? new Vector3(0.035f, 0.045f, 0.22f) : new Vector3(0.03f, 0.10f, 0.14f));
                    AddPart(_heldVisualRoot, PrimitiveType.Cube, new Vector3(0, 0.30f, 0.05f), headSize, Vector3.zero, metalMat);
                    break;
                case ToolType.Spear:
                    AddPart(_heldVisualRoot, PrimitiveType.Cylinder, new Vector3(0, 0.08f, 0.18f), new Vector3(0.022f, 0.38f, 0.022f), new Vector3(72f, 0, 0), woodMat);
                    AddPart(_heldVisualRoot, PrimitiveType.Cube, new Vector3(0, 0.20f, 0.54f), new Vector3(0.035f, 0.02f, 0.11f), new Vector3(72f, 0, 0), metalMat);
                    break;
                case ToolType.Cup:
                    AddPart(_heldVisualRoot, PrimitiveType.Cylinder, new Vector3(0, 0.04f, 0.05f), new Vector3(0.08f, 0.06f, 0.08f), Vector3.zero, metalMat);
                    break;
                default:
                    AddPart(_heldVisualRoot, PrimitiveType.Cube, new Vector3(0, 0.04f, 0.06f), new Vector3(0.08f, 0.08f, 0.08f), new Vector3(12f, 20f, 0), metalMat);
                    break;
            }
        }

        private static void AddPart(GameObject parent, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _lookSway = Vector2.Lerp(_lookSway, Vector2.zero, 1f - Mathf.Exp(-swaySmooth * dt));

            float speed = _player != null ? _player.HorizontalSpeed : 0f;
            bool swimming = _player != null && _player.IsSwimming;

            if (speed > 0.25f)
            {
                _walkCycle += dt * (swimming ? 6.5f : 9.5f);
            }
            else
            {
                _walkCycle += dt * 1.8f; // Gentle idle breathing
            }

            float bobAmp = speed > 0.25f ? 0.018f : 0.004f;
            float bobX = Mathf.Cos(_walkCycle * 0.5f) * bobAmp;
            float bobY = Mathf.Sin(_walkCycle) * bobAmp;

            transform.localPosition = _baseLocalPos + new Vector3(_lookSway.x + bobX, _lookSway.y + bobY, 0f);

            if (rightArmPivot != null)
            {
                Quaternion baseRight = Quaternion.Euler(10f, -10f, 6f);
                if (_swingTimer >= 0f)
                {
                    _swingTimer += dt;
                    float t = Mathf.Clamp01(_swingTimer / swingDuration);
                    float swingCurve = Mathf.Sin(t * Mathf.PI);
                    rightArmPivot.localRotation = baseRight * Quaternion.Euler(swingCurve * 48f, -swingCurve * 22f, swingCurve * 14f);
                    if (_swingTimer >= swingDuration) _swingTimer = -1f;
                }
                else if (swimming)
                {
                    float stroke = Mathf.Sin(_walkCycle) * 26f;
                    rightArmPivot.localRotation = baseRight * Quaternion.Euler(stroke, 0f, 0f);
                }
                else
                {
                    rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, baseRight, 10f * dt);
                }
            }

            if (leftArmPivot != null)
            {
                Quaternion baseLeft = Quaternion.Euler(8f, 12f, -6f);
                if (swimming)
                {
                    float stroke = -Mathf.Sin(_walkCycle) * 26f;
                    leftArmPivot.localRotation = baseLeft * Quaternion.Euler(stroke, 0f, 0f);
                }
                else
                {
                    leftArmPivot.localRotation = Quaternion.Slerp(leftArmPivot.localRotation, baseLeft, 10f * dt);
                }
            }
        }
    }
}
