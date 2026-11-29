using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-shot builder for the keyboard & mouse control diagram (Resources/UI/Control Scheme KBM),
/// the counterpart of the gamepad Control Scheme.prefab. Keycaps are the built-in rounded UI sprite
/// with a label; the mouse is a body plus two button halves. Every part is wired through
/// ControlTutorialHighlight bindings (ButtonId → keys), so the tutorial, sandbox and Options
/// reference light the right keys. Tints, fades, sequences and label strings are copied from the
/// gamepad prefab. Re-running overwrites the prefab: restyle sprites/positions afterwards in the
/// prefab itself, or change the layout here and rebuild. Temporary tool: remove once the art is final.
/// </summary>
public static class ControlSchemeKbmBuilder
{
    const string GamepadPrefabPath = "Assets/Prefabs/UI/Control Scheme.prefab";
    const string OutputPath = "Assets/Resources/UI/Control Scheme KBM.prefab";
    static readonly Vector2 RootSize = new Vector2(561f, 343f);
    static readonly Color LabelColor = new Color(0.06f, 0.07f, 0.12f, 1f);

    [MenuItem("Tools/Astral Planes/Build KBM Control Scheme Prefab")]
    static void Build()
    {
        var source = PrefabUtility.LoadPrefabContents(GamepadPrefabPath);
        GameObject root = null;
        try
        {
            var srcHighlight = source.GetComponentInChildren<ControlTutorialHighlight>(true);
            if (srcHighlight == null) { Debug.LogError("[KBM Builder] Gamepad prefab has no ControlTutorialHighlight."); return; }
            var srcLabel = new SerializedObject(srcHighlight).FindProperty("instructionText").objectReferenceValue as TMP_Text;
            TMP_FontAsset font = srcLabel != null ? srcLabel.font : TMP_Settings.defaultFontAsset;

            root = new GameObject("Control Scheme KBM", typeof(RectTransform), typeof(CanvasGroup));
            root.layer = source.layer;
            var rootRt = (RectTransform)root.transform;
            rootRt.sizeDelta = RootSize;

            var highlight = root.AddComponent<ControlTutorialHighlight>();
            EditorUtility.CopySerialized(srcHighlight, highlight);

            // ---- keyboard
            var sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var kb = Group(root.transform, "Keyboard");
            var esc   = Key(kb, "Esc",   "Esc",   new Vector2(-250f, 100f), new Vector2(54f, 54f), sprite, font);
            var w     = Key(kb, "W",     "W",     new Vector2( -90f,  40f), new Vector2(54f, 54f), sprite, font);
            var a     = Key(kb, "A",     "A",     new Vector2(-150f, -20f), new Vector2(54f, 54f), sprite, font);
            var s     = Key(kb, "S",     "S",     new Vector2( -90f, -20f), new Vector2(54f, 54f), sprite, font);
            var d     = Key(kb, "D",     "D",     new Vector2( -30f, -20f), new Vector2(54f, 54f), sprite, font);
            var shift = Key(kb, "Shift", "Shift", new Vector2(-230f, -20f), new Vector2(90f, 54f), sprite, font);
            var space = Key(kb, "Space", "Space", new Vector2(-110f, -85f), new Vector2(230f, 50f), sprite, font);
            var left  = Key(kb, "Left",  "←", new Vector2( 40f, -85f), new Vector2(54f, 50f), sprite, font);
            var right = Key(kb, "Right", "→", new Vector2(100f, -85f), new Vector2(54f, 50f), sprite, font);

            // ---- mouse (buttons are siblings of the body so the body's tint doesn't reach them)
            var mouse = Group(root.transform, "Mouse");
            var body = Key(mouse, "Body", "", new Vector2(200f, -15f), new Vector2(120f, 190f), sprite, font);
            // Opaque backings: unlit caps are translucent, so without them a lit body shows through the buttons.
            Backing(mouse, "Left Button Backing",  new Vector2(171f, 52f), new Vector2(56f, 70f), sprite);
            Backing(mouse, "Right Button Backing", new Vector2(229f, 52f), new Vector2(56f, 70f), sprite);
            var lmb  = Key(mouse, "Left Button",  "L", new Vector2(171f, 52f), new Vector2(56f, 70f), sprite, font);
            var rmb  = Key(mouse, "Right Button", "R", new Vector2(229f, 52f), new Vector2(56f, 70f), sprite, font);

            // ---- instruction label (same look as the gamepad prefab's)
            TMP_Text label;
            CanvasGroup labelGroup = null;
            if (srcLabel != null)
            {
                var copy = Object.Instantiate(srcLabel.gameObject, root.transform, false);
                copy.name = "Instruction";
                label = copy.GetComponent<TMP_Text>();
                labelGroup = copy.GetComponent<CanvasGroup>();
            }
            else
            {
                var go = new GameObject("Instruction", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                go.transform.SetParent(root.transform, false);
                label = go.GetComponent<TMP_Text>();
                label.font = font;
                label.fontSize = 40f;
                label.alignment = TextAlignmentOptions.Center;
            }
            var labelRt = label.rectTransform;
            labelRt.anchorMin = labelRt.anchorMax = labelRt.pivot = new Vector2(0.5f, 0.5f);
            labelRt.anchoredPosition = new Vector2(0f, 200f);
            labelRt.sizeDelta = new Vector2(600f, 70f);
            labelRt.localScale = new Vector3(0.7f, 0.7f, 1f); // the gamepad label sits under a 0.7-scaled background

            // ---- description line under the label (reference cycle), same look, smaller text
            var descGo = Object.Instantiate(label.gameObject, root.transform, false);
            descGo.name = "Description";
            var desc = descGo.GetComponent<TMP_Text>();
            desc.text = "";
            desc.fontSize = 36f;
            var descRt = desc.rectTransform;
            descRt.anchoredPosition = new Vector2(0f, 150f);

            // ---- wire the component
            var so = new SerializedObject(highlight);
            foreach (var field in new[] { "stickImage", "boostImage", "northImage", "eastImage", "westImage",
                                          "southImage", "arrowsImage", "startImage", "controlSchemePivot" })
                so.FindProperty(field).objectReferenceValue = null;
            so.FindProperty("instructionText").objectReferenceValue = label;
            so.FindProperty("instructionGroup").objectReferenceValue = labelGroup;
            so.FindProperty("descriptionText").objectReferenceValue = desc;
            so.FindProperty("driftMotionTarget").objectReferenceValue = (RectTransform)mouse;
            so.FindProperty("rootAlphaPulseAmount").floatValue = 0f; // no whole-diagram breathing; only lit parts move
            // Esc is both Back and Options on KBM: one step, one description.
            so.FindProperty("backDescription").stringValue = "Go back / Change game settings";
            so.FindProperty("referenceSkipOptions").boolValue = true;
            so.FindProperty("tiltWithInput").boolValue = false; // keys and mice don't tilt like a held pad

            var K = ControlTutorialHighlight.SchemeFilter.Keyboard;
            var M = ControlTutorialHighlight.SchemeFilter.Mouse;
            var Any = ControlTutorialHighlight.SchemeFilter.Any;
            var B = typeof(ControlTutorialHighlight.ButtonId);
            var list = new List<(ControlTutorialHighlight.ButtonId, ControlTutorialHighlight.SchemeFilter, RectTransform[])>
            {
                (ControlTutorialHighlight.ButtonId.Stick,  K,   new[] { w, a, s, d }),
                (ControlTutorialHighlight.ButtonId.Stick,  M,   new[] { body }),
                (ControlTutorialHighlight.ButtonId.Boost,  K,   new[] { shift }),
                (ControlTutorialHighlight.ButtonId.Boost,  M,   new[] { lmb }),
                (ControlTutorialHighlight.ButtonId.South,  K,   new[] { space }),
                (ControlTutorialHighlight.ButtonId.South,  M,   new[] { rmb }),
                (ControlTutorialHighlight.ButtonId.East,   Any, new[] { esc }),
                (ControlTutorialHighlight.ButtonId.Select, Any, new[] { esc }),
                (ControlTutorialHighlight.ButtonId.Start,  Any, new[] { esc }),
                (ControlTutorialHighlight.ButtonId.Arrows, Any, new[] { left, right }),
            };
            var bindings = so.FindProperty("bindings");
            bindings.ClearArray();
            for (int i = 0; i < list.Count; i++)
            {
                bindings.InsertArrayElementAtIndex(i);
                var e = bindings.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("button").enumValueIndex = System.Array.IndexOf(System.Enum.GetValues(B), list[i].Item1);
                e.FindPropertyRelative("scheme").enumValueIndex = (int)list[i].Item2;
                var targets = e.FindPropertyRelative("targets");
                targets.ClearArray();
                for (int t = 0; t < list[i].Item3.Length; t++)
                {
                    targets.InsertArrayElementAtIndex(t);
                    targets.GetArrayElementAtIndex(t).objectReferenceValue = list[i].Item3[t];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            SetLayerRecursive(root, source.layer);
            PrefabUtility.SaveAsPrefabAsset(root, OutputPath, out bool ok);
            if (ok) Debug.Log($"[KBM Builder] Wrote {OutputPath}");
            else Debug.LogError($"[KBM Builder] Failed to save {OutputPath}");
        }
        finally
        {
            if (root != null) Object.DestroyImmediate(root);
            PrefabUtility.UnloadPrefabContents(source);
        }
    }

    static Transform Group(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    static void Backing(Transform parent, string name, Vector2 pos, Vector2 size, Sprite sprite)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = new Color(0.03f, 0.03f, 0.05f, 1f);
        img.raycastTarget = false;
    }

    static RectTransform Key(Transform parent, string name, string text, Vector2 pos, Vector2 size, Sprite sprite, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var cap = new GameObject("Cap", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var capRt = (RectTransform)cap.transform;
        capRt.SetParent(rt, false);
        Stretch(capRt);
        var img = cap.GetComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        img.raycastTarget = false;

        if (!string.IsNullOrEmpty(text))
        {
            var lbl = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            var lblRt = (RectTransform)lbl.transform;
            lblRt.SetParent(rt, false);
            Stretch(lblRt);
            var tmp = lbl.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            if (font != null) tmp.font = font;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = Mathf.Min(size.y * 0.5f, 30f);
            tmp.color = LabelColor;
            tmp.raycastTarget = false;
        }
        return rt;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(3f, 3f); // small gap between neighbouring keys
        rt.offsetMax = new Vector2(-3f, -3f);
    }

    static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform c in go.transform) SetLayerRecursive(c.gameObject, layer);
    }
}
