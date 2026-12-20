using UnityEngine;

// 音: 銃声や足音を出すと、届く範囲のゾンビが音のした場所を見にくる
// オンライン化のときは、ホストが音を受け取ってゾンビに伝える形にする
public static class Noise
{
    // 音の大きさ(届く距離、メートル)。すべて仮
    public const float Gun = 55f;
    public const float Shotgun = 70f;
    public const float Melee = 6f;
    public const float Sprint = 14f;
    public const float Walk = 5f;
    public const float Search = 6f;

    public static void Make(Vector3 pos, float radius)
    {
        if (radius <= 0f) return;
        float r2 = radius * radius;
        foreach (var z in ZombieAI.All)
        {
            if (z == null) continue;
            if ((z.transform.position - pos).sqrMagnitude <= r2) z.HearNoise(pos);
        }
    }
}
