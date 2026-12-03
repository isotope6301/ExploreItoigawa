using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Localization.Settings;

/// <summary>
/// シーンをまたいで表示言語とクイズの進捗をPlayerPrefsで管理する。
/// </summary>
public class SaveDataManager : MonoBehaviour
{
    public enum QuizAnswerStatus
    {
        Unanswered = 0,
        Correct = 1,
        Incorrect = 2
    }

    // 一覧表示用の直近の正誤と、特典判定用の正解済み履歴を別々に保存する。
    private const string QuizAnswerStatusKey = "QUIZ_ANSWER_STATUS";
    private const string QuizCorrectFlagKey = "QUIZ_CORRECT_FLAG";

    public static SaveDataManager Instance;

    // 保存後に一覧などの購読先へ通知し、アイコンや特典の表示を更新できるようにする。
    public event System.Action QuizProgressChanged;

    // 保存の窓口をシーン間で共有し、後から生成された重複インスタンスを破棄する。
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(this.gameObject);
        }
        else
        {
            Destroy(this.gameObject);
        }
    }
/// <summary>
/// 各クイズに正解したか
/// </summary>
    public void SetQuizCorrectFlag(int n, bool f=true){
        PlayerPrefs.SetInt(QuizCorrectFlagKey + n, f ? 1 : 0);
        PlayerPrefs.Save();
        QuizProgressChanged?.Invoke();
    }
    // 指定のクイズに一度でも正解したかを返す。キーがない場合は未達成として扱う。
    public bool GetQuizCorrectFlag(int n){
        return PlayerPrefs.GetInt(QuizCorrectFlagKey + n, 0) == 1;
    }

    /// <summary>
    /// クイズIDごとに直近の回答状態を保存する。正解済みの履歴も更新する。
    /// </summary>
    public void SetQuizAnswerStatus(int quizId, QuizAnswerStatus status)
    {
        PlayerPrefs.SetInt(QuizAnswerStatusKey + quizId, (int)status);
        if (status == QuizAnswerStatus.Correct)
            PlayerPrefs.SetInt(QuizCorrectFlagKey + quizId, 1);

        PlayerPrefs.Save();
        QuizProgressChanged?.Invoke();
    }

    /// <summary>
    /// 直近の回答状態を返す。旧データに正解履歴があれば正解として扱う。
    /// </summary>
    public QuizAnswerStatus GetQuizAnswerStatus(int quizId)
    {
        int savedStatus = PlayerPrefs.GetInt(QuizAnswerStatusKey + quizId, -1);
        return savedStatus switch
        {
            (int)QuizAnswerStatus.Correct => QuizAnswerStatus.Correct,
            (int)QuizAnswerStatus.Incorrect => QuizAnswerStatus.Incorrect,
            (int)QuizAnswerStatus.Unanswered => QuizAnswerStatus.Unanswered,
            _ => GetQuizCorrectFlag(quizId) ? QuizAnswerStatus.Correct : QuizAnswerStatus.Unanswered
        };
    }

/// <summary>
/// 言語が日本語か
/// </summary>
    public void SetIsJa(bool f){ PlayerPrefs.SetInt("LANG_JA", f ? 1 : 0);}
    // 初回起動などで設定が保存されていない場合は日本語を使う。
    public bool GetIsJa(){return PlayerPrefs.GetInt("LANG_JA", 1) == 1;}

}
