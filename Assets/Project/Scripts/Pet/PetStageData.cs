using UnityEngine;

/// <summary>
/// 一個成長階段的角色圖資料（ScriptableObject）。
/// 每個階段建立一個（蛋、幼年、成年），把各表情的圖拖進對應欄位。
/// 沒圖的欄位留空即可：PetVisualController 會自動退回這個階段的 Normal 圖，再退回全域佔位圖。
/// 補素材時只要把圖拖進來，不需要改程式。
/// </summary>
[CreateAssetMenu(fileName = "PetStageData", menuName = "Tamagotchi/Pet Stage Data")]
public class PetStageData : ScriptableObject
{
    [Header("階段資訊")]
    [Tooltip("這份資料對應哪個成長階段")]
    public GrowthStage stage = GrowthStage.Egg;
    [Tooltip("顯示用名稱，例如：蛋、幼年期、成年期")]
    public string stageName = "蛋";

    [Header("各表情的圖（沒有就留空）")]
    public Sprite normal;
    public Sprite happy;
    public Sprite sad;
    public Sprite eat;
    public Sprite sleep;
    public Sprite scared;
    public Sprite sick;
    public Sprite dead;

    /// <summary>這個表情有沒有自己的圖（不算退回 Normal）</summary>
    public bool HasOwnSprite(Expression expression) => GetOwnSprite(expression) != null;

    /// <summary>取得某個表情的圖；沒有就回傳 Normal（Normal 也沒有就回傳 null）</summary>
    public Sprite GetSprite(Expression expression)
    {
        Sprite sprite = GetOwnSprite(expression);
        return sprite != null ? sprite : normal;
    }

    private Sprite GetOwnSprite(Expression expression)
    {
        Sprite sprite = null;
        switch (expression)
        {
            case Expression.Normal: sprite = normal; break;
            case Expression.Happy: sprite = happy; break;
            case Expression.Sad: sprite = sad; break;
            case Expression.Eat: sprite = eat; break;
            case Expression.Sleep: sprite = sleep; break;
            case Expression.Scared: sprite = scared; break;
            case Expression.Sick: sprite = sick; break;
            case Expression.Dead: sprite = dead; break;
        }
        return sprite;
    }
}
