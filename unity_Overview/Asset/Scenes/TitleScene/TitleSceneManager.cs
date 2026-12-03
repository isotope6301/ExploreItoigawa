using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using TMPro;

/// <summary>
/// タイトル画面のメニュー、終了確認、表示言語を管理する。
/// </summary>
public class TitleSceneManager : MonoBehaviour
{

    [SerializeField] TMP_Text versionText;
    
    [SerializeField] private Image nationalFlagImage;
    [SerializeField] private Sprite[] nationalFlagSprites;

    [SerializeField] private GameObject escCanvas;
    [SerializeField] Button quitButton;
    [SerializeField] Button backButton;

    [Space(10)]
    [SerializeField] Button scanQRButton;
    [SerializeField] Button explanationButton;
    [SerializeField] Button quizButton;
    [SerializeField] Button langChangeButton;
    [SerializeField] Button usageButton;
    private Walkthrough walkthrough;

    public void Start(){
        // タイトルに戻ったときも、保存した言語を先に画面へ反映する。
        ApplyLanguage(SaveDataManager.Instance.GetIsJa());

        //終了メニュー
        quitButton.onClick.AddListener(()=>{Application.Quit();});
        backButton.onClick.AddListener(()=>{escCanvas.SetActive(false);});
        escCanvas.SetActive(false);
    
        //バージョン表示
        versionText.text = $"ver:{Application.version}";

        //UIボタン
        scanQRButton.onClick.AddListener(()=>{SceneLoader.Instance.ChangeScene("CameraPermission");});
        quizButton.onClick.AddListener(()=>{SceneLoader.Instance.ChangeScene("QuizList");});
        explanationButton.onClick.AddListener(()=>{SceneLoader.Instance.ChangeScene("Explanation");});
        walkthrough = gameObject.AddComponent<Walkthrough>();
        usageButton.onClick.AddListener(() => walkthrough.OpenMenu(versionText.font));

        //言語変更
        langChangeButton.onClick.AddListener(() =>
        {
            bool isJapanese = !SaveDataManager.Instance.GetIsJa();
            ApplyLanguage(isJapanese);
            SaveDataManager.Instance.SetIsJa(isJapanese);
        });
    }

    // 翻訳に使うロケールと、言語ボタンの国旗を同時に切り替える。
    private void ApplyLanguage(bool isJapanese)
    {
        LocalizationSettings.SelectedLocale =
            LocalizationSettings.AvailableLocales.GetLocale(isJapanese ? "ja" : "en");
        nationalFlagImage.sprite = nationalFlagSprites[isJapanese ? 0 : 1];
    }

    void Update()
    {
        // Escは表示中の使い方案内を優先して閉じ、案内が閉じているときは終了メニューを開く。
        if (Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
        if (walkthrough != null && walkthrough.IsOpen) walkthrough.Close();
        else escCanvas.SetActive(true);
        
    }

}
