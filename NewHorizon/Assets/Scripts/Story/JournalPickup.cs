using UnityEngine;
using NewHorizon.Gathering;
using NewHorizon.Inventory;

namespace NewHorizon.Story
{
    public class JournalPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private string journalId;
        [SerializeField] private string promptTitle = "Expedition Journal";
        [SerializeField] private string bonusItemId;

        private bool _collected;

        public string InteractionPrompt => _collected ? string.Empty : $"[E] Read {promptTitle}";

        public void Configure(string id, string title, string bonusItem = null)
        {
            journalId = id;
            promptTitle = title;
            bonusItemId = bonusItem;
        }

        public bool CanInteract(GameObject interactor) => !_collected;

        public void Interact(GameObject interactor)
        {
            if (_collected) return;
            _collected = true;

            StoryManager.Instance?.DiscoverJournal(journalId);

            if (!string.IsNullOrEmpty(bonusItemId) && interactor != null)
            {
                interactor.GetComponent<InventorySystem>()?.AddItem(bonusItemId, 1);
            }

            gameObject.SetActive(false);
        }
    }
}
