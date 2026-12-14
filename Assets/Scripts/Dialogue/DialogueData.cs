using System;

namespace SecondHelping
{
    // Mirrors the JSON format in Resources/Dialogue. Field names must match the JSON keys
    // exactly, because JsonUtility maps by name. Missing keys fall back to default values.

    [Serializable]
    public class SceneData
    {
        public string id;
        public string background;
        public string start;
        public string nextScene;   // loaded when a node has no "next" and no choices
        public NodeData[] nodes;
    }

    [Serializable]
    public class NodeData
    {
        public string id;
        public string speaker;
        public string sprite;      // empty hides the character (narration)
        public string text;
        public string textSeen;    // short version, shown if this node was seen in an earlier night
        public string next;
        public string sfx;         // optional sound effect in Resources/Audio, played when the node appears
        public ChoiceData[] choices;

        // Ending: if endTitle is set, clicking past this node ends the night.
        public string endTitle;
        public string endText;
        public bool breaksLoop;    // true ending: the loop stops and the game resets fully
    }

    [Serializable]
    public class ChoiceData
    {
        public string text;
        public string action;      // listen, ask, useClue (label only, effects are data driven)
        public int cost;           // time tokens
        public Effects effects;
        public string giveClue;
        public string clueLabel;   // readable clue name for the HUD
        public string requiresClue;
        public string next;
    }

    [Serializable]
    public class Effects
    {
        public int calm;
        public int suspicion;
    }
}
