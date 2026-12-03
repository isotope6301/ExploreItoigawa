using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

/// <summary>
/// タイトルとカメラ画面で共用する、使い方案内のページと入力を管理する。
/// </summary>
public sealed class Walkthrough : MonoBehaviour
{
    private static readonly Color Ink = new(0.025f, 0.04f, 0.04f);
    private static readonly Color Green = new(0.13f, 0.42f, 0.37f);
    private static readonly Color Border = new(0.19f, 0.65f, 0.52f);
    private const float PageAspect = 1243f / 2314f;

    private enum Chapter { Intro, Places, Camera, Quiz }

    private RectTransform overlay;
    private RectTransform safeArea;
    private RectTransform panel;
    private GameObject screen;
    private GameObject previousSelection;
    private StringTable strings;
    private TMP_FontAsset font;
    private bool japanese;
    private bool openedFromMenu;

    public bool IsOpen => overlay != null;

    // タイトル画面から開く場合は、章を選択するメニューを表示する。
    public void OpenMenu(TMP_FontAsset textFont) => Open(textFont, true);

    // カメラ画面から開く場合は、カメラ編の1ページ目へ直接進む。
    public void OpenCamera(TMP_FontAsset textFont) => Open(textFont, false);

    private void Open(TMP_FontAsset textFont, bool fromMenu)
    {
        if (IsOpen) return;
        font = textFont;
        openedFromMenu = fromMenu;
        var events = EventSystem.current;
        previousSelection = events != null ? events.currentSelectedGameObject : null;
        events?.SetSelectedGameObject(null);

        // 背面のタイトルやカメラ画面への入力を遮る。
        overlay = (RectTransform)new GameObject("Walkthrough Canvas", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).transform;
        overlay.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(620f, 1154f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var backdrop = Rect(overlay, "Backdrop", Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
        backdrop.color = new Color(0.04f, 0.10f, 0.11f, 0.90f);
        safeArea = Rect(overlay, "Safe Area", Vector2.zero, Vector2.one);
        panel = Rect(safeArea, "Tutorial Panel", Vector2.zero, Vector2.one);
        var fit = panel.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = PageAspect;

        // 背景画像と各ページを同じ角丸の枠で切り抜く。
        var panelShape = panel.gameObject.AddComponent<RoundedRectGraphic>();
        panelShape.Radius = 36f;
        panelShape.color = new Color32(203, 229, 198, 255);
        panelShape.raycastTarget = false;
        panel.gameObject.AddComponent<Mask>();
        UpdateSafeArea();
        StartCoroutine(Load());
    }

    // 読み込み中の処理も止めて案内を閉じ、元のUIへ選択を戻す。
    public void Close()
    {
        StopAllCoroutines();
        if (overlay == null) return;
        overlay.gameObject.SetActive(false);
        Destroy(overlay.gameObject);
        overlay = null;
        screen = null;

        if (EventSystem.current != null)
        {
            var selection = previousSelection != null && previousSelection.activeInHierarchy
                ? previousSelection : null;
            EventSystem.current.SetSelectedGameObject(selection);
        }
    }

    private IEnumerator Load()
    {
        // 両方の入口で同じ日英テーブルを使い、カメラ編の説明を共有する。
        var request = LocalizationSettings.StringDatabase.GetTableAsync("Title");
        yield return request;
        strings = request.Result;
        if (strings == null)
        {
            Debug.LogError("Could not load the tutorial strings from Title.", this);
            Close();
            yield break;
        }

        japanese = strings.LocaleIdentifier.Code == "ja";
        if (openedFromMenu) ShowMenu();
        else ShowPage(Chapter.Camera, 0);
    }

    private void ShowMenu(Chapter selected = Chapter.Intro)
    {
        var root = CreateScreen("How to use", japanese ? "Menu" : "MenuEn");
        if (!japanese)
            Label(root, Get("TourTitle"), 61, Color.white, new(.10f, .695f), new(.90f, .81f));

        Action(root, "Back", "TourBack", new(.066f, .85f), new(.46f, .92f), Close);
        Button selectedButton = null;
        foreach (Chapter chapter in System.Enum.GetValues(typeof(Chapter)))
        {
            float top = .637f - (int)chapter * .161f;
            bool intro = chapter == Chapter.Intro;
            var button = Action(root, chapter.ToString(), "Tour" + chapter + "Title",
                new(intro ? .21f : .15f, top - (intro ? .083f : .12f)),
                new(intro ? .79f : .85f, top), () => ShowPage(chapter, 0), true);
            if (chapter == selected) selectedButton = button;
        }
        Select(selectedButton);
    }

    // 章名と1始まりのページ番号を組み合わせて、画像と翻訳文のキーを作る。
    private void ShowPage(Chapter chapter, int index)
    {
        int count = chapter == Chapter.Places ? 2 : 4;
        bool last = index + 1 == count;
        bool intro = chapter == Chapter.Intro;
        string pageKey = chapter.ToString() + (index + 1);
        var root = CreateScreen(pageKey, "Page");

        Artwork(root, pageKey, new(.04f, .585f), new(.96f, .975f), true);
        var outline = Box(root, "Description Border", Border, 60, new(.058f, .215f), new(.942f, .578f));
        var paper = Box(outline.rectTransform, "Description", new Color(.965f, .98f, .975f), 54,
            new(.013f, .017f), new(.987f, .983f));
        Label(paper.rectTransform, Get("Tour" + pageKey), 34, Ink, new(.045f, .045f), new(.955f, .94f),
            TextAlignmentOptions.TopLeft);

        CreateProgress(root, chapter, index, count);
        var advance = Action(root, last ? "Done" : "Next", last ? "TourDone" : "TourNext",
            new(intro && !last ? .52f : .20f, .022f), new(intro && !last ? .94f : .80f, .147f),
            () =>
            {
                if (last) Finish(chapter);
                else ShowPage(chapter, index + 1);
            });

        // はじめには途中でも「完了」でメニューへ戻れる。
        if (intro && !last)
            Action(root, "Done", "TourDone", new(.06f, .022f), new(.48f, .147f), () => Finish(chapter));
        Select(advance);
    }

    private void CreateProgress(RectTransform parent, Chapter chapter, int index, int count)
    {
        var progress = Rect(parent, "Progress", new(.31f, .153f), new(.69f, .195f));
        if (count == 4)
            Artwork(progress, "Progress4_" + (index + 1), Vector2.zero, Vector2.one, true);

        // バーはページ選択にも使える。戻りたいページを直接選べる。
        for (int i = 0; i < count; i++)
        {
            int target = i;
            float left = (float)i / count;
            float right = (float)(i + 1) / count;
            var hit = Rect(progress, $"Page {i + 1} of {count}", new(left, 0), new(right, 1));
            var graphic = hit.gameObject.AddComponent<Image>();
            graphic.color = Color.clear;
            if (count == 2)
                Box(hit, "Indicator", i <= index ? Green : new Color(.70f, .75f, .72f), 5,
                    new(.04f, .375f), new(.96f, .625f));

            var button = hit.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => ShowPage(chapter, target));
        }
    }

    // タイトルから来たときは該当章のボタンへ戻り、カメラから来たときは案内を閉じる。
    private void Finish(Chapter chapter)
    {
        if (openedFromMenu) ShowMenu(chapter);
        else Close();
    }

    private RectTransform CreateScreen(string name, string background)
    {
        if (screen != null)
        {
            screen.SetActive(false);
            Destroy(screen);
        }
        var root = Rect(panel, name, Vector2.zero, Vector2.one);
        screen = root.gameObject;
        Artwork(root, background, Vector2.zero, Vector2.one);
        return root;
    }

    private void LateUpdate()
    {
        if (IsOpen) UpdateSafeArea();
    }

    // 画面上のピクセル座標をアンカーの比率へ変換し、ノッチなどを避けて案内を収める。
    private void UpdateSafeArea()
    {
        var safe = Screen.safeArea;
        safeArea.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
        safeArea.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
    }

    private string Get(string key) => strings.GetEntry(key)?.GetLocalizedString() ?? key;

    private Button Action(RectTransform parent, string name, string key, Vector2 min, Vector2 max,
        UnityAction callback, bool chapter = false)
    {
        var bounds = Rect(parent, name, min, max);
        if (japanese)
        {
            var art = Artwork(bounds, name, Vector2.zero, Vector2.one, true);
            // ボタン絵をターゲットにして、押した状態やキーボード選択を表示する。
            return ConfigureButton(bounds, art, callback);
        }

        var outline = Box(bounds, "Button Shape", chapter ? Border : Color.white, chapter ? 9 : 32,
            Vector2.zero, Vector2.one);
        if (chapter)
            Box(outline.rectTransform, "Button Face", Color.white, 7, new(.008f, .04f), new(.992f, .96f));
        Label(bounds, Get(key), chapter ? 36 : 40, chapter ? Ink : Green, new(.05f, .07f), new(.95f, .93f));
        return ConfigureButton(bounds, outline, callback);
    }

    // 透明な画像で押せる範囲を確保し、選択や押下の色変化はボタンの絵に反映する。
    private static Button ConfigureButton(RectTransform bounds, Graphic artwork, UnityAction callback)
    {
        var hit = bounds.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        var button = bounds.gameObject.AddComponent<Button>();
        button.targetGraphic = artwork;
        button.onClick.AddListener(callback);
        return button;
    }

    private static void Select(Button button)
    {
        // onClick 中に画面を切り替えた場合も、新しい画面へ選択を移す。
        if (EventSystem.current != null && button != null)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    private void Label(RectTransform parent, string contents, float size, Color color,
        Vector2 min, Vector2 max, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        var label = Rect(parent, "Text", min, max).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = contents;
        label.color = color;
        label.fontStyle = FontStyles.Bold;
        label.alignment = alignment;
        label.enableAutoSizing = true;
        label.fontSizeMin = size * .60f;
        label.fontSizeMax = size;
        label.overflowMode = TextOverflowModes.Truncate;
        label.raycastTarget = false;
    }

    // 案内用の画像をResourcesから読み込み、指定があれば比率を保って枠内に収める。
    private static RawImage Artwork(RectTransform parent, string asset, Vector2 min, Vector2 max, bool fit = false)
    {
        var bounds = Rect(parent, asset + " Bounds", min, max);
        var image = Rect(bounds, asset + " Artwork", Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>();
        image.texture = Resources.Load<Texture2D>("Walkthrough/" + asset);
        image.raycastTarget = false;
        if (fit && image.texture != null)
        {
            var fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = (float)image.texture.width / image.texture.height;
        }
        return image;
    }

    private static RoundedRectGraphic Box(RectTransform parent, string name, Color color, float radius,
        Vector2 min, Vector2 max)
    {
        var box = Rect(parent, name, min, max).gameObject.AddComponent<RoundedRectGraphic>();
        box.color = color;
        box.Radius = radius;
        box.raycastTarget = false;
        return box;
    }

    private static RectTransform Rect(RectTransform parent, string name, Vector2 min, Vector2 max)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }
}
