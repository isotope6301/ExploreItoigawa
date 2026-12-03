using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

/// <summary>
/// ボタンのクリックとEscキーで、指定の画面へ戻る操作を提供する。
/// </summary>
[RequireComponent(typeof(Button))]
public class ReturnButton : MonoBehaviour
{
    //シーン追加して、戻る場面があれば同名要素作ってください
    private enum Scene
    {
        Title,CameraPermission,ScanQR,CloseQuiz
    }
    [SerializeField] Scene returnScene;
    private Button returnButton;

    void Awake()
    {
        returnButton = GetComponent<Button>();
        returnButton.onClick.AddListener(() =>
        {
            // CloseQuizは画面を重ねているクイズだけを閉じる。それ以外は列挙値をシーン名として使う。
            if (returnScene == Scene.CloseQuiz)
                SceneLoader.Instance.CloseQuiz();
            else
                SceneLoader.Instance.ChangeScene(returnScene.ToString());
        });
    }

    void Update()
    {
        //スマホで戻る操作をしたときにも動く
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            // Escもクリックと同じイベントを経由させ、戻る処理を共通化する。
            returnButton.onClick.Invoke();
        }
    }

}
