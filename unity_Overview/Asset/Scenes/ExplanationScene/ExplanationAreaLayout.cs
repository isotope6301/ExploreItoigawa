using System;
using System.Collections.Generic;
using TMPro;
using UniCSV;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization.Settings;

/// <summary>
/// 場所カードと地図を配置し、選択した場所の日英解説と交通情報を表示する。
/// </summary>
[ExecuteAlways]
public class ExplanationAreaLayout : MonoBehaviour
{
    [Serializable]
    private class TrafficSection
    {
        public string heading;
        [TextArea(2, 5)] public string body;
        public string headingEn;
        [TextArea(2, 5)] public string bodyEn;
    }

    [Serializable]
    // カードの写真・地図上の座標と、詳細表示に使う場所IDや交通情報をひもづける。
    private class AreaView
    {
        public string objectName;
        public string displayName;
        public string rubyText;
        public Sprite photo;
        [Range(0f, 1f)] public float mapX;
        [Range(0f, 1f)] public float mapY;
        public int textId;
        public string displayNameEn;
        public Sprite trafficMap;
        [TextArea(2, 6)] public string trafficMapKeyEn;
        public TrafficSection[] trafficSections;
    }

    [SerializeField] private RectTransform canvasRect;
    [SerializeField] private Sprite mapSprite;
    [SerializeField] private Sprite pinkSprite;
    [SerializeField] private Sprite pinkDotSprite;
    [SerializeField] private TMP_FontAsset areaFont;
    [SerializeField] private RubyTextMeshProUGUI selectionTitle;
    [SerializeField] private GameObject returnButton;
    [SerializeField] private TextAsset explanationCsv;
    [SerializeField] private AreaView[] areas;

    private static readonly Color Accent = new Color(1f, 0f, 0.31f, 1f);
    private static readonly Color PhotoWash = new Color32(30, 26, 23, 148);
    private static readonly Color AreaLabelColor = new Color32(250, 244, 232, 255);
    private static readonly Color AreaLabelShadow = new Color32(25, 22, 20, 145);
    private RectTransform mapRect;
    private readonly List<RectTransform> cards = new List<RectTransform>();
    private readonly List<RectTransform> mapPoints = new List<RectTransform>();
    private readonly List<RectTransform> connectorRects = new List<RectTransform>();
    private bool isBuilding;
    private RectTransform detailCanvas;
    private static readonly Color DetailGreen = new Color32(19, 91, 69, 255);
    private static readonly Color DetailPaper = new Color32(248, 243, 230, 255);
    private static readonly Color DetailInk = new Color32(20, 23, 20, 255);
    private bool isJapanese = true;
    private readonly Dictionary<int, (string Japanese, string English)> explanations = new();

    // ExecuteAlwaysにより、Editorでも有効化時にレイアウトを準備する。
    private void OnEnable()
    {
        RebuildLayout();
    }

    private void Start()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        // 他のシーンと同じ言語設定を使い、シーンを開くたびに表示へ反映する。
        isJapanese = SaveDataManager.Instance == null
            ? PlayerPrefs.GetInt("LANG_JA", 1) == 1
            : SaveDataManager.Instance.GetIsJa();
        ReadExplanations();
        selectionTitle.SetUneditedText(GetUiText("SelectArea"));
        selectionTitle.enableAutoSizing = true;
        selectionTitle.fontSizeMin = 20f;
        selectionTitle.fontSizeMax = 45f;
        StyleAreaLabel(selectionTitle);
        var returnLabel = returnButton.GetComponentInChildren<TMP_Text>();
        returnLabel.text = GetUiText("BackToTitle");
        returnLabel.fontStyle |= FontStyles.Bold;
        if (!isJapanese && mapRect != null)
        {
            AddEnglishStationLabel();
        }

