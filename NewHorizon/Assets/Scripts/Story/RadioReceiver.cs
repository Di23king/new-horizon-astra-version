using UnityEngine;
using NewHorizon.Gathering;

namespace NewHorizon.Story
{
    public class RadioReceiver : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => "[E] Tune Radio Transceiver (Scan Frequencies)";

        public bool CanInteract(GameObject interactor) => true;

        public void Interact(GameObject interactor)
        {
            StoryManager.Instance?.TriggerRadioReception();
        }
    }
}
