using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine.Localization.Settings;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// クイズの出題、選択肢の生成、採点、結果表示を管理する。
/// </summary>
public class QuizManager : MonoBehaviour
{
    [SerializeField] private TextAsset quizCsv;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text questionText;
    [SerializeField] private TMP_Text answer0Text;
    [SerializeField] private TMP_Text answer1Text;
    [SerializeField] private TMP_Text answer2Text;
    [SerializeField] private GameObject questionPanel;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private Image resultImage;
    [SerializeField] private ScrollRect resultScroll;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button closeResultButton;
    [SerializeField] private TMP_Text closeResultText;
    [SerializeField] private Sprite correctJapanese;
    [SerializeField] private Sprite incorrectJapanese;
    [SerializeField] private Sprite correctEnglish;
    [SerializeField] private Sprite incorrectEnglish;

    private Button[] answerButtons;
    private int activeQuizNumber;
    private int correctAnswerIndex = -1;
    private string correctAnswer;
    private string explanation;
    private bool isJapanese;


    private void Awake()
    {
        if (closeResultButton != null)
            closeResultButton.onClick.AddListener(() => SceneLoader.Instance.CloseQuiz());

        if (answer0Text == null || answer1Text == null || answer2Text == null) return;

        answerButtons = new[]
        {
            answer0Text.GetComponentInParent<Button>(),
            answer1Text.GetComponentInParent<Button>(),
            answer2Text.GetComponentInParent<Button>()
        };

        for (int i = 0; i < answerButtons.Length; i++)
        {
            int answerIndex = i;
            answerButtons[i].onClick.AddListener(() => SelectAnswer(answerIndex));
            answerButtons[i].interactable = false;
        }
    }

    // 1問分のタイトル、問題、選択肢、解説を日英の組で保持する。
    private class QuizData
    {
        public string titleJa;
        public string titleEn;
        public string questionJa;
        public string questionEn;
        public string correctJa;
        public string correctEn;
        public string explanationJa;
        public string explanationEn;
        public readonly List<(string ja, string en)> wrongAnswers = new List<(string ja, string en)>();
    }

    /// <summary>
    /// 指定した番号のクイズをCSVから読み込み、画面に表示します。
    /// </summary>
    public void ShowQuiz(int quizNumber)
    {
        // 正解位置を無効にして、初期化中や採点後に回答を受け付けないようにする。
        correctAnswerIndex = -1;
        if (resultPanel != null) resultPanel.SetActive(false);
        if (questionPanel != null) questionPanel.SetActive(true);
        if (answerButtons != null)
        {
            foreach (Button button in answerButtons)
                button.interactable = false;
        }

        if (quizCsv == null)
        {
            Debug.LogError("クイズCSVが設定されていません。", this);
            return;
        }

        isJapanese = SaveDataManager.Instance == null || SaveDataManager.Instance.GetIsJa();
        if (!TryGetQuiz(quizNumber, out QuizData quiz))
        {
            Debug.LogError($"クイズ番号 {quizNumber} がCSVに見つかりません。", this);
            return;
        }

        List<string> wrongAnswers = new List<string>();
        foreach (var wrongAnswer in quiz.wrongAnswers)
        {
            string answer = isJapanese ? wrongAnswer.ja : wrongAnswer.en;
            if (!string.IsNullOrWhiteSpace(answer)) wrongAnswers.Add(answer);
        }

        if (wrongAnswers.Count < 2)
        {
            Debug.LogError($"クイズ番号 {quizNumber} の誤答が2つ未満です。", this);
            return;
        }

        // 誤答候補から2件を選び、3つの位置のどこに正解を入れるかもランダムに決める。
        Shuffle(wrongAnswers);
        activeQuizNumber = quizNumber;
        correctAnswer = isJapanese ? quiz.correctJa : quiz.correctEn;
        explanation = isJapanese ? quiz.explanationJa : quiz.explanationEn;
        correctAnswerIndex = UnityEngine.Random.Range(0, 3);
        List<string> answers = new List<string> { wrongAnswers[0], wrongAnswers[1] };
        answers.Insert(correctAnswerIndex, correctAnswer);

        if (answerButtons != null)
        {
            foreach (Button button in answerButtons)
            {
                button.gameObject.SetActive(true);
                button.interactable = true;
            }
        }

        SetText(titleText, isJapanese ? quiz.titleJa : quiz.titleEn, "title");
        SetText(questionText, isJapanese ? quiz.questionJa : quiz.questionEn, "question");
        SetText(answer0Text, answers[0], "A0");
        SetText(answer1Text, answers[1], "A1");
        SetText(answer2Text, answers[2], "A2");
    }

    // 選択肢の位置で正誤を判定し、進捗を保存して結果パネルに切り替える。
    private void SelectAnswer(int answerIndex)
    {
        if (correctAnswerIndex < 0 || resultPanel == null) return;

        bool isCorrect = answerIndex == correctAnswerIndex;
        correctAnswerIndex = -1;
        // 正解・不正解のどちらも、出題元に関係なくクイズIDで保存する。
        if (SaveDataManager.Instance != null)
        {
            var status = isCorrect
                ? SaveDataManager.QuizAnswerStatus.Correct
                : SaveDataManager.QuizAnswerStatus.Incorrect;
            SaveDataManager.Instance.SetQuizAnswerStatus(activeQuizNumber, status);
        }

        resultImage.sprite = isJapanese
            ? (isCorrect ? correctJapanese : incorrectJapanese)
            : (isCorrect ? correctEnglish : incorrectEnglish);
        // 正解の挿入位置も翻訳テーブルで指定する。
        string details = LocalizationSettings.StringDatabase.GetLocalizedString(
            "Quiz", "CorrectAnswer", arguments: new object[] { correctAnswer });
        if (!string.IsNullOrWhiteSpace(explanation))
            details += "\n\n" + explanation;

        questionPanel.SetActive(false);
        resultPanel.SetActive(true);
        SetText(resultText, details, "result");
        SetText(closeResultText, LocalizationSettings.StringDatabase.GetLocalizedString("Quiz", "CloseResult"), "close");
        // 解説の長さをレイアウトに反映してから、前回の慣性を止めて表示位置を先頭へ戻す。
        LayoutRebuilder.ForceRebuildLayoutImmediate(resultScroll.content);
        resultScroll.StopMovement();
        resultScroll.verticalNormalizedPosition = 1;
    }

