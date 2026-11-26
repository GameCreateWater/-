/// <summary>
/// 墓の状態と、そこから出現する敵を対応付けるための種類です。
/// 墓の種類を増やすときは、このenumへ値を追加します。
/// </summary>
public enum EnemyType
{
    // 敵の見た目を変更しない、通常の破壊用Itemに使用します。
    None = -1,
    surfer = 0,
    halloween = 1,
    pirate = 2,
    sport = 3,
    christmas = 4
}
