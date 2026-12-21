using UnityEngine;

/// <summary>
/// 一種寵物的資料（ScriptableObject）：名字 + 三個成長階段的圖片資料。
/// 每種寵物建立一個，把蛋、幼年、成年的 PetStageData 拖進來。
/// 四種寵物的蛋如果長一樣，可以拖同一個「蛋」的 PetStageData。
/// </summary>
[CreateAssetMenu(fileName = "PetSpecies", menuName = "Tamagotchi/Pet Species Data")]
public class PetSpeciesData : ScriptableObject
{
    [Tooltip("程式用的英文名字，例如 cat")]
    public string speciesId = "cat";
    [Tooltip("畫面上顯示的名字，例如 小貓")]
    public string displayName = "小貓";

    [Tooltip("這種寵物的三個階段（蛋、幼年、成年），順序不拘，依 PetStageData 裡的 Stage 判斷")]
    public PetStageData[] stages;

    /// <summary>取得某個成長階段的圖片資料，找不到回傳 null</summary>
    public PetStageData GetStage(GrowthStage stage)
    {
        if (stages == null) return null;
        for (int i = 0; i < stages.Length; i++)
        {
            if (stages[i] != null && stages[i].stage == stage) return stages[i];
        }
        return null;
    }
}