    // 行番号ではなくクイズIDで検索し、列名から日英のデータを取り出す。
    private bool TryGetQuiz(int quizNumber, out QuizData result)
    {
        result = null;
        List<List<string>> rows = ParseCsv(quizCsv.text);
        if (rows.Count < 2) return false;

        Dictionary<string, int> columns = GetCsvColumns(rows[0]);

        for (int i = 1; i < rows.Count; i++)
        {
            List<string> row = rows[i];
            if (!TryGetColumn(row, columns, "quiz_id", out string idText) ||
                !int.TryParse(idText, out int id) || id != quizNumber)
                continue;

            if (!TryGetColumn(row, columns, "location_ja", out string titleJa) ||
                !TryGetColumn(row, columns, "location_en", out string titleEn) ||
                !TryGetColumn(row, columns, "question_ja", out string questionJa) ||
                !TryGetColumn(row, columns, "question_en", out string questionEn) ||
                !TryGetColumn(row, columns, "correct_ja", out string correctJa) ||
                !TryGetColumn(row, columns, "correct_en", out string correctEn))
                return false;

            TryGetColumn(row, columns, "explanation_ja", out string explanationJa);
            TryGetColumn(row, columns, "explanation_en", out string explanationEn);
            result = new QuizData
            {
                titleJa = titleJa,
                titleEn = titleEn,
                questionJa = questionJa,
                questionEn = questionEn,
                correctJa = correctJa,
                correctEn = correctEn,
                explanationJa = explanationJa,
                explanationEn = explanationEn
            };

            for (int wrongNumber = 1; wrongNumber <= 3; wrongNumber++)
            {
                if (TryGetColumn(row, columns, $"wrong_{wrongNumber}_ja", out string wrongJa) &&
                    TryGetColumn(row, columns, $"wrong_{wrongNumber}_en", out string wrongEn) &&
                    (!string.IsNullOrWhiteSpace(wrongJa) || !string.IsNullOrWhiteSpace(wrongEn)))
                    result.wrongAnswers.Add((wrongJa, wrongEn));
            }

            return true;
        }

        return false;
    }

    // ヘッダーの前後空白と大文字・小文字の違いを吸収して列位置を引けるようにする。
    internal static Dictionary<string, int> GetCsvColumns(List<string> header)
    {
        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < header.Count; i++)
            columns[header[i].Trim()] = i;
        return columns;
    }

    internal static bool TryGetColumn(List<string> row, Dictionary<string, int> columns, string columnName, out string value)
    {
        value = string.Empty;
        if (!columns.TryGetValue(columnName, out int index) || index >= row.Count) return false;
        value = row[index];
        return true;
    }

    // 引用符内のカンマ・改行をセルの一部として扱い、連続する二重引用符は1文字に戻す。
    internal static List<List<string>> ParseCsv(string text)
    {
        List<List<string>> rows = new List<List<string>>();
        List<string> row = new List<string>();
        System.Text.StringBuilder field = new System.Text.StringBuilder();
        bool insideQuotes = false;

        for (int i = 0; i < text.Length; i++)
        {
            char current = text[i];
            if (current == '"')
            {
                if (insideQuotes && i + 1 < text.Length && text[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else
                {
                    insideQuotes = !insideQuotes;
                }
            }
            else if (current == ',' && !insideQuotes)
            {
                row.Add(field.ToString());
                field.Clear();
            }
            else if ((current == '\n' || current == '\r') && !insideQuotes)
            {
                if (current == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                row.Add(field.ToString());
                field.Clear();
                if (row.Exists(value => !string.IsNullOrWhiteSpace(value))) rows.Add(row);
                row = new List<string>();
            }
            else
            {
                field.Append(current);
            }
        }

        // 末尾に改行がなくても、最後のセルと行を取り込む。
        row.Add(field.ToString());
        if (row.Exists(value => !string.IsNullOrWhiteSpace(value))) rows.Add(row);
        return rows;
    }

    // 末尾から順に未確定の範囲と交換する、Fisher–Yates方式で並べ替える。
    private static void Shuffle<T>(IList<T> items)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int swapIndex = UnityEngine.Random.Range(0, i + 1);
            (items[i], items[swapIndex]) = (items[swapIndex], items[i]);
        }
    }

    private void SetText(TMP_Text target, string value, string objectName)
    {
        if (target == null)
        {
            Debug.LogError($"QuizManagerの{objectName}参照が設定されていません。", this);
            return;
        }

        // ルビ対応コンポーネントには、ルビタグを含んだ原文を渡す。
        if (target is RubyTextMeshProUGUI rubyText)
            rubyText.SetUneditedText(value);
        else
            target.text = value;
    }
}
