using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// AR内のボタンのOnClickを処理する
/// </summary>
public class ARButtonsManager : MonoBehaviour
{
    
    [SerializeField] int arNum;
    [SerializeField] int sceneNum;

    [SerializeField] private NextButton[] nextButtons;
    [System.Serializable]public class NextButton{
        public Button button;
        public int ARNum;
        public int SceneNum;
        }

    [SerializeField] private Button[] explanationButtons;

    [SerializeField] private QuizButton[] quizButtons;
    [System.Serializable]public class QuizButton{
        public Button button;
        public int QuizNum;
        }

    ARExplanationManager explanationManager;

    void Start()
    {
        explanationManager = FindAnyObjectByType<ARExplanationManager>();
        
        // Inspectorで指定したAR番号とシーン番号を、移動先として各ボタンに割り当てる。
        foreach (var nextButton in nextButtons)
        {
            nextButton.button.onClick.AddListener(() =>
            {
                Debug.Log("Button Click");
                Debug.Log(nextButton);
                Debug.Log(ARManager.Instance);

                bool b = ARManager.Instance.DisplayAR(
                    nextButton.ARNum,
                    nextButton.SceneNum
                );
                if (!b) Debug.Log($"({nextButton.ARNum},{nextButton.SceneNum})は存在しないARです。");
                Debug.Log("DisplayAR End");
            });
        }

        // クイズが割り当てられているボタンから、同じクイズ表示処理を呼び出す。
        foreach (var quizButton in quizButtons)
        {
            if (quizButton.button == null || quizButton.QuizNum < 0) continue;
            quizButton.button.onClick.AddListener(() => SceneLoader.Instance.ShowQuiz(quizButton.QuizNum));
        }

        for (int i=0; i<explanationButtons.Length; i++)
        {
            // クリック時に各ボタンの文番号を参照できるよう、この周回の番号を個別に保持する。
            int j = i;
            explanationButtons[i].onClick.AddListener(() =>
            {
                explanationManager.MakeExplanation(arNum, sceneNum, j);
            });
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
