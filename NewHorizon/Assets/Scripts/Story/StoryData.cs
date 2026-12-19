using System;
using System.Collections.Generic;
using UnityEngine;

namespace NewHorizon.Story
{
    [Serializable]
    public class JournalEntryData
    {
        public string journalId;
        public int chapterNumber;
        public string title;
        public string author;
        public string locationName;
        [TextArea(4, 10)] public string body;
    }

    [Serializable]
    public class RadioTransmissionData
    {
        public string transmissionId;
        public int chapterNumber;
        public string frequencyLabel;
        public string sender;
        [TextArea(3, 8)] public string transcript;
    }

    [Serializable]
    public class StoryChapterData
    {
        public int chapterNumber;
        public string chapterTitle;
        public string objectiveSummary;
        public string targetIslandId;
        public string targetIslandName;
        public Vector3 targetWorldPosition;
    }

    public static class StoryCampaignCatalog
    {
        public static List<StoryChapterData> BuildChapters() => new List<StoryChapterData>
        {
            new StoryChapterData
            {
                chapterNumber = 1,
                chapterTitle = "Chapter I: Adrift",
                objectiveSummary = "Gather drifting debris, build a Radio Transceiver, and sail NE toward Haven-4.",
                targetIslandId = "story_haven4",
                targetIslandName = "Abandoned Settlement: Haven-4",
                targetWorldPosition = new Vector3(95f, 0f, 85f)
            },
            new StoryChapterData
            {
                chapterNumber = 2,
                chapterTitle = "Chapter II: Ghost Harbour",
                objectiveSummary = "Search the flooded rooftops of Haven-4 for Expedition Journals.",
                targetIslandId = "story_haven4",
                targetIslandName = "Haven-4 Rooftops",
                targetWorldPosition = new Vector3(95f, 0f, 85f)
            },
            new StoryChapterData
            {
                chapterNumber = 3,
                chapterTitle = "Chapter III: The Sunken Array",
                objectiveSummary = "Sail NW to Relay Station Borealis and recover Relay Circuits.",
                targetIslandId = "story_borealis",
                targetIslandName = "Relay Station Borealis",
                targetWorldPosition = new Vector3(-135f, 0f, 165f)
            },
            new StoryChapterData
            {
                chapterNumber = 4,
                chapterTitle = "Chapter IV: Project Helios",
                objectiveSummary = "Explore Research Facility Aegis-9 in the deep south to uncover the truth.",
                targetIslandId = "story_aegis9",
                targetIslandName = "Research Facility Aegis-9",
                targetWorldPosition = new Vector3(160f, 0f, -190f)
            },
            new StoryChapterData
            {
                chapterNumber = 5,
                chapterTitle = "Chapter V: New Horizon",
                objectiveSummary = "Carry the Helios Beacon Core to Sanctuary Atoll.",
                targetIslandId = "story_sanctuary",
                targetIslandName = "Sanctuary Atoll",
                targetWorldPosition = new Vector3(0f, 0f, 320f)
            }
        };

        public static List<JournalEntryData> BuildJournals() => new List<JournalEntryData>
        {
            new JournalEntryData
            {
                journalId = "j_haven_1",
                chapterNumber = 2,
                title = "Seawall Breach Report",
                author = "Harbourmaster K. Lindqvist",
                locationName = "Haven-4 Settlement",
                body = "Day 42 after the Surge. The northern breakwater gave way at 03:00. Sea levels rose another four meters in six hours—far faster than any climate model predicted. We moved the remaining boats to the upper quay and marked the Borealis relay bearing."
            },
            new JournalEntryData
            {
                journalId = "j_haven_2",
                chapterNumber = 2,
                title = "Evacuation Manifest",
                author = "Dr. Mara Okafor",
                locationName = "Haven-4 Settlement",
                body = "Half the settlement departed aboard the freighter Aurora toward Sanctuary Atoll. The rest stayed to wait for Dr. Vance's team at Relay Station Borealis. If anyone finds this log: fresh water stills and crop plots on deck saved our lives."
            },
            new JournalEntryData
            {
                journalId = "j_borealis_1",
                chapterNumber = 3,
                title = "Encrypted Atmospheric Telemetry",
                author = "Signal Chief T. Sato",
                locationName = "Relay Station Borealis",
                body = "We finally decrypted Aegis-9's telemetry. The flooding wasn't ordinary warming alone—Project Helios attempted emergency albedo stabilization, but an unexpected resonance fractured arctic methane hydrates. The ocean swallowed 84% of coastal landmasses."
            },
            new JournalEntryData
            {
                journalId = "j_aegis_1",
                chapterNumber = 4,
                title = "Project Helios: Final Assessment",
                author = "Dr. Elena Vance",
                locationName = "Research Facility Aegis-9",
                body = "To whoever reaches Aegis-9: the catastrophe cannot be reversed overnight, yet the oceans are stabilizing. We encoded the coordinates of the last tectonic highland—Sanctuary Atoll—inside the Helios Beacon Core. Take it north. Rebuild responsibly."
            },
            new JournalEntryData
            {
                journalId = "j_sanctuary_1",
                chapterNumber = 5,
                title = "First Landfall",
                author = "Sanctuary Council",
                locationName = "Sanctuary Atoll",
                body = "Welcome to New Horizon. The Beacon Core is online, guiding surviving rafts from across the endless sea. Together we begin again."
            }
        };

        public static List<RadioTransmissionData> BuildTransmissions() => new List<RadioTransmissionData>
        {
            new RadioTransmissionData
            {
                transmissionId = "r_ch1",
                chapterNumber = 1,
                frequencyLabel = "121.5 MHz · Distress Loop",
                sender = "Automated Buoy Haven-4",
                transcript = "\"...automated coastal beacon Haven-4... seawalls compromised... survivors follow bearing northeast for salvage and dry shelter...\""
            },
            new RadioTransmissionData
            {
                transmissionId = "r_ch3",
                chapterNumber = 3,
                frequencyLabel = "148.2 MHz · Borealis Relay",
                sender = "Dr. Elena Vance",
                transcript = "\"If any vessel hears this—do not blame the ocean alone. Aegis-9 holds the Helios archive. Recover the Beacon Core and steer north to Sanctuary Atoll.\""
            },
            new RadioTransmissionData
            {
                transmissionId = "r_ch5",
                chapterNumber = 5,
                frequencyLabel = "162.0 MHz · Sanctuary Beacon",
                sender = "Sanctuary Atoll Harbour",
                transcript = "\"Signal confirmed! Helios Beacon Core locked. Drop anchor at the highland cove—you made it home, survivor.\""
            }
        };
    }
}