        // 保存済みのカードにも、レイアウトを再生成した場合にも同じ処理を登録する。
        for (int i = 0; i < cards.Count; i++)
        {
            Button button = cards[i].GetComponent<Button>();
            AreaView area = areas[i];
            var label = cards[i].Find("RoundedPhotoMask/AreaName").GetComponent<RubyTextMeshProUGUI>();
            label.EnableRubyOverlay();
            label.SetUneditedText(isJapanese ? area.rubyText : area.displayNameEn);
            label.fontStyle |= FontStyles.Bold;
            button.onClick.AddListener(() => ShowDetails(area, button));
        }
    }

    // 場所名の表記が変わっても参照できるよう、本文を場所IDで保持する。
    // 実行時に生成する画面ラベルも、選択中のロケールから取得する。
    private static string GetUiText(string key) =>
        LocalizationSettings.StringDatabase.GetLocalizedString("Explanation", key);

    private void ReadExplanations()
    {
        // CSVの列順は場所ID、場所名、日本語文章、English Texts。
        foreach (var row in CsvParser.ParseFromString(explanationCsv.text, hasHeader: true, delimiter: Delimiter.Comma))
        {
            if (row.Count == 4 && int.TryParse(row[0], out int id))
            {
                explanations[id] = (row[2], row[3]);
            }
        }
    }

    private void AddEnglishStationLabel()
    {
        // 地図の余白を含めた実際の描画範囲にラベルを合わせる。
        var mapBounds = CreateRect("Map Image Bounds", mapRect);
        var fit = mapBounds.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectRatio = mapSprite.rect.width / mapSprite.rect.height;
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        var station = CreateRect("Itoigawa Station", mapBounds);
        station.anchorMin = new Vector2(0.25f, 0.692f);
        station.anchorMax = new Vector2(0.55f, 0.741f);
        station.offsetMin = station.offsetMax = Vector2.zero;
        var background = station.gameObject.AddComponent<RoundedRectGraphic>();
        background.color = DetailPaper;
        background.Radius = 5f;
        background.raycastTarget = false;
        var label = AddDetailText(station, "Label", GetUiText("ItoigawaStation"), 16f, DetailInk);
        Stretch(label.rectTransform);
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.enableAutoSizing = true;
        label.fontSizeMin = 6f;
        label.fontSizeMax = 16f;
    }

    private void ShowDetails(AreaView area, Button sourceButton)
    {
        if (detailCanvas != null)
        {
            return;
        }

        // 一覧の上に専用 Canvas を重ね、場所を開くたびに先頭に戻す。
        detailCanvas = CreateRect("ExplanationDetailCanvas", canvasRect);
        Stretch(detailCanvas);
        var canvas = detailCanvas.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = canvasRect.GetComponent<Canvas>().sortingOrder + 1;
        detailCanvas.gameObject.AddComponent<GraphicRaycaster>();
        detailCanvas.gameObject.AddComponent<Image>().color = DetailPaper;

        var back = CreateRect("BackButton", detailCanvas);
        back.anchorMin = back.anchorMax = back.pivot = new Vector2(0f, 1f);
        back.anchoredPosition = new Vector2(18f, -14f);
        back.sizeDelta = new Vector2(108f, 42f);
        var backBackground = back.gameObject.AddComponent<RoundedRectGraphic>();
        backBackground.color = DetailGreen;
        backBackground.Radius = 12f;
        var backButton = back.gameObject.AddComponent<Button>();
        backButton.targetGraphic = backBackground;
        backButton.navigation = new Navigation { mode = Navigation.Mode.None };
        var backLabel = AddDetailText(back, "Label", GetUiText("BackToAreas"), 20f, Color.white);
        Stretch(backLabel.rectTransform);
        backLabel.alignment = TextAlignmentOptions.Center;
        // 詳細を閉じたときに、一覧で開いた場所カードへ選択を戻す。
        backButton.onClick.AddListener(() =>
        {
            detailCanvas.gameObject.SetActive(false);
            Destroy(detailCanvas.gameObject);
            detailCanvas = null;
            sourceButton.Select();
        });
        backButton.Select();

        var scrollRect = CreateRect("Scroll View", detailCanvas);
        Stretch(scrollRect);
        scrollRect.offsetMax = new Vector2(0f, -70f);
        var detailScroll = scrollRect.gameObject.AddComponent<ScrollRect>();
        detailScroll.horizontal = false;
        detailScroll.movementType = ScrollRect.MovementType.Clamped;
        detailScroll.scrollSensitivity = 32f;

        // スクロール領域の外に出た本文をマスクし、上部の戻るボタンを固定する。
        var viewport = CreateRect("Viewport", scrollRect);
        Stretch(viewport);
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        detailScroll.viewport = viewport;

        var detailContent = CreateRect("VerticalLayout", viewport);
        detailContent.anchorMin = new Vector2(0f, 1f);
        detailContent.anchorMax = Vector2.one;
        detailContent.pivot = new Vector2(0.5f, 1f);
        detailContent.sizeDelta = Vector2.zero;
        detailContent.anchoredPosition = Vector2.zero;
        AddDetailLayout(detailContent, 18, 14);
        var fitter = detailContent.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        detailScroll.content = detailContent;

        // 選択言語に合わせて、タイトル・写真・本文・交通情報の順に詳細を組み立てる。
        var title = CreateRect("AreaName", detailContent).gameObject.AddComponent<RubyTextMeshProUGUI>();
        ConfigureDetailText(title, 32f, DetailInk);
        title.alignment = TextAlignmentOptions.Center;
        title.uneditedText = isJapanese ? area.rubyText.Replace("\n", "") : area.displayNameEn;
        AddDetailImage(detailContent, "AreaPhoto", area.photo, 340f);
        if (explanations.TryGetValue(area.textId, out var explanation))
        {
            var panel = CreateDetailCard(detailContent, "ExplanationFrame", new Color32(164, 151, 128, 255));
            var body = CreateRect("Explanation", panel).gameObject.AddComponent<RubyTextMeshProUGUI>();
            ConfigureDetailText(body, 22f, DetailInk);
            body.lineSpacing = isJapanese ? 22f : 7f;
            body.paragraphSpacing = 8f;
            body.SetUneditedText(isJapanese ? explanation.Japanese : explanation.English);
        }
        AddDetailText(detailContent, "TrafficHeading", GetUiText("TrafficHeading"), 26f, DetailGreen);
        AddDetailImage(detailContent, "TrafficMap", area.trafficMap, 380f);
        if (!isJapanese && area.trafficMap != null)
        {
            AddDetailText(detailContent, "TrafficMapKey", area.trafficMapKeyEn, 16f, DetailInk);
        }

        foreach (TrafficSection section in area.trafficSections ?? Array.Empty<TrafficSection>())
        {
            string heading = isJapanese ? section.heading : section.headingEn;
            var inner = CreateDetailCard(detailContent, heading, DetailGreen);
            AddDetailText(inner, "Heading", heading, 22f, DetailGreen);
            AddDetailText(inner, "Body", isJapanese ? section.body : section.bodyEn, 20f, DetailInk);
        }

        Canvas.ForceUpdateCanvases();
        detailScroll.verticalNormalizedPosition = 1f;
    }

    private static RectTransform CreateDetailCard(RectTransform parent, string name, Color border)
    {
        var card = CreateRect(name, parent);
        var outline = card.gameObject.AddComponent<RoundedRectGraphic>();
        outline.color = border;
        outline.Radius = 14f;
        outline.raycastTarget = false;
        AddDetailLayout(card, 2, 0);

        var inner = CreateRect("Card", card);
        var paper = inner.gameObject.AddComponent<RoundedRectGraphic>();
        paper.color = DetailPaper;
        paper.Radius = 12f;
        paper.raycastTarget = false;
        AddDetailLayout(inner, 14, 8);
        return inner;
    }

    // 余白を引いた画面幅と画像の比率から高さを計算し、画像ごとの上限を適用する。
    private void AddDetailImage(RectTransform parent, string name, Sprite sprite, float maxHeight)
    {
        if (sprite == null) return;

        var image = CreateRect(name, parent).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        var size = image.gameObject.AddComponent<LayoutElement>();
        size.preferredHeight = Mathf.Min(maxHeight, Mathf.Max(0f, canvasRect.rect.width - 36f) *
            sprite.rect.height / sprite.rect.width);
    }

    private TextMeshProUGUI AddDetailText(RectTransform parent, string name, string value, float size, Color color)
    {
        var label = CreateRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        ConfigureDetailText(label, size, color);
        label.text = value;
        return label;
    }

    private void ConfigureDetailText(TMP_Text label, float size, Color color)
    {
        label.font = areaFont;
        label.fontSize = size;
        label.fontStyle = FontStyles.Bold;
        label.color = color;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.Normal;
    }

    private static void AddDetailLayout(RectTransform rect, int padding, int spacing)
    {
        var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(padding, padding, padding, padding);
        layout.spacing = spacing;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    // UIの更新に合わせてカードと地図上の点を結ぶ線の位置を更新する。
    private void LateUpdate()
    {
        if (mapRect != null && connectorRects.Count == cards.Count && cards.Count == mapPoints.Count)
        {
            UpdateConnectors();
        }
    }

    // 保存済みの配置を優先し、必要な部品がそろわないときは上下2段のカードと中央の地図を組み直す。
    private void RebuildLayout()
    {
        if (isBuilding || canvasRect == null || mapSprite == null || pinkSprite == null || pinkDotSprite == null || areaFont == null || areas == null || areas.Length != 4)
        {
            return;
        }

        if (TryAdoptExistingLayout())
        {
            UpdateConnectors();
            return;
        }

        isBuilding = true;
        ClearOldLayout();
        cards.Clear();
        mapPoints.Clear();
        connectorRects.Clear();

        var verticalRect = CreateRect("VerticalLayout", canvasRect);
        verticalRect.anchorMin = new Vector2(0.04f, 0.015f);
        verticalRect.anchorMax = new Vector2(0.96f, 0.78f);
        verticalRect.offsetMin = Vector2.zero;
        verticalRect.offsetMax = Vector2.zero;
        verticalRect.SetAsLastSibling();

        var vertical = verticalRect.gameObject.AddComponent<VerticalLayoutGroup>();
        vertical.padding = new RectOffset(8, 8, 8, 8);
        vertical.spacing = 8f;
        vertical.childAlignment = TextAnchor.UpperCenter;
        vertical.childControlWidth = true;
        vertical.childControlHeight = true;
        vertical.childForceExpandWidth = true;
        vertical.childForceExpandHeight = false;

        var upperRow = CreateHorizontalRow("HorizontalLayout_上段", verticalRect);
        CreateAreaCard(areas[0], upperRow);
        CreateAreaCard(areas[1], upperRow);

        mapRect = CreateRect("Map", verticalRect);
        var mapImage = mapRect.gameObject.AddComponent<Image>();
        mapImage.sprite = mapSprite;
        mapImage.preserveAspect = true;
        mapImage.raycastTarget = false;
        var mapLayout = mapRect.gameObject.AddComponent<LayoutElement>();
        mapLayout.minHeight = 100f;
        mapLayout.flexibleHeight = 1f;
        mapLayout.flexibleWidth = 1f;

        var lowerRow = CreateHorizontalRow("HorizontalLayout_下段", verticalRect);
        CreateAreaCard(areas[2], lowerRow);
        CreateAreaCard(areas[3], lowerRow);

        CreateMapConnectors();
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(verticalRect);
        Canvas.ForceUpdateCanvases();
        UpdateConnectors();
        isBuilding = false;

#if UNITY_EDITOR
        if (!Application.isPlaying && gameObject.scene.IsValid())
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }

    // カード・地点・線が全件見つかった場合に、その参照を同じエリア順で登録する。
    private bool TryAdoptExistingLayout()
    {
        var verticalRect = canvasRect.Find("VerticalLayout") as RectTransform;
        if (verticalRect == null) return false;

        var upperRow = verticalRect.Find("HorizontalLayout_上段");
        var lowerRow = verticalRect.Find("HorizontalLayout_下段");
        var foundMap = verticalRect.Find("Map") as RectTransform;
        if (upperRow == null || lowerRow == null || foundMap == null) return false;

        var foundCards = new List<RectTransform>(areas.Length);
        var foundPoints = new List<RectTransform>(areas.Length);
        var foundConnectors = new List<RectTransform>(areas.Length);
        for (int i = 0; i < areas.Length; i++)
        {
            Transform row = i < 2 ? upperRow : lowerRow;
            var card = row.Find(areas[i].objectName + "Button") as RectTransform;
            var point = foundMap.Find(areas[i].objectName + "MapPoint") as RectTransform;
            var connector = foundMap.Find(areas[i].objectName + "Connector") as RectTransform;
            if (card == null || point == null || connector == null) return false;
            foundCards.Add(card);
            foundPoints.Add(point);
            foundConnectors.Add(connector);
        }

        mapRect = foundMap;
        cards.Clear();
        cards.AddRange(foundCards);
        foreach (var card in foundCards)
        {
            var cardGraphic = card.GetComponent<RoundedRectGraphic>();
            if (cardGraphic != null) cardGraphic.color = Accent;
            var title = card.Find("RoundedPhotoMask/AreaName")?.GetComponent<RubyTextMeshProUGUI>();
            if (title != null) StyleAreaLabel(title);
            var wash = card.Find("RoundedPhotoMask/PhotoWash")?.GetComponent<RoundedRectGraphic>();
            if (wash != null) wash.color = PhotoWash;
        }
        mapPoints.Clear();
        mapPoints.AddRange(foundPoints);
        connectorRects.Clear();
        connectorRects.AddRange(foundConnectors);
        return true;
    }

    private void ClearOldLayout()
    {
        var oldLayout = canvasRect.Find("VerticalLayout");
        if (oldLayout == null) return;

        oldLayout.gameObject.SetActive(false);
        if (Application.isPlaying)
        {
            Destroy(oldLayout.gameObject);
        }
        else
        {
            DestroyImmediate(oldLayout.gameObject);
        }
    }

    private static RectTransform CreateHorizontalRow(string objectName, RectTransform parent)
    {
        var row = CreateRect(objectName, parent);
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        var rowSize = row.gameObject.AddComponent<LayoutElement>();
        rowSize.minHeight = 90f;
        rowSize.preferredHeight = 105f;
        rowSize.flexibleHeight = 0f;
        return row;
    }

    private void CreateAreaCard(AreaView area, RectTransform row)
    {
        var buttonRect = CreateRect(area.objectName + "Button", row);
        var background = buttonRect.gameObject.AddComponent<RoundedRectGraphic>();
        background.color = Accent;
        background.Radius = 18f;
        background.CornerSegments = 8;

        var button = buttonRect.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        cards.Add(buttonRect);

        // カードの縁を残して内側に角丸マスクを作り、写真と文字の背景を同じ形で切り抜く。
        var maskRect = CreateRect("RoundedPhotoMask", buttonRect);
        maskRect.anchorMin = Vector2.zero;
        maskRect.anchorMax = Vector2.one;
        maskRect.offsetMin = new Vector2(4f, 4f);
        maskRect.offsetMax = new Vector2(-4f, -4f);
        var maskGraphic = maskRect.gameObject.AddComponent<RoundedRectGraphic>();
        maskGraphic.color = Color.white;
        maskGraphic.raycastTarget = false;
        maskGraphic.Radius = 14f;
        maskGraphic.CornerSegments = 8;
        var mask = maskRect.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        var photoRect = CreateRect("Photo", maskRect);
        photoRect.anchorMin = Vector2.zero;
        photoRect.anchorMax = Vector2.one;
        photoRect.offsetMin = Vector2.zero;
        photoRect.offsetMax = Vector2.zero;
        var photo = photoRect.gameObject.AddComponent<Image>();
        photo.sprite = area.photo;
        photo.preserveAspect = false;
        photo.raycastTarget = false;

        var washRect = CreateRect("PhotoWash", maskRect);
        washRect.anchorMin = Vector2.zero;
        washRect.anchorMax = Vector2.one;
        washRect.offsetMin = Vector2.zero;
        washRect.offsetMax = Vector2.zero;
        var wash = washRect.gameObject.AddComponent<RoundedRectGraphic>();
        wash.color = PhotoWash;
        wash.Radius = 14f;
        wash.CornerSegments = 8;
        wash.raycastTarget = false;

        var titleRect = CreateRect("AreaName", maskRect);
        titleRect.anchorMin = new Vector2(0.02f, 0.08f);
        titleRect.anchorMax = new Vector2(0.98f, 0.92f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;
        var title = titleRect.gameObject.AddComponent<RubyTextMeshProUGUI>();
        title.uneditedText = string.IsNullOrEmpty(area.rubyText) ? area.displayName : area.rubyText;
        title.font = areaFont;
        title.fontSize = 30f;
        title.enableAutoSizing = true;
        title.fontSizeMin = 14f;
        title.fontSizeMax = 30f;
        title.fontStyle = FontStyles.Bold;
        title.alignment = TextAlignmentOptions.Center;
        title.textWrappingMode = TextWrappingModes.Normal;
        title.raycastTarget = false;
        titleRect.gameObject.AddComponent<Shadow>();
        StyleAreaLabel(title);
    }

    private static void StyleAreaLabel(RubyTextMeshProUGUI label)
    {
        label.color = AreaLabelColor;
        label.outlineWidth = 0f;
        if (label.TryGetComponent(out Shadow shadow))
        {
            shadow.effectColor = AreaLabelShadow;
            shadow.effectDistance = new Vector2(0f, -1f);
        }
    }

    // エリア順に線と地点マーカーを用意し、マーカーを地図上の相対座標に固定する。
    private void CreateMapConnectors()
    {
        for (int i = 0; i < areas.Length; i++)
        {
            var line = CreateRect(areas[i].objectName + "Connector", mapRect);
            line.anchorMin = line.anchorMax = new Vector2(0.5f, 0.5f);
            var image = line.gameObject.AddComponent<Image>();
            image.sprite = pinkSprite;
            image.color = Accent;
            image.raycastTarget = false;
            connectorRects.Add(line);

            var point = CreateRect(areas[i].objectName + "MapPoint", mapRect);
            point.anchorMin = point.anchorMax = new Vector2(areas[i].mapX, areas[i].mapY);
            point.sizeDelta = new Vector2(14f, 14f);
            var dot = point.gameObject.AddComponent<Image>();
            dot.sprite = pinkDotSprite;
            dot.color = Accent;
            dot.raycastTarget = false;
            mapPoints.Add(point);
        }
    }

    private void UpdateConnectors()
    {
        // 地図画像の縦横比を維持したときに生じる余白を除いて、地点を配置する。
        Vector2 mapSize = mapRect.rect.size;
        Vector2 spriteSize = mapSprite.rect.size;
        float scale = Mathf.Min(mapSize.x / spriteSize.x, mapSize.y / spriteSize.y);
        Vector2 imageSize = spriteSize * scale;
        for (int i = 0; i < connectorRects.Count; i++)
        {
            RectTransform point = mapPoints[i];
            point.anchoredPosition = Vector2.Scale(imageSize - mapSize, point.anchorMin - mapRect.pivot);

            bool upperCard = i < 2;
            RectTransform card = cards[i];
            Vector3 cardEdge = card.TransformPoint(new Vector3(0f, upperCard ? -card.rect.height * 0.5f : card.rect.height * 0.5f, 0f));
            Vector3 pointWorld = point.TransformPoint(Vector3.zero);
            // カードの端と地点を地図のローカル座標にそろえ、線の中心・長さ・角度を求める。
            Vector2 start = mapRect.InverseTransformPoint(cardEdge);
            Vector2 end = mapRect.InverseTransformPoint(pointWorld);
            Vector2 delta = end - start;

            RectTransform line = connectorRects[i];
            line.anchoredPosition = (start + end) * 0.5f;
            line.sizeDelta = new Vector2(delta.magnitude, 5f);
            line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }
    }

    private static RectTransform CreateRect(string objectName, RectTransform parent)
    {
        var child = new GameObject(objectName, typeof(RectTransform));
        var rect = child.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        return rect;
    }
}
