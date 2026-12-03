using UnityEngine;
using DG.Tweening;

/// <summary>
/// アタッチ先のUIをZ軸まわりに一定速度で回し続ける。
/// </summary>
public class UIRotation : MonoBehaviour
{
    void Start()
    {
        // DOTweenで1秒に1回転させ、線形補間と無限ループで速度を保つ。
        transform
            .DORotate(new Vector3(0, 0, -360), 1f, RotateMode.FastBeyond360)
            .SetEase(Ease.Linear)
            .SetLoops(-1);
    }
}
