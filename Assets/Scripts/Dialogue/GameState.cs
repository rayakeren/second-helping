using System.Collections.Generic;
using UnityEngine;

namespace SecondHelping
{
    // Meters reset every night. Clues and seen nodes persist across nights (the meta-progression).
    public class GameState
    {
        public const int MaxMeter = 10;
        public const int StartCalm = 7;
        public const int StartSuspicion = 2;
        public const int StartTime = 6;
        public const int MaxClues = 4;

        public int Night { get; private set; }
        public int Calm { get; private set; }
        public int Suspicion { get; private set; }
        public int Time { get; private set; }

        readonly List<string> clueIds = new();
        readonly Dictionary<string, string> clueLabels = new();
        readonly HashSet<string> seenNodes = new();

        public int ClueCount => clueIds.Count;
        public bool Collapsed => Calm <= 0;
        public bool Expelled => Suspicion >= MaxMeter;

        public void StartNight()
        {
            Night++;
            Calm = StartCalm;
            Suspicion = StartSuspicion;
            Time = StartTime;
        }

        // Full reset after the true ending.
        public void ResetAll()
        {
            Night = 0;
            clueIds.Clear();
            clueLabels.Clear();
            seenNodes.Clear();
        }

        public bool HasClue(string id) => !string.IsNullOrEmpty(id) && clueIds.Contains(id);

        public bool HasSeen(string key) => seenNodes.Contains(key);
        public void MarkSeen(string key) => seenNodes.Add(key);

        public bool CanAfford(ChoiceData choice) => choice.cost <= Time;

        // Applies cost, meter effects and clue. Returns the label of a newly gained clue, or null.
        public string Apply(ChoiceData choice)
        {
            Time = Mathf.Max(0, Time - choice.cost);
            if (choice.effects != null)
            {
                Calm = Mathf.Clamp(Calm + choice.effects.calm, 0, MaxMeter);
                Suspicion = Mathf.Clamp(Suspicion + choice.effects.suspicion, 0, MaxMeter);
            }

            if (string.IsNullOrEmpty(choice.giveClue) || HasClue(choice.giveClue) || clueIds.Count >= MaxClues)
                return null;

            string label = string.IsNullOrEmpty(choice.clueLabel) ? choice.giveClue : choice.clueLabel;
            clueIds.Add(choice.giveClue);
            clueLabels[choice.giveClue] = label;
            return label;
        }

        public IEnumerable<string> ClueLabels()
        {
            foreach (var id in clueIds) yield return clueLabels[id];
        }
    }
}
