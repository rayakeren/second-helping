using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SecondHelping
{
    // Reads scene JSON from Resources/Dialogue, shows it on the UI, and loops the night.
    // The UI references are wired by Tools > Second Helping > Build Dialogue Scene.
    public class DialogueRunner : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] string firstScene = "test_a";
        [SerializeField] List<Sprite> sprites = new();
        [SerializeField] float charsPerSecond = 45f;

        [Header("Scene")]
        [SerializeField] Image background;
        [SerializeField] Image character;

        [Header("Dialogue box")]
        [SerializeField] Button dialogueBox;
        [SerializeField] GameObject speakerPlate;
        [SerializeField] Text speakerText;
        [SerializeField] Text bodyText;
        [SerializeField] GameObject continueHint;

        [Header("Choices")]
        [SerializeField] RectTransform choiceContainer;
        [SerializeField] Button choiceTemplate;

        [Header("HUD")]
        [SerializeField] RectTransform calmFill;
        [SerializeField] RectTransform suspicionFill;
        [SerializeField] Text calmValue;
        [SerializeField] Text suspicionValue;
        [SerializeField] Text timeText;
        [SerializeField] Text cluesText;
        [SerializeField] Text nightText;
        [SerializeField] Text toastText;

        [Header("Ending")]
        [SerializeField] GameObject endingPanel;
        [SerializeField] Text endingTitle;
        [SerializeField] Text endingBody;
        [SerializeField] Button endingButton;
        [SerializeField] Text endingButtonLabel;

        [Header("Audio")]
        [SerializeField] string musicClip = "Music_CandlelitMansion";
        [SerializeField] string clickClip = "SFX_Click";
        [SerializeField, Range(0f, 1f)] float musicVolume = 0.35f;
        [SerializeField, Range(0f, 1f)] float effectsVolume = 0.9f;

        readonly GameState state = new();
        readonly Dictionary<string, SceneData> sceneCache = new();
        readonly Dictionary<string, Sprite> spriteLookup = new();
        readonly Dictionary<string, NodeData> nodes = new();
        readonly List<GameObject> spawnedChoices = new();

        string sceneId;
        SceneData scene;
        NodeData node;
        string fullText;
        bool isTyping;
        bool waitingForChoice;
        bool restartFully;
        Coroutine typing;
        Coroutine toast;
        GameAudio sound;

        void Awake()
        {
            sound = new GameAudio(gameObject, musicVolume, effectsVolume);

            foreach (var s in sprites)
                if (s != null) spriteLookup[s.name] = s;

            dialogueBox.onClick.AddListener(OnDialogueClicked);
            endingButton.onClick.AddListener(OnEndingButton);
            choiceTemplate.gameObject.SetActive(false);
            toastText.gameObject.SetActive(false);
        }

        void Start()
        {
            sound.PlayMusic(musicClip);
            StartNight();
        }

        void StartNight()
        {
            sound.StopEffects();
            state.StartNight();
            endingPanel.SetActive(false);
            RefreshHud();
            LoadScene(firstScene);
        }

        void LoadScene(string id)
        {
            scene = GetScene(id);
            if (scene == null) return;

            sceneId = id;
            nodes.Clear();
            foreach (var n in scene.nodes) nodes[n.id] = n;

            SetBackground(scene.background);
            ShowNode(string.IsNullOrEmpty(scene.start) ? scene.nodes[0].id : scene.start);
        }

        SceneData GetScene(string id)
        {
            if (sceneCache.TryGetValue(id, out var cached)) return cached;

            var asset = Resources.Load<TextAsset>("Dialogue/" + id);
            if (asset == null)
            {
                Debug.LogError($"Dialogue file not found: Resources/Dialogue/{id}.json");
                return null;
            }

            var data = JsonUtility.FromJson<SceneData>(asset.text);
            if (data == null || data.nodes == null || data.nodes.Length == 0)
            {
                Debug.LogError($"Dialogue file has no nodes: {id}.json");
                return null;
            }

            sceneCache[id] = data;
            return data;
        }

        void ShowNode(string id)
        {
            if (!nodes.TryGetValue(id, out node))
            {
                Debug.LogError($"Node '{id}' not found in scene '{sceneId}'");
                return;
            }

            string key = sceneId + "/" + node.id;
            bool seenBefore = state.HasSeen(key);
            state.MarkSeen(key);
            sound.PlayEffect(node.sfx);

            bool hasSpeaker = !string.IsNullOrEmpty(node.speaker);
            speakerPlate.SetActive(hasSpeaker);
            speakerText.text = node.speaker;
            SetCharacter(node.sprite);

            ClearChoices();
            string text = seenBefore && !string.IsNullOrEmpty(node.textSeen) ? node.textSeen : node.text;
            StartTyping(text ?? "");
        }

        void StartTyping(string text)
        {
            if (typing != null) StopCoroutine(typing);
            fullText = text;
            continueHint.SetActive(false);
            typing = StartCoroutine(TypeText());
        }

        IEnumerator TypeText()
        {
            isTyping = true;
            float shown = 0f;
            while (shown < fullText.Length)
            {
                shown += charsPerSecond * UnityEngine.Time.deltaTime;
                bodyText.text = fullText.Substring(0, Mathf.Min(fullText.Length, (int)shown));
                yield return null;
            }
            FinishTyping();
        }

        void FinishTyping()
        {
            if (typing != null) StopCoroutine(typing);
            typing = null;
            isTyping = false;
            bodyText.text = fullText;

            if (node.choices != null && node.choices.Length > 0)
                ShowChoices();
            else
                continueHint.SetActive(true);
        }

        void OnDialogueClicked()
        {
            if (isTyping) { FinishTyping(); return; }
            if (waitingForChoice || endingPanel.activeSelf) return;
            Advance();
        }

        // Moves past the current node: ending, next node, or next scene.
        void Advance()
        {
            if (!string.IsNullOrEmpty(node.endTitle))
            {
                EndNight(node.endTitle, node.endText, node.breaksLoop);
                return;
            }
            if (!string.IsNullOrEmpty(node.next))
            {
                ShowNode(node.next);
                return;
            }
            if (!string.IsNullOrEmpty(scene.nextScene))
            {
                LoadScene(scene.nextScene);
                return;
            }
            Debug.LogWarning($"Node '{node.id}' in '{sceneId}' has no next, no choices, no ending and the scene has no nextScene.");
        }

        void ShowChoices()
        {
            waitingForChoice = true;
            foreach (var choice in node.choices)
            {
                // Clue-locked choices stay hidden until the clue is known (possibly from an earlier night).
                if (!string.IsNullOrEmpty(choice.requiresClue) && !state.HasClue(choice.requiresClue))
                    continue;

                var button = Instantiate(choiceTemplate, choiceContainer);
                button.gameObject.SetActive(true);
                spawnedChoices.Add(button.gameObject);

                bool affordable = state.CanAfford(choice);
                string label = choice.text;
                if (choice.cost > 0) label += $"  (-{choice.cost} waktu)";
                if (!affordable) label += "  [waktu habis]";
                button.GetComponentInChildren<Text>().text = label;
                button.interactable = affordable;

                var picked = choice;
                button.onClick.AddListener(() => OnChoicePicked(picked));
            }
        }

        void OnChoicePicked(ChoiceData choice)
        {
            ClearChoices();
            sound.PlayEffect(clickClip, 0.6f);

            string newClue = state.Apply(choice);
            RefreshHud();
            if (newClue != null) ShowToast("Petunjuk baru: " + newClue);

            if (state.Collapsed)
            {
                EndNight("Kamu Pingsan", "Ketenanganmu habis. Kamu jatuh di tengah aula, dan malam itu mulai lagi dari awal.", false);
                return;
            }
            if (state.Expelled)
            {
                EndNight("Kamu Diusir", "Terlalu banyak pertanyaan. Kamu diantar keluar sebelum tengah malam, dan malam itu mulai lagi dari awal.", false);
                return;
            }

            if (!string.IsNullOrEmpty(choice.next)) ShowNode(choice.next);
            else Advance();
        }

        void ClearChoices()
        {
            waitingForChoice = false;
            foreach (var go in spawnedChoices) Destroy(go);
            spawnedChoices.Clear();
        }

        void EndNight(string title, string body, bool breaksLoop)
        {
            ClearChoices();
            restartFully = breaksLoop;
            endingTitle.text = title;
            endingBody.text = body ?? "";
            endingButtonLabel.text = breaksLoop ? "Main lagi dari awal" : "Ulangi malam";
            endingPanel.SetActive(true);
        }

        void OnEndingButton()
        {
            if (restartFully) state.ResetAll();
            StartNight();
            sound.PlayEffect(clickClip, 0.6f);
        }

        void RefreshHud()
        {
            SetFill(calmFill, state.Calm);
            SetFill(suspicionFill, state.Suspicion);
            calmValue.text = state.Calm.ToString();
            suspicionValue.text = state.Suspicion.ToString();
            timeText.text = $"Waktu: {state.Time}/{GameState.StartTime}";
            nightText.text = $"Malam {state.Night}";

            var labels = new List<string>(state.ClueLabels());
            cluesText.text = $"Petunjuk ({labels.Count}/{GameState.MaxClues})" +
                             (labels.Count > 0 ? "\n- " + string.Join("\n- ", labels) : "");
        }

        static void SetFill(RectTransform fill, int value)
        {
            fill.anchorMax = new Vector2(value / (float)GameState.MaxMeter, 1f);
        }

        void ShowToast(string message)
        {
            if (toast != null) StopCoroutine(toast);
            toast = StartCoroutine(ToastRoutine(message));
        }

        IEnumerator ToastRoutine(string message)
        {
            toastText.text = message;
            toastText.gameObject.SetActive(true);
            yield return new WaitForSeconds(2.5f);
            toastText.gameObject.SetActive(false);
        }

        void SetBackground(string spriteName)
        {
            var sprite = FindSprite(spriteName);
            background.sprite = sprite;
            background.enabled = sprite != null;
            if (sprite != null && background.TryGetComponent<AspectRatioFitter>(out var fitter))
                fitter.aspectRatio = sprite.rect.width / sprite.rect.height;
        }

        void SetCharacter(string spriteName)
        {
            var sprite = FindSprite(spriteName);
            character.sprite = sprite;
            character.enabled = sprite != null;
        }

        Sprite FindSprite(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName)) return null;
            if (spriteLookup.TryGetValue(spriteName, out var sprite)) return sprite;
            Debug.LogWarning($"Sprite '{spriteName}' is not in the DialogueRunner sprite list. Run Tools > Second Helping > Refresh Sprite List.");
            return null;
        }
    }
}
