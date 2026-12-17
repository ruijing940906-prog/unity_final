/// <summary>
/// 全專案共用的列舉（enum）定義。
/// 依 CLAUDE.md 第 4 節「列舉」建立，其他腳本都從這裡引用，不要在別處重複定義。
/// </summary>

/// <summary>成長階段：孵化期 → 幼年期 → 成年期</summary>
public enum GrowthStage { Egg, Baby, Adult }

/// <summary>寵物行為狀態（給 PetFSM 使用）</summary>
public enum PetState { Idle, Eating, Cleaning, Sleeping, Scared, Tired, Hungry, Playing }

/// <summary>玩家可以下的指令（底部四個圖示）</summary>
public enum PetAction { Feed, Clean, Sleep, Play }

/// <summary>寵物表情（給 PetVisualController 換圖使用）</summary>
public enum Expression { Normal, Happy, Sad, Eat, Sleep, Scared }
