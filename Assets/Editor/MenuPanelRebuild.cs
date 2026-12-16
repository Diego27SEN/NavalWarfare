using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

public static class MenuPanelRebuild
{
    private static readonly Color ParchmentTint = new Color(1f, 0.98f, 0.93f, 1f);

    public static string Run(GameObject canvasGo)
    {
        var sb = new System.Text.StringBuilder();
        var canvas = canvasGo.transform;
        var sp = canvas.Find("MenuSidePanel") as RectTransform;
        if (sp == null) return "MenuSidePanel not found";

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        EditorUtility.SetDirty(scaler);

        var title = sp.Find("Title Background") as RectTransform;
        var titleText = title.Find("Title Text") as RectTransform;
        var play = sp.Find("Play Button") as RectTransform;
        var options = sp.Find("Options Button") as RectTransform;
        var quit = sp.Find("Quit Button") as RectTransform;
        var credits = sp.Find("Credits") as RectTransform;
        var language = sp.Find("Language") as RectTransform;

        sp.anchorMin = new Vector2(0f, 0f);
        sp.anchorMax = new Vector2(0f, 1f);
        sp.pivot = new Vector2(0f, 0.5f);
        sp.sizeDelta = new Vector2(580f, -40f);
        sp.anchoredPosition = new Vector2(36f, 0f);

        var sple = sp.GetComponent<VerticalLayoutGroup>();
        if (sple == null) sple = sp.gameObject.AddComponent<VerticalLayoutGroup>();
        sple.padding = new RectOffset(50, 50, 48, 48);
        sple.spacing = 22f;
        sple.childAlignment = TextAnchor.MiddleCenter;
        sple.childControlWidth = true;
        sple.childControlHeight = true;
        sple.childForceExpandWidth = true;
        sple.childForceExpandHeight = false;
        sple.childScaleWidth = false;
        sple.childScaleHeight = false;

        var pbg = sp.Find("PanelBackground");
        if (pbg != null) pbg.SetSiblingIndex(0);
        title.SetSiblingIndex(1);
        play.SetSiblingIndex(2);
        options.SetSiblingIndex(3);
        quit.SetSiblingIndex(4);

        var papel = LoadSprite("Papel Pergamino");
        var alt = LoadSprite("Pergamino Alt");

        title.anchorMin = title.anchorMax = new Vector2(0.5f, 0.5f);
        title.pivot = new Vector2(0.5f, 0.5f);
        title.sizeDelta = new Vector2(460f, 220f);
        var tle = title.gameObject.GetComponent<LayoutElement>();
        if (tle == null) tle = title.gameObject.AddComponent<LayoutElement>();
        tle.preferredHeight = 220f;
        tle.preferredWidth = 460f;
        tle.minHeight = 220f;
        var timg = title.GetComponent<Image>();
        timg.sprite = papel;
        timg.type = Image.Type.Simple;
        timg.preserveAspect = false;
        timg.color = Color.white;
        timg.raycastTarget = false;
        EditorUtility.SetDirty(timg);

        titleText.anchorMin = new Vector2(0f, 0f);
        titleText.anchorMax = new Vector2(1f, 1f);
        titleText.offsetMin = new Vector2(48f, 42f);
        titleText.offsetMax = new Vector2(-48f, -42f);
        var tmp = titleText.GetComponent<TMPro.TextMeshProUGUI>();
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 30f;
        tmp.fontSizeMax = 72f;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.enableWordWrapping = true;
        tmp.lineSpacing = 4f;
        tmp.margin = new Vector4(4f, 0f, 4f, 0f);
        tmp.color = new Color(0.23f, 0.12f, 0.05f, 1f);
        tmp.raycastTarget = false;
        EditorUtility.SetDirty(tmp);

        StyleButton(play, alt, 450f, 104f);
        StyleButton(options, alt, 450f, 104f);
        StyleButton(quit, alt, 450f, 104f);
        StyleButtonText(play.Find("Play Text") as RectTransform);
        StyleButtonText(options.Find("Options Text") as RectTransform);
        StyleButtonText(quit.Find("Quit Text") as RectTransform);

        var row = sp.Find("IconRow") as RectTransform;
        if (row == null)
        {
            GameObject rgo = new GameObject("IconRow", typeof(RectTransform));
            row = rgo.GetComponent<RectTransform>();
            row.SetParent(sp, false);
        }
        row.SetSiblingIndex(5);
        row.anchorMin = row.anchorMax = new Vector2(0.5f, 0.5f);
        row.pivot = new Vector2(0.5f, 0.5f);
        row.sizeDelta = new Vector2(450f, 120f);
        var rle = row.GetComponent<LayoutElement>();
        if (rle == null) rle = row.gameObject.AddComponent<LayoutElement>();
        rle.preferredHeight = 120f;
        rle.preferredWidth = 450f;
        rle.minHeight = 120f;
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        if (hlg == null) hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(0, 0, 0, 0);
        hlg.spacing = 26f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        credits.SetParent(row, false);
        language.SetParent(row, false);
        StyleIconButton(credits, alt);
        StyleIconButton(language, alt);

        var ci = credits.Find("Credits Icon") as RectTransform;
        var li = language.Find("Language Icon") as RectTransform;
        StyleIconImage(ci);
        StyleIconImage(li);

        EditorUtility.SetDirty(sp);
        EditorUtility.SetDirty(title);
        EditorUtility.SetDirty(row);
        LayoutRebuilder.ForceRebuildLayoutImmediate(sp);
        return sb.ToString();
    }

