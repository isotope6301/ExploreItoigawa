using System;
using UnityEngine;

/// <summary>
/// AR番号とシーン順のPrefabを、Inspectorで編集できるアセットとして保持する。
/// </summary>
[CreateAssetMenu(fileName = "ARSphereDatabase", menuName = "AR/AR Sphere Database")]
public class ARSphereDatabase : ScriptableObject
{
    public ARSphereEntry[] entries;
}

[Serializable]
// 1つのAR番号にひもづく場所名と、表示用Prefabの一覧を表す。
public class ARSphereEntry
{
    // 重複登録時のログなどで、対象の場所を識別するための名前。
    public string placeName;
    public int num;
    // 配列の添字がAR内のシーン番号に対応する。
    public GameObject[] sphereObj;
}
