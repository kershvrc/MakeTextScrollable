#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using VRC.SDK3.Components;

/// <summary>
/// Makes any TextMeshProUGUI scrollable, using the proven PlayerDetails scroll pattern:
/// VRCUiShape on the canvas + Elastic ScrollRect + Mask viewport + ContentSizeFitter
/// Content + grabbable vertical Scrollbar.
/// Usage — any of these:
///   • Tools > KershVRC > Make Selected Text Scrollable
///   • Right-click a GameObject in the Hierarchy > KershVRC > Make Text Scrollable
///   • Right-click the TextMeshProUGUI component in the Inspector > Make Scrollable
/// The text keeps its position/size — it just gets wrapped in a ScrollView.
/// </summary>
public static class MakeTextScrollable
{
    // ---------- Tools menu ----------
    [MenuItem("Tools/KershVRC/Make Selected Text Scrollable", validate = true)]
    private static bool ValidateToolsMenu() => CanMakeScrollable(Selection.activeGameObject);

    [MenuItem("Tools/KershVRC/Make Selected Text Scrollable")]
    private static void ToolsMenu() => MakeScrollable(Selection.activeGameObject);

    // ---------- Right-click: Hierarchy GameObject menu ----------
    [MenuItem("GameObject/KershVRC/Make Text Scrollable", validate = true)]
    private static bool ValidateGameObjectMenu() => CanMakeScrollable(Selection.activeGameObject);

    [MenuItem("GameObject/KershVRC/Make Text Scrollable", false, 10)]
    private static void GameObjectMenu() => MakeScrollable(Selection.activeGameObject);

    // ---------- Right-click: TextMeshProUGUI component in the Inspector ----------
    [MenuItem("CONTEXT/TextMeshProUGUI/Make Scrollable", validate = true)]
    private static bool ValidateContextMenu(MenuCommand command) => CanMakeScrollable((command.context as TextMeshProUGUI)?.gameObject);

    [MenuItem("CONTEXT/TextMeshProUGUI/Make Scrollable")]
    private static void ContextMenu(MenuCommand command)
    {
        TextMeshProUGUI tmp = command.context as TextMeshProUGUI;
        if (tmp != null) MakeScrollable(tmp.gameObject);
    }

    private static bool CanMakeScrollable(GameObject selected)
    {
        if (selected == null) return false;
        // Already scrollable? Don't double-wrap.
        if (selected.GetComponentInParent<ScrollRect>() != null) return false;
        return selected.GetComponent<TextMeshProUGUI>() != null;
    }

    public static void MakeScrollable(GameObject textObj)
    {
        if (textObj == null || !CanMakeScrollable(textObj))
        {
            Debug.LogWarning("[MakeTextScrollable] Select a TextMeshProUGUI that isn't already inside a ScrollRect.");
            return;
        }

        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        Transform oldParent = textObj.transform.parent;
        int siblingIndex = textObj.transform.GetSiblingIndex();

        // Snapshot the text's layout so the ScrollView takes its exact place
        Vector2 anchorMin = textRect.anchorMin;
        Vector2 anchorMax = textRect.anchorMax;
        Vector2 pivot = textRect.pivot;
        Vector2 anchoredPos = textRect.anchoredPosition;
        Vector2 sizeDelta = textRect.sizeDelta;
        Vector2 offsetMin = textRect.offsetMin;
        Vector2 offsetMax = textRect.offsetMax;

        Undo.RegisterFullObjectHierarchyUndo(textObj, "Make Text Scrollable");

        // --- 1. Canvas: VRChat laser needs VRCUiShape + GraphicRaycaster ---
        Canvas canvas = textObj.GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            if (canvas.GetComponent<GraphicRaycaster>() == null)
                Undo.AddComponent<GraphicRaycaster>(canvas.gameObject);
            if (canvas.GetComponent<VRCUiShape>() == null)
                Undo.AddComponent<VRCUiShape>(canvas.gameObject);
        }
        else
        {
            Debug.LogWarning("[MakeTextScrollable] Text is not under a Canvas — created the ScrollView anyway, but add a Canvas for it to render.");
        }

