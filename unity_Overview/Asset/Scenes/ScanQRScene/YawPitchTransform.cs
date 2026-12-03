using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// 水平角・仰角・距離の設定から、AR内のオブジェクトを球面上に配置する。
/// </summary>
[ExecuteAlways]
public class YawPitchTransform : MonoBehaviour
{
    [Header("Transformを角度で指定するスクリプト")]
    [Header("角度")]
    [Range(-180f, 180f)]
    public float yaw;

    [Range(-90f, 90f)]
    public float pitch;

    [Header("距離")]
    public float radius = 3f;

    void Update()
    {
        //親のぶんずらす
        float parentYaw = transform.parent ? transform.parent.eulerAngles.y*Mathf.Deg2Rad : 0f;

        // 親のY軸回転を水平角へ加え、ARの方位補正に追従させる。
        float yawRad = yaw * Mathf.Deg2Rad + parentYaw;
        float pitchRad = pitch * Mathf.Deg2Rad;

        // 水平角と仰角を、原点からオブジェクトへ向かう単位ベクトルに変換する。
        Vector3 dir = new Vector3(
            Mathf.Cos(pitchRad) * Mathf.Sin(yawRad),
            Mathf.Sin(pitchRad),
            Mathf.Cos(pitchRad) * Mathf.Cos(yawRad)
        );

        // 常に中心（カメラ）を向く
        transform.position = dir * radius;
        transform.LookAt(Vector3.zero);
        // 原点を向いた姿勢から180度回し、オブジェクトの表向きを反転する。
        transform.Rotate(0f, -180f, 0f);
        
    }

}
