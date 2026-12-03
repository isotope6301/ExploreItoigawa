using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 端末の姿勢センサーを使って、ARカメラの向きを更新する。
/// </summary>
public class GyroCamera : MonoBehaviour
{
    [SerializeField] GameObject noGyroMessage;
    // 利用可能な姿勢センサーを有効にし、実機で利用できない場合は案内を表示する。
    void OnEnable()
    {
        if (AttitudeSensor.current != null)
        {
            noGyroMessage.SetActive(false);
            InputSystem.EnableDevice(AttitudeSensor.current);
        }
        else
        {
#if UNITY_EDITOR
            noGyroMessage.SetActive(false);
#else
            noGyroMessage.SetActive(true);
#endif
        }
            
    }

//デバッグ用変数
float sensitivity = 200f;
float xRotation = 0f;
float yRotation = 0f;

    void Update()
    {
#if UNITY_EDITOR
        // Editorでは右ドラッグで端末の向きを代用し、ARを見回せるようにする。
        if (!Mouse.current.rightButton.isPressed) return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        xRotation -= mouseDelta.y * sensitivity * Time.deltaTime;
        yRotation += mouseDelta.x * sensitivity * Time.deltaTime;

        // 上下方向を±90度に制限して、ドラッグで視点が裏返るのを防ぐ。
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        transform.rotation = Quaternion.Euler(
            xRotation,
            yRotation,
            0
        );
#else
        transform.rotation = ReadViewRotation();
#endif
    }

    // 現在の視線方向をUnity座標で返す。Editorやセンサー未搭載時は現在のTransformを使う。
    public Quaternion ReadViewRotation()
    {
#if !UNITY_EDITOR
        // QR認識時も、表示カメラと同じ座標変換で端末の姿勢を読む。
        var sensor = AttitudeSensor.current;
        if (sensor != null)
        {
            Quaternion q = sensor.attitude.ReadValue();
            return Quaternion.Euler(90f, 0f, 0f) * new Quaternion(q.x, q.y, -q.z, -q.w);
        }
#endif
        return transform.rotation;
    }
}
