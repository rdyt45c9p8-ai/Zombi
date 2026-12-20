using UnityEditor;
using UnityEngine;

// 銃の素材(LOW POLY MODULAR WEAPON BUNDLE)とキャラクターの素材のプレハブを、Resources/Models に
// ゲームが読む名前でコピーする道具。Unityがスクリプトを読み込むたびに確認し、
// まだないものだけコピーする(すでにあるものは上書きしない)。
// メニューの Tools → Setup Weapon Models からも動かせる。
[InitializeOnLoad]
public static class SetupWeaponModels
{
    const string Src = "Assets/ModularWeaponsStarter/Prefabs/";
    const string Dst = "Assets/Resources/Models/";

    // 元の素材の名前 → ゲームで使う名前(WeaponSystem の modelName と同じ)
    static readonly string[,] Pairs =
    {
        { "Weapons/Pistol_9",   "Pistol" },
        { "Weapons/Shotgun_10", "Shotgun" },
        { "Weapons/AR_45",      "AssaultRifle" },
        { "Alternatives/AR_45_Optic_Scope_9", "AssaultRifleScope" },   // スコープ付き(今は使っていない)
        { "Weapons/AR_16",      "HeavyRifle" },
        { "Weapons/AR_43",      "MarksmanRifle" },
        // アタッチメントの部品が入った形(WeaponSystem の kitName と同じ)
        { "Weapons/Pistol_9_Configured",   "PistolKit" },
        { "Weapons/Shotgun_10_Configured", "ShotgunKit" },
        { "Weapons/AR_45_Configured",      "AssaultRifleKit" },
        { "Weapons/AR_16_Configured",      "HeavyRifleKit" },
        { "Weapons/AR_43_Configured",      "MarksmanRifleKit" },
        { "Components/Optic_Scope_9",      "AttachScope" },   // ライフルに付けるスコープ
    };

    // ほかの素材(元の場所はフルパス)→ ゲームで使う名前
    static readonly string[,] Others =
    {
        // プレイヤーのスキン: Low Poly Character Series 1 SWAT(CASTLE BRAVO)。色ちがいは _1~_4
        { "Assets/Low Poly Character Series 1_SWAT/Prefabs/Characters/Character_SWAT_A_1", "Player" },
    };

    static SetupWeaponModels()
    {
        EditorApplication.delayCall += () => Run(false);
    }

    [MenuItem("Tools/Setup Weapon Models")]
    static void RunFromMenu() { Run(true); }

    static void Run(bool verbose)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Models")) AssetDatabase.CreateFolder("Assets/Resources", "Models");

        int copied = 0;
        int n = Pairs.GetLength(0);
        for (int i = 0; i < n + Others.GetLength(0); i++)
        {
            string from = i < n ? Src + Pairs[i, 0] + ".prefab" : Others[i - n, 0] + ".prefab";
            string to = Dst + (i < n ? Pairs[i, 1] : Others[i - n, 1]) + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(to) != null) continue;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(from) == null)
            {
                if (verbose) Debug.LogWarning("素材が見つかりません: " + from);
                continue;
            }
            if (AssetDatabase.CopyAsset(from, to)) copied++;
            else Debug.LogWarning("コピーできませんでした: " + from);
        }
        if (copied > 0) Debug.Log("モデルを " + copied + " 個、Resources/Models に入れました");
        else if (verbose) Debug.Log("モデルはもう入っています");
    }
}
