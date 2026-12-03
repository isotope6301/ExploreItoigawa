using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq;
using UniCSV;

/// <summary>
/// ARモード中の解説の表示を行う
/// </summary>
public class ARExplanationManager : MonoBehaviour
{
    [SerializeField] GameObject ExplanationObj;

    [SerializeField] ScrollRect scrollRect;
    [SerializeField] Transform parent;
    [SerializeField] GameObject TextPrefab;
    [SerializeField] GameObject ImagePrefab;

    [SerializeField] TextAsset csvFile;

    public class LanguageData
    {
        public List<string> jp = new();
        public List<string> en = new();
    }

    // AR番号 → シーン番号 → 文番号の順で、日英の解説を引く。
    Dictionary<int, Dictionary<int, Dictionary<int,LanguageData>>> textDatas = new();

    [System.Serializable]
    public class ExplanationSprite
    {
        public string tag;
        public Sprite sprite;
    }
    [SerializeField] List<ExplanationSprite> explanationSprites;
    Dictionary<string, Sprite> explanationSpriteDict;


    void Start()
    {
        ExplanationObj.SetActive(false);

        //
        // 画像タグ → Sprite のDictionaryを作成
        //  空のときやタグが重複するときは処理をとばします
        //
        explanationSpriteDict = new Dictionary<string, Sprite>();

        foreach (ExplanationSprite explanationSprite in explanationSprites)
        {
            if (string.IsNullOrEmpty(explanationSprite.tag))
            {
                Debug.LogWarning("ExplanationSpriteのタグが空です。");
                continue;
            }

            if (explanationSprite.sprite == null)
            {
                Debug.LogWarning($"ExplanationSprite「{explanationSprite.tag}」のSpriteが設定されていません。");
                continue;
            }

            if (explanationSpriteDict.ContainsKey(explanationSprite.tag))
            {
                Debug.LogWarning($"ExplanationSpriteのタグ「{explanationSprite.tag}」が重複しています。");
                continue;
            }

            explanationSpriteDict.Add(explanationSprite.tag, explanationSprite.sprite);
        }


        //
        // CSVからデータ取得
        //  textDatas[arNum][sceneNum][explanationNum] から日英の要素一覧を取得する。
        //  要素一覧は偶数位置が本文、奇数位置が画像ID。
        //
        List<List<string>> rows = CsvParser.ParseFromString(csvFile.text, hasHeader: true);
        foreach (List<string> cols in rows)
        {
            int arNum = int.Parse(cols[0]);
            int sceneNum = int.Parse(cols[1]);
            int explanationNum = int.Parse(cols[2]);
            //辞書がまだないなら作成
            if (!textDatas.ContainsKey(arNum)) textDatas[arNum] = new Dictionary<int, Dictionary<int,LanguageData>>();
            if (!textDatas[arNum].ContainsKey(sceneNum)) textDatas[arNum][sceneNum] = new Dictionary<int, LanguageData>();
            if (!textDatas[arNum][sceneNum].ContainsKey(explanationNum)) textDatas[arNum][sceneNum][explanationNum] = new LanguageData();
            //jp/enのテキストデータを記録
            string pattern = @"<img=([^>]+)>";//正規表現で分割
            textDatas[arNum][sceneNum][explanationNum].jp = Regex.Split(cols[3], pattern).ToList();
            textDatas[arNum][sceneNum][explanationNum].en = Regex.Split(cols[4], pattern).ToList();// 英語本文の画像タグも同じ規則で分割する。

            //Debug.Log($"{arNum},{sceneNum},{explanationNum},{textDatas[arNum][sceneNum][explanationNum].jp[0]}");
        }
    }

    // 指定された解説を読み出し、本文と画像を元の順序でスクロール欄に並べる。
    public void MakeExplanation(int arNum, int sceneNum, int explanationNum)
    {
        // 新しい解説を開くたびにスクロールを先頭に戻し、前回の生成物を片付ける。
        scrollRect.verticalNormalizedPosition = 1f;
        foreach (Transform child in parent)
        {
            if (child.name.Contains("Clone")) Destroy(child.gameObject);
        }

        List<string> textData = new();
        //ちゃんとデータがあるか確認
        if (textDatas.TryGetValue(arNum, out var sceneDatas) &&
            sceneDatas.TryGetValue(sceneNum, out var explanationDatas) &&
            explanationDatas.TryGetValue(explanationNum, out var languageData))
        {
            textData = SaveDataManager.Instance.GetIsJa() ? languageData.jp : languageData.en;
            if(textData.Count <= 0) //データないとき
                textData = new(){$"NO_TEXT_ERROR{arNum}-{sceneNum}-{explanationNum}:\nテキストが取得できませんでした。\nThe text could not be retrieved."};
        }
        else //データないとき
        {
            textData = new(){$"NO_DICT_ERROR{arNum}-{sceneNum}-{explanationNum}:\nテキストが取得できませんでした。\nThe text could not be retrieved."};
        }
        

        for (int i=0; i<textData.Count; i++)
        {
            GameObject obj = null;
            if (i % 2 == 0)
            {
                //文
                obj = Instantiate(TextPrefab, parent);
                obj.transform.SetSiblingIndex(i);

                RubyTextMeshProUGUI rubyTMP = obj.GetComponent<RubyTextMeshProUGUI>();
                rubyTMP.SetUneditedText(textData[i]);
            }
            else
            {
                //画像
                string imageTag = textData[i].Trim();

                if (!explanationSpriteDict.TryGetValue(imageTag, out Sprite sprite))
                {
                    Debug.LogWarning($"ExplanationSpriteにタグ「{imageTag}」が存在しません。画像をスキップします。");
                    continue;
                }

                obj = Instantiate(ImagePrefab, parent);
                obj.transform.SetSiblingIndex(i);

                Image img = obj.GetComponentInChildren<Image>();
                img.sprite = sprite;

                // 素材の縦横比を使い、幅が変わっても写真が伸び縮みしないようにする。
                AspectRatioFitter fitter = img.GetComponent<AspectRatioFitter>();
                fitter.aspectRatio = img.sprite.rect.width / img.sprite.rect.height;
            }
            obj.SetActive(true);
        }
        
        ExplanationObj.SetActive(true);
    }
}
