using UnityEngine;
using System.Collections;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif
using TMPro;

/// <summary>
/// カメラの利用許可を確認し、QR読み取り画面または設定案内へ進む。
/// </summary>
public class CameraPermissionManager : MonoBehaviour
{
    [SerializeField] GameObject RequestCanvas;
    [SerializeField] TextMeshProUGUI debug;
    // OSの許可要求が終わってから、現在の許可状態で遷移先を決める。
    IEnumerator Start()
    {
        debug.text += "START";
        RequestCanvas.SetActive(false);
        yield return RequestCameraPermission();

        if (HasCameraPermission())
        {
            debug.text += "\nSUCCESS";
            SceneLoader.Instance.ChangeScene("ScanQR");
        }
        else
        {
            debug.text += "\nFAILURE";
            RequestCanvas.SetActive(true);
            
        }
    }

    // Androidでは許可ダイアログのコールバックを、iOSでは認可リクエストの完了を待つ。
    IEnumerator RequestCameraPermission()
    {
        debug.text += "\nREQUEST:";
        bool granted = false;
#if UNITY_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            //Permission.RequestUserPermission(Permission.Camera);

            // ユーザーの反応待ち
            bool finished = false;
            granted = false;
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => {granted=true; finished=true;};
            callbacks.PermissionDenied += _ => {granted=false; finished=true;};
            Permission.RequestUserPermission( Permission.Camera, callbacks );

            yield return new WaitUntil(() => finished);

            Debug.Log("PERMISSION:"+granted);
            RequestCanvas.SetActive(!granted);

        }

#elif UNITY_IOS
        if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
        {
            yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
        }
        granted = Application.HasUserAuthorization(UserAuthorization.WebCam);
        Debug.Log("PERMISSION:"+granted);
        RequestCanvas.SetActive(!granted);
#endif
        debug.text += granted;
        yield break;
    }

    // すでに許可済みの場合も含め、OSが保持する現在の認可状態を確認する。
    bool HasCameraPermission()
    {
#if UNITY_ANDROID
        debug.text += "\nHAS_CAM:"+Permission.HasUserAuthorizedPermission(Permission.Camera);
        return Permission.HasUserAuthorizedPermission(Permission.Camera);
#elif UNITY_IOS
        debug.text += "\nHAS_CAM:"+Application.HasUserAuthorization(UserAuthorization.WebCam);
        return Application.HasUserAuthorization(UserAuthorization.WebCam);
#else
        return true;
#endif
    }

    // ユーザーがカメラ許可を変更できるよう、OSのアプリ設定画面を開く。
    public void OpenSettingApp()
    {
#if UNITY_ANDROID
        using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
        using var intent = new AndroidJavaObject("android.content.Intent", "android.settings.APPLICATION_DETAILS_SETTINGS");
        using var uri = new AndroidJavaClass("android.net.Uri");

        string packageName = activity.Call<string>("getPackageName");

        intent.Call<AndroidJavaObject>(
            "setData",
            uri.CallStatic<AndroidJavaObject>(
                "fromParts",
                "package",
                packageName,
                null));
        activity.Call("startActivity", intent);

#elif UNITY_IOS
        Application.OpenURL("app-settings:");
#endif
    }
}