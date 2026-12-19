using UnityEngine;
using NewHorizon.Gathering;

namespace NewHorizon.Raft
{
    public class RaftSail : MonoBehaviour, IInteractable
    {
        [SerializeField] private float sailSpeed = 4.2f;
        [SerializeField] private float steerStepDegrees = 30f;

        private bool _sailOpen = true;
        private float _sailYaw;
        private RaftController _raft;

        public bool IsSailOpen => _sailOpen;
        public Vector3 SailDirectionWorld => transform.forward;
        public float SailSpeed => _sailOpen ? sailSpeed : 0f;

        public string InteractionPrompt => _sailOpen
            ? "[E] Furl Sail · [R] Rotate Sail Heading"
            : "[E] Open Sail (Catch Wind)";

        private void Awake()
        {
            _raft = GetComponentInParent<RaftController>();
        }

        public bool CanInteract(GameObject interactor) => true;

        public void Interact(GameObject interactor)
        {
            _sailOpen = !_sailOpen;
            if (_raft != null && _sailOpen && _raft.IsAnchored)
            {
                _raft.SetAnchored(false);
            }
        }

        public void RotateHeading()
        {
            _sailYaw = (_sailYaw + steerStepDegrees) % 360f;
            transform.localRotation = Quaternion.Euler(0f, _sailYaw, 0f);
        }
    }
}
