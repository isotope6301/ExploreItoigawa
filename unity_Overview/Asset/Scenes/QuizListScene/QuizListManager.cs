using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization.Settings;

/// <summary>
/// CSVからクイズ一覧を生成し、直近の正誤と特典の解放状態を表示する。
/// </summary>
public class QuizListManager : MonoBehaviour
{
    [SerializeField] private TextAsset quizCsv;
    [SerializeField] private ScrollRect quizScroll;
    [SerializeField] private Button quizRow;
    [SerializeField] private Image quizStatusIcon;
    [SerializeField] private Sprite correctIcon;
    [SerializeField] private Sprite incorrectIcon;
    [SerializeField] private Button rewardButton;
    [SerializeField] private GameObject rewardLock;
    [SerializeField] private RubyTextMeshProUGUI rewardLabel;

    private const string RewardUrl = "https://www.youtube.com/watch?v=WHQGp3vYkT0";
    private readonly HashSet<int> quizIds = new();
    private readonly List<(int quizId, Image icon)> quizStatusIcons = new();
    private SaveDataManager saveData;

    // Kept for the archived QuizList scene.
    [SerializeField] private Button[] buttons;
    [SerializeField] private GameObject quizListCanvas;

    private void Start()
    {
        // スクロール一覧が設定された現行画面では、保存データの更新を購読して表示を追従させる。
        if (quizScroll != null)
        {
            saveData = SaveDataManager.Instance;
            PopulateQuizList();
            if (rewardButton != null)
                rewardButton.onClick.AddListener(OpenReward);
            if (saveData != null)
                saveData.QuizProgressChanged += RefreshProgress;
            RefreshProgress();
            return;
        }

        // 保存されている旧画面では、Inspectorに登録済みのボタンとCanvasを使う。
        if (quizListCanvas == null)
        {
            Debug.LogError("QuizListCanvasが設定されていません。", this);
            return;
        }

        quizListCanvas.SetActive(false);

        if (buttons == null)
        {
            Debug.LogError("buttonsが設定されていません。", this);
            return;
        }

        foreach (Button button in buttons)
        {
            if (button == null)
            {
                Debug.LogWarning("buttons配列に未設定の要素があります。", this);
                continue;
            }

            button.onClick.AddListener(ShowQuizListCanvas);
        }
    }

    // CSVの行を表示言語に合わせてボタンに変換し、選択時にクイズIDを渡す。
    private void PopulateQuizList()
    {
        if (quizCsv == null || quizScroll.content == null || quizRow == null)
        {
            Debug.LogError("クイズ一覧のCSV、Content、または行テンプレートが設定されていません。", this);
            return;
        }

        var rows = QuizManager.ParseCsv(quizCsv.text);
        quizRow.gameObject.SetActive(false);
        if (rows.Count < 2) return;

        var columns = QuizManager.GetCsvColumns(rows[0]);
        bool isJapanese = SaveDataManager.Instance == null || SaveDataManager.Instance.GetIsJa();
        string titleColumn = isJapanese ? "location_ja" : "location_en";
        for (int i = 1; i < rows.Count; i++)
        {
            var data = rows[i];
            if (!QuizManager.TryGetColumn(data, columns, "quiz_id", out string id) ||
                !int.TryParse(id, out int quizId))
                continue;

            quizIds.Add(quizId);
            if (!QuizManager.TryGetColumn(data, columns, titleColumn, out string title))
                continue;

            Button button = Instantiate(quizRow, quizScroll.content, false);
            button.GetComponentInChildren<RubyTextMeshProUGUI>(true).SetUneditedText(title);
            button.onClick.AddListener(() => SceneLoader.Instance.ShowQuiz(quizId));
            if (quizStatusIcon != null)
            {
                // テンプレートで指定したアイコンの位置から、複製先の対応する画像を見つける。
                int iconIndex = quizStatusIcon.transform.GetSiblingIndex();
                Image icon = button.transform.GetChild(iconIndex).GetComponent<Image>();
                quizStatusIcons.Add((quizId, icon));
            }
            button.gameObject.SetActive(true);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(quizScroll.content);
        quizScroll.verticalNormalizedPosition = 1;
    }

    // シーン終了時に、シーンをまたぐ保存マネージャーから購読を解除する。
    private void OnDestroy()
    {
        if (saveData != null)
            saveData.QuizProgressChanged -= RefreshProgress;
    }

    private void RefreshProgress()
    {
        // 一覧には直近の回答結果を表示し、未回答の行には画像を出さない。
        foreach (var (quizId, icon) in quizStatusIcons)
        {
            var status = saveData?.GetQuizAnswerStatus(quizId);
            icon.sprite = status switch
            {
                SaveDataManager.QuizAnswerStatus.Correct => correctIcon,
                SaveDataManager.QuizAnswerStatus.Incorrect => incorrectIcon,
                _ => null
            };
            icon.enabled = icon.sprite != null;
        }

        if (rewardButton != null)
            RefreshRewardButton();
    }

    private void RefreshRewardButton()
    {
        // CSVに登録されている全問に一度でも正解したら、特典を解放する。
        bool unlocked = saveData != null && quizIds.Count > 0;
        if (unlocked)
        {
            foreach (int quizId in quizIds)
            {
                if (saveData.GetQuizCorrectFlag(quizId)) continue;
                unlocked = false;
                break;
            }
        }

        rewardButton.interactable = unlocked;
        rewardLock.SetActive(!unlocked);
        // ロック中は旧クイズ一覧と同じ既存キーを、共有IDで参照する。
        rewardLabel.SetUneditedText(unlocked
            ? LocalizationSettings.StringDatabase.GetLocalizedString("Quiz", "WatchReward")
            : LocalizationSettings.StringDatabase.GetLocalizedString("Quiz", 2781612560384L));
    }

    private void OpenReward()
    {
        if (rewardButton.interactable)
            Application.OpenURL(RewardUrl);
    }

    private void ShowQuizListCanvas()
    {
        if (quizListCanvas != null)
        {
            quizListCanvas.SetActive(true);
        }
    }
}
