using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// シーン遷移と、現在の画面に重ねるクイズPrefabを管理する。
/// </summary>
public class SceneLoader  : MonoBehaviour
{
    public static SceneLoader Instance;

    [SerializeField] private GameObject quizPrefab;
    private GameObject quizInstance;

    // 複数のシーンから同じインスタンスを利用できるよう、最初の1つだけを保持する。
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
    
    // 対象がビルド対象シーンに登録されていることを確認してから、クイズを閉じて遷移する。
    public void ChangeScene(string sceneName)
    {
        //存在するか確認
        bool exists = false;
        for(int i=0; i<SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            string name = System.IO.Path.GetFileNameWithoutExtension(path);

            if (name==sceneName) { exists = true; break; }
        }

        if (exists)
        {
            CloseQuiz();
            SceneManager.LoadScene(sceneName);
        }
        else
            Debug.LogWarning($"Scene \"{sceneName}\" does not exist.");
    }

    /// <summary>
    /// クイズ画面のPrefabを表示します。
    /// </summary>
    public void ShowQuiz(int quizNumber)
    {
        if (quizPrefab == null)
        {
            Debug.LogError("クイズのPrefabが設定されていません。", this);
            return;
        }

        // すでに開いているクイズがあれば画面を再利用し、指定された問題を表示する。
        if (quizInstance != null)
        {
            quizInstance.SetActive(true);
        }
        else
        {
            quizInstance = Instantiate(quizPrefab, transform, false);
            quizInstance.name = "QuizInstance";
        }

        QuizManager quizManager = quizInstance.GetComponentInChildren<QuizManager>(true);
        if (quizManager == null)
        {
            Debug.LogError("クイズPrefabにQuizManagerがありません。", quizInstance);
            return;
        }

        quizManager.ShowQuiz(quizNumber);
    }

    /// <summary>
    /// 表示中のクイズ画面を閉じます。
    /// </summary>
    public void CloseQuiz()
    {
        if (quizInstance == null) return;

        // 破棄が反映される前に画面と入力を無効にし、インスタンスの参照を解放する。
        quizInstance.SetActive(false);
        Destroy(quizInstance);
        quizInstance = null;
    }
}