    private static Sprite LoadSprite(string name)
    {
        foreach (var guid in AssetDatabase.FindAssets(name + " t:Sprite"))
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
            if (sp != null) return sp;
        }
        return null;
    }

    private static void StyleButton(RectTransform rt, Sprite sprite, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        var le = rt.GetComponent<LayoutElement>();
        if (le == null) le = rt.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = w;
        le.preferredHeight = h;
        le.minHeight = h;
        var img = rt.GetComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Simple;
        img.preserveAspect = false;
        img.color = ParchmentTint;
        img.raycastTarget = true;
        var b = rt.GetComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.ColorTint;
        var cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 0.96f, 0.86f, 1f);
        cb.pressedColor = new Color(0.82f, 0.76f, 0.66f, 1f);
        cb.selectedColor = new Color(1f, 0.96f, 0.86f, 1f);
        cb.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.5f);
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        EditorUtility.SetDirty(img);
        EditorUtility.SetDirty(b);
    }

    private static void StyleButtonText(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(54f, 24f);
        rt.offsetMax = new Vector2(-54f, -24f);
        var tmp = rt.GetComponent<TMPro.TextMeshProUGUI>();
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 22f;
        tmp.fontSizeMax = 50f;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;
        tmp.color = new Color(0.24f, 0.13f, 0.06f, 1f);
        tmp.raycastTarget = false;
        EditorUtility.SetDirty(tmp);
    }

    private static void StyleIconButton(RectTransform rt, Sprite sprite)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(116f, 116f);
        var le = rt.GetComponent<LayoutElement>();
        if (le == null) le = rt.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 116f;
        le.preferredHeight = 116f;
        le.minWidth = 116f;
        le.minHeight = 116f;
        var img = rt.GetComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Simple;
        img.preserveAspect = false;
        img.color = ParchmentTint;
        img.raycastTarget = true;
        var b = rt.GetComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.96f, 1f, 0.96f, 1f);
        cb.pressedColor = new Color(0.8f, 0.86f, 0.8f, 1f);
        cb.selectedColor = new Color(0.96f, 1f, 0.96f, 1f);
        b.colors = cb;
        EditorUtility.SetDirty(img);
        EditorUtility.SetDirty(b);
    }

    private static void StyleIconImage(RectTransform icon)
    {
        icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
        icon.pivot = new Vector2(0.5f, 0.5f);
        icon.sizeDelta = new Vector2(70f, 70f);
        icon.anchoredPosition = Vector2.zero;
        var img = icon.GetComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        var le = icon.GetComponent<LayoutElement>();
        if (le == null) le = icon.gameObject.AddComponent<LayoutElement>();
        le.ignoreLayout = true;
        EditorUtility.SetDirty(img);
        EditorUtility.SetDirty(icon);
    }
}
