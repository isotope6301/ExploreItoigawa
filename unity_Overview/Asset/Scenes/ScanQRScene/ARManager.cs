using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;
using System.Linq;

/// <summary>
/// QRReaderから番号を受け取りARを表示する
/// またはARButtonsManagerからARを表示する
/// </summary>
public class ARManager : MonoBehaviour
{
    public static ARManager Instance;

    Dictionary<int, GameObject[]> arSpheresDict;

    [SerializeField] private ARSphereDatabase sphereDatabase;

    [SerializeField] MeshRenderer dissolve;
    Material dissolveMat;

    GameObject nowObj;
    Quaternion scanHeading = Quaternion.identity;
    void Awake()
    {
        if(!Instance){Instance=this;}else{Destroy(this.gameObject);}

        // Inspectorの一覧を、QRから得たAR番号で直接引ける辞書に変換する。
        arSpheresDict = new Dictionary<int, GameObject[]>();
        if (sphereDatabase == null || sphereDatabase.entries == null)
        {
            Debug.LogError("ARSphereDatabaseが設定されていません。", this);
            return;
        }

        foreach (var item in sphereDatabase.entries){
            if (arSpheresDict.ContainsKey(item.num)) Debug.LogError($"ARNumが重複しています。 num={item.num}, place={item.placeName}");
            arSpheresDict[item.num] = item.sphereObj;
        }

        // 遷移演出で変更するため、Renderer専用のマテリアルを取得する。
        dissolveMat = dissolve.material;
        dissolveMat.SetFloat("_Cutoff", 1f);
    }
    
    // 指定したAR番号とシーン番号が有効なら、ディゾルブ演出付きの切り替えを開始する。
    public bool DisplayAR(int arNum, int sceneNum = 0, Quaternion? scanViewRotation = null)
    {
        //存在しない
        if (!arSpheresDict.ContainsKey(arNum)) return false;

        GameObject[] spheres = arSpheresDict[arNum];
        if (spheres == null || sceneNum < 0 || spheres.Length <= sceneNum || spheres[sceneNum] == null) return false;

        if (scanViewRotation.HasValue)
        {
            // カメラの前方を水平面に投影し、QR認識時の方位を保存する。
            Vector3 forward = Vector3.ProjectOnPlane(scanViewRotation.Value * Vector3.forward, Vector3.up);
            scanHeading = forward.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(forward, Vector3.up)
                : Quaternion.identity;
        }

        // AR内の移動でも同じ方位を使い、Prefabの回転をワールドY軸まわりに補正する。
        GameObject sphere = spheres[sceneNum];
        Quaternion sphereRotation = scanHeading * sphere.transform.rotation;

        //周りのもやもや
        // 演出で視界を覆っている間に、現在のオブジェクトを新しいPrefabに差し替える。
        Sequence seq = DOTween.Sequence();
        seq.Append(dissolveMat.DOFloat(0f, "_Cutoff", 1f));
        seq.AppendCallback(() =>{
            if (nowObj != null) Destroy(nowObj);
            nowObj = Instantiate(sphere, sphere.transform.position, sphereRotation);
        });
        seq.Append(dissolveMat.DOFloat(1f, "_Cutoff", 1f));
        seq.AppendCallback(() => { dissolveMat.SetFloat("_Cutoff", 1f); });
        
        return true;
    }
    // QRReaderが実カメラ映像を背景に使う旧ARかどうかを、AR番号で判定する。
    public bool IsMeshRendererEnabled(int arNum)
    {
        int[] NoMesh = new int[]{0,1};
        return NoMesh.Contains(arNum);
    }
}