        // --- 2. ScrollView, taking the text's old place in the hierarchy ---
        GameObject scrollObj = new GameObject(textObj.name + " ScrollView", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(scrollObj, "Make Text Scrollable");
        scrollObj.transform.SetParent(oldParent, false);
        scrollObj.transform.SetSiblingIndex(siblingIndex);
        RectTransform scrollRectTransform = scrollObj.GetComponent<RectTransform>();
        scrollRectTransform.anchorMin = anchorMin;
        scrollRectTransform.anchorMax = anchorMax;
        scrollRectTransform.pivot = pivot;
        scrollRectTransform.anchoredPosition = anchoredPos;
        scrollRectTransform.sizeDelta = sizeDelta;
        scrollRectTransform.offsetMin = offsetMin;
        scrollRectTransform.offsetMax = offsetMax;

        // Near-transparent hit area — ScrollRect only scrolls when a drag hits a graphic
        Image scrollBg = Undo.AddComponent<Image>(scrollObj);
        scrollBg.color = new Color(1f, 1f, 1f, 0.01f);

        ScrollRect scrollRect = Undo.AddComponent<ScrollRect>(scrollObj);
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Elastic;
        scrollRect.elasticity = 0.1f;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.135f;
        scrollRect.scrollSensitivity = 25f;

        // --- 3. Viewport + Mask ---
        GameObject viewportObj = new GameObject("Viewport", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(viewportObj, "Make Text Scrollable");
        viewportObj.transform.SetParent(scrollObj.transform, false);
        RectTransform viewportRect = viewportObj.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;
        Image viewportImg = Undo.AddComponent<Image>(viewportObj);
        viewportImg.color = Color.white;
        Mask mask = Undo.AddComponent<Mask>(viewportObj);
        mask.showMaskGraphic = false;

        // --- 4. Content: height driven by the text's real wrapped height ---
        GameObject contentObj = new GameObject("Content", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(contentObj, "Make Text Scrollable");
        contentObj.transform.SetParent(viewportObj.transform, false);
        RectTransform contentRect = contentObj.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, 120f);

        VerticalLayoutGroup layoutGroup = Undo.AddComponent<VerticalLayoutGroup>(contentObj);
        layoutGroup.childAlignment = TextAnchor.UpperLeft;
        layoutGroup.childControlWidth = true;
        layoutGroup.childControlHeight = true;
        layoutGroup.childForceExpandWidth = true;
        layoutGroup.childForceExpandHeight = false;
        layoutGroup.spacing = 0f;
        layoutGroup.padding = new RectOffset(8, 8, 4, 4);
        ContentSizeFitter fitter = Undo.AddComponent<ContentSizeFitter>(contentObj);
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // --- 5. Move the ORIGINAL text into Content, stretched to fill it ---
        Undo.SetTransformParent(textObj.transform, contentObj.transform, "Make Text Scrollable");
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        tmp.enableWordWrapping = true;

        // --- 6. Vertical scrollbar with grabbable handle ---
        GameObject scrollbarObj = new GameObject("Scrollbar Vertical", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(scrollbarObj, "Make Text Scrollable");
        scrollbarObj.transform.SetParent(scrollObj.transform, false);
        RectTransform scrollbarRect = scrollbarObj.GetComponent<RectTransform>();
        scrollbarRect.anchorMin = new Vector2(1f, 0f);
        scrollbarRect.anchorMax = new Vector2(1f, 1f);
        scrollbarRect.pivot = new Vector2(1f, 0.5f);
        scrollbarRect.sizeDelta = new Vector2(16f, 0f);
        scrollbarRect.anchoredPosition = Vector2.zero;
        Image scrollbarBg = Undo.AddComponent<Image>(scrollbarObj);
        scrollbarBg.color = new Color(0.15f, 0.15f, 0.15f, 0.9f);
        Scrollbar scrollbar = Undo.AddComponent<Scrollbar>(scrollbarObj);
        scrollbar.direction = Scrollbar.Direction.BottomToTop;

        GameObject handleObj = new GameObject("Handle", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(handleObj, "Make Text Scrollable");
        handleObj.transform.SetParent(scrollbarObj.transform, false);
        RectTransform handleRect = handleObj.GetComponent<RectTransform>();
        handleRect.anchorMin = Vector2.zero;
        handleRect.anchorMax = Vector2.one;
        handleRect.offsetMin = new Vector2(2f, 2f);
        handleRect.offsetMax = new Vector2(-2f, -2f);
        Image handleImg = Undo.AddComponent<Image>(handleObj);
        handleImg.color = new Color(0.65f, 0.65f, 1f);
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handleImg;

        viewportRect.offsetMax = new Vector2(-18f, 0f);

        scrollRect.viewport = viewportRect;
        scrollRect.content = contentRect;
        scrollRect.verticalScrollbar = scrollbar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
        scrollRect.verticalScrollbarSpacing = 0f;

        Selection.activeGameObject = scrollObj;
        Debug.Log($"[MakeTextScrollable] '{tmp.name}' is now scrollable (ScrollView + scrollbar). Undo with Ctrl+Z if you need to revert.");
    }
}
#endif
