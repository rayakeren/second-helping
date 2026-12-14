using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace SecondHelping.EditorTools
{
    // Builds the dialogue scene (camera, UI, DialogueRunner) and wires every reference,
    // so nobody has to drag 25 fields by hand. Re-running it rebuilds Assets/Scenes/Game.unity.
    public static class SceneBuilder
    {
        const string ScenePath = "Assets/Scenes/Game.unity";
        const string ArtFolder = "Assets/Art";

        static Font font;

        [MenuItem("Tools/Second Helping/Build Dialogue Scene")]
        static void BuildFromMenu()
        {
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Build Dialogue Scene", ScenePath + " already exists. Rebuild it?", "Rebuild", "Cancel"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        // For batch mode: Unity.exe -batchmode -quit -executeMethod SecondHelping.EditorTools.SceneBuilder.Build
        public static void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();

            // Event system
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esGo.AddComponent<InputSystemUIInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif

            // Canvas
            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var root = canvasGo.transform;

            // Background (fills the screen, keeps its aspect ratio)
            var bg = MakeImage("Background", root, Color.white);
            bg.raycastTarget = false;
            var fitter = bg.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 16f / 9f;

            // Character (bottom center, partly behind the dialogue box)
            var character = MakeImage("Character", root, Color.white);
            character.preserveAspect = true;
            character.raycastTarget = false;
            var charRt = character.rectTransform;
            charRt.anchorMin = charRt.anchorMax = new Vector2(0.5f, 0f);
            charRt.pivot = new Vector2(0.5f, 0f);
            charRt.anchoredPosition = Vector2.zero;
            charRt.sizeDelta = new Vector2(571, 1000);

            // Dialogue box (the whole box is a button: click to continue)
            var box = MakeImage("DialogueBox", root, new Color(0f, 0f, 0f, 0.8f));
            var boxRt = box.rectTransform;
            boxRt.anchorMin = new Vector2(0f, 0f);
            boxRt.anchorMax = new Vector2(1f, 0f);
            boxRt.pivot = new Vector2(0.5f, 0f);
            boxRt.sizeDelta = new Vector2(-160, 280);
            boxRt.anchoredPosition = new Vector2(0, 40);
            var boxButton = box.gameObject.AddComponent<Button>();
            boxButton.transition = Selectable.Transition.None;

            var plate = MakeImage("SpeakerPlate", box.transform, new Color(0.45f, 0.1f, 0.1f, 0.95f));
            var plateRt = plate.rectTransform;
            plateRt.anchorMin = plateRt.anchorMax = new Vector2(0f, 1f);
            plateRt.pivot = new Vector2(0f, 0f);
            plateRt.anchoredPosition = new Vector2(30, 0);
            plateRt.sizeDelta = new Vector2(380, 60);
            var speaker = MakeText("SpeakerText", plate.transform, "Nama", 34, TextAnchor.MiddleLeft, FontStyle.Bold);
            Stretch(speaker.rectTransform, 20, 0, 20, 0);

            var body = MakeText("BodyText", box.transform, "Teks dialog.", 34, TextAnchor.UpperLeft);
            body.lineSpacing = 1.1f;
            Stretch(body.rectTransform, 40, 40, 40, 40);

            var hint = MakeText("ContinueHint", box.transform, "Klik untuk lanjut", 22, TextAnchor.LowerRight, FontStyle.Italic, new Color(1f, 1f, 1f, 0.6f));
            Stretch(hint.rectTransform, 40, 12, 30, 200);

            // Choices
            var choicesGo = new GameObject("Choices", typeof(RectTransform));
            choicesGo.transform.SetParent(root, false);
            var choicesRt = (RectTransform)choicesGo.transform;
            choicesRt.anchorMin = choicesRt.anchorMax = new Vector2(0.5f, 0.5f);
            choicesRt.pivot = new Vector2(0.5f, 0.5f);
            choicesRt.anchoredPosition = new Vector2(0, 120);
            choicesRt.sizeDelta = new Vector2(1000, 0);
            var layout = choicesGo.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            choicesGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var template = MakeImage("ChoiceTemplate", choicesGo.transform, new Color(0.1f, 0.07f, 0.06f, 0.92f));
            var templateButton = template.gameObject.AddComponent<Button>();
            var colors = templateButton.colors;
            colors.highlightedColor = new Color(1f, 0.85f, 0.6f);
            colors.pressedColor = new Color(0.8f, 0.65f, 0.45f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            templateButton.colors = colors;
            template.gameObject.AddComponent<LayoutElement>().minHeight = 72;
            var choiceLabel = MakeText("Label", template.transform, "Pilihan", 30, TextAnchor.MiddleCenter);
            Stretch(choiceLabel.rectTransform, 20, 0, 20, 0);

            // HUD (top left)
            var hud = MakeImage("HUD", root, new Color(0f, 0f, 0f, 0.6f));
            hud.raycastTarget = false;
            TopLeft(hud.rectTransform, 30, -30, 420, 390);
            var hudT = hud.transform;
            var night = MakeText("NightText", hudT, "Malam 1", 30, TextAnchor.MiddleLeft, FontStyle.Bold);
            TopLeft(night.rectTransform, 20, -15, 380, 40);

            var calmLabel = MakeText("CalmLabel", hudT, "Ketenangan", 24, TextAnchor.MiddleLeft);
            TopLeft(calmLabel.rectTransform, 20, -65, 300, 30);
            var calmValue = MakeText("CalmValue", hudT, "7", 24, TextAnchor.MiddleRight);
            TopLeft(calmValue.rectTransform, 320, -65, 80, 30);
            var calmFill = MakeBar("CalmBar", hudT, -98, new Color(0.35f, 0.75f, 0.45f));

            var susLabel = MakeText("SuspicionLabel", hudT, "Kecurigaan", 24, TextAnchor.MiddleLeft);
            TopLeft(susLabel.rectTransform, 20, -128, 300, 30);
            var susValue = MakeText("SuspicionValue", hudT, "2", 24, TextAnchor.MiddleRight);
            TopLeft(susValue.rectTransform, 320, -128, 80, 30);
            var susFill = MakeBar("SuspicionBar", hudT, -161, new Color(0.85f, 0.3f, 0.25f));

            var time = MakeText("TimeText", hudT, "Waktu: 6/6", 26, TextAnchor.MiddleLeft);
            TopLeft(time.rectTransform, 20, -192, 380, 34);
            var clues = MakeText("CluesText", hudT, "Petunjuk (0/4)", 22, TextAnchor.UpperLeft);
            TopLeft(clues.rectTransform, 20, -236, 380, 145);

            // Toast for new clues
            var toast = MakeText("Toast", root, "Petunjuk baru", 32, TextAnchor.MiddleCenter, FontStyle.Bold, new Color(1f, 0.85f, 0.4f));
            var toastRt = toast.rectTransform;
            toastRt.anchorMin = toastRt.anchorMax = new Vector2(0.5f, 1f);
            toastRt.pivot = new Vector2(0.5f, 1f);
            toastRt.anchoredPosition = new Vector2(0, -50);
            toastRt.sizeDelta = new Vector2(1000, 60);
            toast.gameObject.AddComponent<Outline>().effectColor = Color.black;

            // Ending panel (on top of everything)
            var ending = MakeImage("EndingPanel", root, new Color(0f, 0f, 0f, 0.88f));
            Stretch(ending.rectTransform, 0, 0, 0, 0);
            var endTitle = MakeText("Title", ending.transform, "Judul Ending", 64, TextAnchor.MiddleCenter, FontStyle.Bold);
            Centered(endTitle.rectTransform, 0, 140, 1400, 100);
            var endBody = MakeText("Body", ending.transform, "Isi ending.", 32, TextAnchor.UpperCenter);
            Centered(endBody.rectTransform, 0, 0, 1200, 160);
            var endButtonImg = MakeImage("Button", ending.transform, new Color(0.45f, 0.1f, 0.1f, 1f));
            Centered(endButtonImg.rectTransform, 0, -170, 420, 80);
            var endButton = endButtonImg.gameObject.AddComponent<Button>();
            var endButtonLabel = MakeText("Label", endButtonImg.transform, "Ulangi malam", 30, TextAnchor.MiddleCenter);
            Stretch(endButtonLabel.rectTransform, 0, 0, 0, 0);
            ending.gameObject.SetActive(false);

            // Runner + wiring
            var runnerGo = new GameObject("DialogueRunner");
            var runner = runnerGo.AddComponent<DialogueRunner>();
            var so = new SerializedObject(runner);
            void Set(string prop, Object value) => so.FindProperty(prop).objectReferenceValue = value;
            Set("background", bg);
            Set("character", character);
            Set("dialogueBox", boxButton);
            Set("speakerPlate", plate.gameObject);
            Set("speakerText", speaker);
            Set("bodyText", body);
            Set("continueHint", hint.gameObject);
            Set("choiceContainer", choicesRt);
            Set("choiceTemplate", templateButton);
            Set("calmFill", calmFill);
            Set("suspicionFill", susFill);
            Set("calmValue", calmValue);
            Set("suspicionValue", susValue);
            Set("timeText", time);
            Set("cluesText", clues);
            Set("nightText", night);
            Set("toastText", toast);
            Set("endingPanel", ending.gameObject);
            Set("endingTitle", endTitle);
            Set("endingBody", endBody);
            Set("endingButton", endButton);
            Set("endingButtonLabel", endButtonLabel);
            so.ApplyModifiedPropertiesWithoutUndo();
            FillSprites(runner);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[SceneBuilder] Built " + ScenePath);
        }

        [MenuItem("Tools/Second Helping/Refresh Sprite List")]
        static void RefreshSprites()
        {
            var runner = Object.FindFirstObjectByType<DialogueRunner>();
            if (runner == null)
            {
                EditorUtility.DisplayDialog("Refresh Sprite List", "No DialogueRunner in the open scene.", "OK");
                return;
            }
            int count = FillSprites(runner);
            EditorSceneManager.MarkSceneDirty(runner.gameObject.scene);
            EditorSceneManager.SaveScene(runner.gameObject.scene);
            Debug.Log($"[SceneBuilder] Sprite list refreshed: {count} sprites");
        }

        // Every sprite under Assets/Art can be referenced by name from the JSON.
        static int FillSprites(DialogueRunner runner)
        {
            var sprites = new List<Sprite>();
            foreach (var guid in AssetDatabase.FindAssets("t:Sprite", new[] { ArtFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                sprites.AddRange(AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>());
            }
            sprites = sprites.Distinct().OrderBy(s => s.name).ToList();

            var so = new SerializedObject(runner);
            var list = so.FindProperty("sprites");
            list.arraySize = sprites.Count;
            for (int i = 0; i < sprites.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return sprites.Count;
        }

        // ---------- helpers ----------

        static Image MakeImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        static Text MakeText(string name, Transform parent, string content, int size, TextAnchor align,
                             FontStyle style = FontStyle.Normal, Color? color = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.text = content;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = align;
            t.color = color ?? Color.white;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            return t;
        }

        // Background track + fill child. The fill's anchorMax.x is the meter value (0..1).
        static RectTransform MakeBar(string name, Transform parent, float y, Color fillColor)
        {
            var track = MakeImage(name, parent, new Color(1f, 1f, 1f, 0.15f));
            track.raycastTarget = false;
            TopLeft(track.rectTransform, 20, y, 380, 18);
            var fill = MakeImage("Fill", track.transform, fillColor);
            fill.raycastTarget = false;
            var rt = fill.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        static void TopLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        static void Centered(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }
    }
}
