using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using ZXing;
using TMPro;
using UnityEngine.InputSystem;

/// <summary>
/// カメラを起動しQRコードを認識する
/// 認識したらARManagerに投げる
/// </summary>
public class QRReader : MonoBehaviour
{
    private WebCamTexture webcam;
    [SerializeField] GameObject previewObj;
    private RawImage previewImage;
    private AspectRatioFitter previewAspect;
    private GameObject webcamBackgroundQuad;
    private Material webcamBackgroundMaterial;
    private Camera webcamBackgroundCamera;
    private CameraClearFlags originalCameraClearFlags;
    private Color originalCameraBackgroundColor;
    private bool cameraBackgroundSettingsChanged;
    [SerializeField, Min(0.31f)] private float webcamBackgroundDistance = 1f;

    private BarcodeReaderGeneric reader;

    private bool scanned;
    // 読み取り状態に合わせてカメラUIとAR操作UIを切り替える。
    private void SetScanned(bool b)
    {
        scanned = b;
        cameraCanvasObj.SetActive(!b);
        arCanvasObj.SetActive(b);
    }


    [SerializeField] TextMeshProUGUI debug;
    [SerializeField] GameObject cameraCanvasObj;
    [SerializeField] GameObject arCanvasObj;
    [SerializeField] GameObject ar360CanvasObj;
    [SerializeField] Button usageButton;
    private Walkthrough walkthrough;

    IEnumerator Start()
    {
        SetScanned(false);
        walkthrough = gameObject.AddComponent<Walkthrough>();
        var tutorialFont = usageButton.GetComponentInChildren<TMP_Text>().font;
        usageButton.onClick.AddListener(() => walkthrough.OpenCamera(tutorialFont));

        webcam = new WebCamTexture();
        previewImage = previewObj.GetComponent<RawImage>();
        previewAspect = previewObj.GetComponent<AspectRatioFitter>();

        //previewImage初期化&カメラ表示
        previewImage.texture = webcam;
        previewImage.color = Color.white;

        webcam.Play();


        // カメラ映像の初期化を待つ
        yield return new WaitUntil(() =>
            webcam.width > 16 &&
            webcam.height > 16 &&
            webcam.didUpdateThisFrame
        );

        RectTransform previewRect =
            previewObj.GetComponent<RectTransform>();

        RectTransform parentRect =
            previewRect.parent as RectTransform;

        // AspectRatioFitterは使わない
        previewAspect.enabled = false;

        // 親の画面サイズ
        float screenW = parentRect.rect.width;
        float screenH = parentRect.rect.height;

        // カメラ映像のサイズ
        float camW = webcam.width;
        float camH = webcam.height;

        // 回転角度
        int rotation = webcam.videoRotationAngle;

        // 90度回転する場合は、必要な幅と高さを入れ替える
        bool rotated = rotation == 90 || rotation == 270;

        float targetW = rotated ? screenH : screenW;
        float targetH = rotated ? screenW : screenH;

        // 映像の縦横比を維持しつつ、画面全体を覆うサイズを計算
        float scale = Mathf.Max(
            targetW / camW,
            targetH / camH
        );

        float width = camW * scale;
        float height = camH * scale;

        // サイズと位置を設定
        previewRect.anchorMin = new Vector2(0.5f, 0.5f);
        previewRect.anchorMax = new Vector2(0.5f, 0.5f);
        previewRect.pivot = new Vector2(0.5f, 0.5f);
        previewRect.anchoredPosition = Vector2.zero;
        previewRect.sizeDelta = new Vector2(width, height);

        // 最後に回転
        previewRect.localEulerAngles =
            new Vector3(0, 0, -rotation);

        //----------

        // カメラの上下反転状態も確認
        previewImage.uvRect = webcam.videoVerticallyMirrored
            ? new Rect(0, 1, 1, -1)
            : new Rect(0, 0, 1, 1);

        // 連続オートフォーカスを有効化
        webcam.autoFocusPoint = null;

        reader = new BarcodeReaderGeneric();
        debug.text = 
            $"Rotation: {rotation}\n" +
            $"Size: {webcam.width}x{webcam.height}\n" +
            $"Aspect: ";
    }

