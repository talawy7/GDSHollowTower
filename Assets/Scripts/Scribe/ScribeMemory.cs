// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// What the Scribe remembers (GDD 6.2). Stored inside save.json, so she
// remembers you after you close the game. Runs, wins, furthest floor and
// deaths by enemy are already in SaveData; this adds the rest.

using System;
using System.Collections.Generic;
using HollowTower.Core;

namespace HollowTower.Scribe
{
    public enum ScribeMood { Stranger, Wary, Interested, Ally, Worried }

    [Serializable]
    public class ScribeMemory
    {
        public int trust;
        public string mood = "Stranger";
        public string moodBeforeWorried = "Wary";
        public int earlyDeathStreak;           // deaths on the first floor in a row
        public bool reachedBoss;
        public bool lastRunWon;
        public int bestFloor;                  // furthest floor ever reached (5 = boss)
        public int lastRunFloor;               // floor reached last run (1-4, 5 = boss)
        public bool lastRunRecord;             // last run went further than ever before
        public string lastAnswer = "";         // "thanked" / "left" / "rude" / ""
        public int timesTalked;
        public int loreProgress;               // how much of the tower's story she has told
        public int storyProgress;              // how much of her own story she has told
        public int rudeCount;                  // times you were rude to her

        public List<KillCount> elementUse = new List<KillCount>();     // casts per element, all runs
        public List<KillCount> runElementUse = new List<KillCount>();  // casts this run
        public List<KillCount> lineLastSaid = new List<KillCount>();   // line id -> run number when said
        public List<KillCount> topicLastSaid = new List<KillCount>();  // topic -> run number when said

        public string pendingBoon = "";        // given in the Cell, starts with the next run
        public string pendingBoonEnemy = "";
        public string activeBoon = "";         // the boon of the run in progress
        public string activeBoonEnemy = "";
        public int lastBoonRun = -1;           // run number when she last gave one (one per run)

        public static int Get(List<KillCount> list, string id)
        {
            var e = list.Find(x => x.id == id);
            return e != null ? e.count : -1;
        }

        public static void Set(List<KillCount> list, string id, int value)
        {
            var e = list.Find(x => x.id == id);
            if (e == null) list.Add(e = new KillCount { id = id });
            e.count = value;
        }

        public static void Add(List<KillCount> list, string id, int amount)
        {
            var e = list.Find(x => x.id == id);
            if (e == null) list.Add(e = new KillCount { id = id });
            e.count += amount;
        }
    }
}
