using System;
using System.Collections.Generic;
using UnityEngine;
using NewHorizon.Core;

namespace NewHorizon.Story
{
    public class StoryManager : MonoBehaviour
    {
        public static StoryManager Instance { get; private set; }

        [SerializeField] private int currentChapter = 1;

        private List<StoryChapterData> _chapters;
        private List<JournalEntryData> _allJournals;
        private List<RadioTransmissionData> _allTransmissions;

        private readonly HashSet<string> _discoveredJournals = new HashSet<string>();
        private readonly HashSet<string> _decodedTransmissions = new HashSet<string>();

        public int CurrentChapter => currentChapter;
        public bool CampaignCompleted { get; private set; }
        public IReadOnlyCollection<string> DiscoveredJournalIds => _discoveredJournals;
        public IReadOnlyCollection<string> DecodedTransmissionIds => _decodedTransmissions;
        public IReadOnlyList<JournalEntryData> AllJournals => _allJournals;
        public IReadOnlyList<RadioTransmissionData> AllTransmissions => _allTransmissions;

        public event Action OnStoryUpdated;
        public event Action<string> OnStoryNotification;

        public StoryChapterData ActiveChapterData
        {
            get
            {
                if (_chapters == null || _chapters.Count == 0) return null;
                int idx = Mathf.Clamp(currentChapter - 1, 0, _chapters.Count - 1);
                return _chapters[idx];
            }
        }

        private void Awake()
        {
            Instance = this;
            _chapters = StoryCampaignCatalog.BuildChapters();
            _allJournals = StoryCampaignCatalog.BuildJournals();
            _allTransmissions = StoryCampaignCatalog.BuildTransmissions();
        }

        public void DiscoverJournal(string journalId)
        {
            if (string.IsNullOrEmpty(journalId)) return;
            bool newlyAdded = _discoveredJournals.Add(journalId);

            JournalEntryData entry = _allJournals.Find(j => j.journalId == journalId);
            if (newlyAdded && entry != null)
            {
                OnStoryNotification?.Invoke($"Journal Found: {entry.title}");
            }

            if (journalId.StartsWith("j_haven_") && currentChapter <= 2)
            {
                SetChapter(3);
            }
            else if (journalId == "j_borealis_1" && currentChapter <= 3)
            {
                SetChapter(4);
            }
            else if (journalId == "j_aegis_1" && currentChapter <= 4)
            {
                SetChapter(5);
            }
            else if (journalId == "j_sanctuary_1")
            {
                CampaignCompleted = true;
                OnStoryNotification?.Invoke("CAMPAIGN COMPLETE: Welcome to Sanctuary Atoll!");
            }

            OnStoryUpdated?.Invoke();
        }

        public void TriggerRadioReception()
        {
            foreach (var tx in _allTransmissions)
            {
                if (tx.chapterNumber <= currentChapter && _decodedTransmissions.Add(tx.transmissionId))
                {
                    OnStoryNotification?.Invoke($"Radio Decoded [{tx.frequencyLabel}]: {tx.sender}");
                }
            }

            if (currentChapter == 1)
            {
                SetChapter(2);
            }
            OnStoryUpdated?.Invoke();
        }

        public void SetChapter(int chapter)
        {
            int clamped = Mathf.Clamp(chapter, 1, _chapters.Count);
            if (clamped > currentChapter)
            {
                currentChapter = clamped;
                OnStoryNotification?.Invoke($"{ActiveChapterData.chapterTitle}");
                OnStoryUpdated?.Invoke();
            }
        }

        public void LoadState(int chapter, List<string> journals, List<string> transmissions, bool completed)
        {
            currentChapter = Mathf.Clamp(chapter, 1, _chapters.Count);
            CampaignCompleted = completed;
            _discoveredJournals.Clear();
            if (journals != null) foreach (var j in journals) _discoveredJournals.Add(j);
            _decodedTransmissions.Clear();
            if (transmissions != null) foreach (var t in transmissions) _decodedTransmissions.Add(t);
            OnStoryUpdated?.Invoke();
        }
    }
}