    void Update()
    {
        // 案内を読んでいる間は、カメラに QR が映っても AR へ切り替えない。
        if (walkthrough != null && walkthrough.IsOpen)
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) walkthrough.Close();
            return;
        }

        //未取得エラー回避
        if (reader == null || webcam == null || webcam.width < 100) return;

        //スキャン済/軽量化のため10Fに1F読取
        if (scanned || Time.frameCount%10 != 0) return;

        // QRデコードと画面切り替えの前に、このフレームでのカメラの向きを取る。
        Camera viewCamera = Camera.main;
        Quaternion viewRotation = Quaternion.identity;
        if (viewCamera != null)
        {
            viewRotation = viewCamera.TryGetComponent<GyroCamera>(out var gyroCamera)
                ? gyroCamera.ReadViewRotation()
                : viewCamera.transform.rotation;
        }
        var colors = webcam.GetPixels32();

        //QR読取 
        var result = reader.Decode(
            Color32ToByte(colors),
            webcam.width,
            webcam.height,
            RGBLuminanceSource.BitmapFormat.RGBA32
        );

        //QR読取成功
        if (result != null)
        {
            Debug.Log($"Scan successful. \"{result.Text}\"");
            debug.text = result.Text;

            // アプリ用URLの共通部分を取り除いた残りを、AR番号として解釈する。
            string target = "https://exploreitoigawa.geo-itoigawa.com?ar=fp0-ar";
            bool replaced = result.Text.Contains(target);
            string scannedStr = result.Text.Replace(target,"");
            debug.text += "\n"+scannedStr;

            if (replaced && int.TryParse(scannedStr, out int value)) OnQRCode(value, viewRotation);
        }
    }

    // 有効なARを開けた時点で読み取りを完了し、カメラ映像を使い続けるかを分岐する。
    void OnQRCode(int arNum, Quaternion viewRotation)
    {
        ARManager arm = gameObject.GetComponent<ARManager>();
        bool useWebCamTexture = arm.IsMeshRendererEnabled(arNum);
        if (arm.DisplayAR(arNum, scanViewRotation: viewRotation))
        {
            //読み込み成功
            SetScanned(true);
            if (useWebCamTexture)
            {
                // 旧AR対象だけ、画面に沿ったQuadでカメラ映像を背景表示する
                ShowWebCamBackground();
            }
            else
            {
                webcam.Stop();
            }
        }
        
        
    }

    // 旧ARの一部向けに、メインカメラに追従する板へ実カメラの映像を表示する。
    private void ShowWebCamBackground()
    {
        Camera targetCamera = Camera.main;
        if (targetCamera == null || webcam == null)
        {
            Debug.LogWarning("背景映像を表示できません。Main CameraまたはWebCamTextureがありません。", this);
            return;
        }

        Shader backgroundShader = Resources.Load<Shader>("WebCamBackground");
        if (backgroundShader == null)
        {
            Debug.LogError("WebCamBackgroundシェーダーを読み込めません。", this);
            return;
        }

        if (webcamBackgroundQuad == null)
        {
            // ARを離れるときに元へ戻せるよう、背景設定を変更前に保存する。
            webcamBackgroundCamera = targetCamera;
            originalCameraClearFlags = targetCamera.clearFlags;
            originalCameraBackgroundColor = targetCamera.backgroundColor;
            cameraBackgroundSettingsChanged = true;

            // Skyboxが背景用Quadを上書きしないよう、旧AR表示中だけ単色クリアにする
            targetCamera.clearFlags = CameraClearFlags.SolidColor;
            targetCamera.backgroundColor = Color.black;

            webcamBackgroundQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            webcamBackgroundQuad.name = "WebCamBackgroundQuad";
            webcamBackgroundQuad.layer = targetCamera.gameObject.layer;
            webcamBackgroundQuad.transform.SetParent(targetCamera.transform, false);
            Destroy(webcamBackgroundQuad.GetComponent<Collider>());

            MeshRenderer quadRenderer = webcamBackgroundQuad.GetComponent<MeshRenderer>();
            quadRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            quadRenderer.receiveShadows = false;

            webcamBackgroundMaterial = new Material(backgroundShader);
            webcamBackgroundMaterial.renderQueue = 1000;
            quadRenderer.sharedMaterial = webcamBackgroundMaterial;
        }

        // 指定距離でカメラの縦視野に合う板の大きさを計算する
        float distance = Mathf.Max(webcamBackgroundDistance, targetCamera.nearClipPlane + 0.01f);
        float screenHeight = 2f * distance * Mathf.Tan(targetCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float screenWidth = screenHeight * targetCamera.aspect;
        int rotation = webcam.videoRotationAngle;
        bool rotated = rotation == 90 || rotation == 270;

        webcamBackgroundQuad.transform.localPosition = new Vector3(0f, 0f, distance);
        webcamBackgroundQuad.transform.localRotation = Quaternion.Euler(0f, 0f, -rotation);
        webcamBackgroundQuad.transform.localScale = rotated
            ? new Vector3(screenHeight, screenWidth, 1f)
            : new Vector3(screenWidth, screenHeight, 1f);

        webcamBackgroundMaterial.SetTexture("_BaseMap", webcam);

        // RawImageと同じように映像の比率を保ち、はみ出す部分を中央で切り取る
        float sourceAspect = rotated
            ? (float)webcam.height / webcam.width
            : (float)webcam.width / webcam.height;
        float targetAspect = rotated ? 1f / targetCamera.aspect : targetCamera.aspect;
        Vector2 textureScale = Vector2.one;
        Vector2 textureOffset = Vector2.zero;
        if (sourceAspect > targetAspect)
        {
            textureScale.x = targetAspect / sourceAspect;
            textureOffset.x = (1f - textureScale.x) * 0.5f;
        }
        else
        {
            textureScale.y = sourceAspect / targetAspect;
            textureOffset.y = (1f - textureScale.y) * 0.5f;
        }

        if (webcam.videoVerticallyMirrored)
        {
            textureOffset.y = 1f - textureOffset.y;
            textureScale.y = -textureScale.y;
        }

        webcamBackgroundMaterial.SetTextureScale("_BaseMap", textureScale);
        webcamBackgroundMaterial.SetTextureOffset("_BaseMap", textureOffset);
    }

    // ZXingのRGBA32入力に合わせ、各ピクセルをR、G、B、Aの順で並べる。
    byte[] Color32ToByte(Color32[] colors)
    {
        byte[] bytes = new byte[colors.Length * 4];

        for (int i = 0; i < colors.Length; i++)
        {
            bytes[i * 4 + 0] = colors[i].r;
            bytes[i * 4 + 1] = colors[i].g;
            bytes[i * 4 + 2] = colors[i].b;
            bytes[i * 4 + 3] = colors[i].a;
        }

        return bytes;
    }

    // コンポーネントの無効化・破棄のどちらでもカメラと背景を片付ける。
    private void OnDisable() {CleanupWebCamBackground();}
    private void OnDestroy() {CleanupWebCamBackground();}

    // 映像を停止し、実行時に作った背景の破棄とカメラ設定の復元を行う。
    private void CleanupWebCamBackground()
    {
        webcam?.Stop();
        if (webcamBackgroundQuad != null) Destroy(webcamBackgroundQuad);
        if (webcamBackgroundMaterial != null) Destroy(webcamBackgroundMaterial);

        if (cameraBackgroundSettingsChanged && webcamBackgroundCamera != null)
        {
            webcamBackgroundCamera.clearFlags = originalCameraClearFlags;
            webcamBackgroundCamera.backgroundColor = originalCameraBackgroundColor;
        }

        webcamBackgroundQuad = null;
        webcamBackgroundMaterial = null;
        webcamBackgroundCamera = null;
        cameraBackgroundSettingsChanged = false;
    }
    
}
