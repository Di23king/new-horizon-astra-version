using UnityEngine;
using NewHorizon.Gathering;

namespace NewHorizon.Raft
{
    public class RaftAnchor : MonoBehaviour, IInteractable
    {
        private RaftController _raft;

        public string InteractionPrompt => _raft != null && _raft.IsAnchored
            ? "[E] Raise Anchor (Resume Drift)"
            : "[E] Drop Anchor (Hold Position)";

        private void Awake()
        {
            _raft = GetComponentInParent<RaftController>();
        }

        public bool CanInteract(GameObject interactor) => _raft != null;

        public void Interact(GameObject interactor)
        {
            if (_raft == null) _raft = GetComponentInParent<RaftController>();
            if (_raft != null)
            {
                _raft.SetAnchored(!_raft.IsAnchored);
            }
        }
    }
}
