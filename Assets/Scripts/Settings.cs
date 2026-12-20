using UnityEngine;

// 設定(音量、字の大きさ、マウスの感度など)。PlayerPrefs に保存して、次に起動したときも同じになる
// 値を変えたら Apply() を呼ぶと、すぐゲームに反映される
public static class Settings
{
    // 音
    public static float MasterVolume = 1f;     // 全体の音量(0~1)
    public static float EffectsVolume = 1f;    // 効果音の音量(0~1)
    // 画面
    public static float UiScale = 1f;          // 字や画面の部品の大きさ(0.8~1.3)
    public static float Fov = 75f;             // 視野の広さ(60~100)
    public static float ViewDistance = 550f;   // どこまで世界を作って見せるか(300~800m)
    public static int Quality = -1;            // 画質(QualitySettings の番号。-1 は今のまま)
    public static bool Fullscreen = true;
    public static bool VSync = true;
    public static int FpsLimit = 0;            // 0 = 制限なし
    public static bool ShowFps;
    // 操作
    public static float MouseSensitivity = 1f; // マウスの感度(0.2~3)
    public static float AimSensitivity = 1f;   // 覗いているときの感度の倍率(0.3~1.5)
    public static bool InvertY;                // 上下を逆にする
    // オンライン(試作4で使う。今は名前を覚えておくだけ)
    public static string PlayerName = "Survivor";

    public static readonly int[] FpsChoices = { 0, 30, 60, 120, 144 };

    static bool loaded;

    public static void Load()
    {
        if (loaded) return;
        loaded = true;
        MasterVolume = PlayerPrefs.GetFloat("set.master", 1f);
        EffectsVolume = PlayerPrefs.GetFloat("set.effects", 1f);
        UiScale = PlayerPrefs.GetFloat("set.ui", 1f);
        Fov = PlayerPrefs.GetFloat("set.fov", 75f);
        ViewDistance = PlayerPrefs.GetFloat("set.view", 550f);
        Quality = PlayerPrefs.GetInt("set.quality", -1);
        Fullscreen = PlayerPrefs.GetInt("set.fullscreen", Screen.fullScreen ? 1 : 0) == 1;
        VSync = PlayerPrefs.GetInt("set.vsync", 1) == 1;
        FpsLimit = PlayerPrefs.GetInt("set.fps", 0);
        ShowFps = PlayerPrefs.GetInt("set.showfps", 0) == 1;
        MouseSensitivity = PlayerPrefs.GetFloat("set.mouse", 1f);
        AimSensitivity = PlayerPrefs.GetFloat("set.aim", 1f);
        InvertY = PlayerPrefs.GetInt("set.inverty", 0) == 1;
        PlayerName = PlayerPrefs.GetString("set.name", "Survivor");
        Apply();
    }

    public static void Save()
    {
        PlayerPrefs.SetFloat("set.master", MasterVolume);
        PlayerPrefs.SetFloat("set.effects", EffectsVolume);
        PlayerPrefs.SetFloat("set.ui", UiScale);
        PlayerPrefs.SetFloat("set.fov", Fov);
        PlayerPrefs.SetFloat("set.view", ViewDistance);
        PlayerPrefs.SetInt("set.quality", Quality);
        PlayerPrefs.SetInt("set.fullscreen", Fullscreen ? 1 : 0);
        PlayerPrefs.SetInt("set.vsync", VSync ? 1 : 0);
        PlayerPrefs.SetInt("set.fps", FpsLimit);
        PlayerPrefs.SetInt("set.showfps", ShowFps ? 1 : 0);
        PlayerPrefs.SetFloat("set.mouse", MouseSensitivity);
        PlayerPrefs.SetFloat("set.aim", AimSensitivity);
        PlayerPrefs.SetInt("set.inverty", InvertY ? 1 : 0);
        PlayerPrefs.SetString("set.name", PlayerName);
        PlayerPrefs.Save();
    }

    public static void ResetToDefaults()
    {
        MasterVolume = 1f; EffectsVolume = 1f;
        UiScale = 1f; Fov = 75f; ViewDistance = 550f; Quality = -1;
        Fullscreen = true; VSync = true; FpsLimit = 0; ShowFps = false;
        MouseSensitivity = 1f; AimSensitivity = 1f; InvertY = false;
        Apply();
    }

    // 今の値をゲームに反映する
    public static void Apply()
    {
        AudioListener.volume = MasterVolume;
        GInput.Sensitivity = MouseSensitivity;
        if (Quality >= 0 && Quality < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != Quality)
            QualitySettings.SetQualityLevel(Quality, true);
        QualitySettings.vSyncCount = VSync ? 1 : 0;
        Application.targetFrameRate = FpsLimit > 0 ? FpsLimit : -1;
        if (Screen.fullScreen != Fullscreen) Screen.fullScreen = Fullscreen;
        if (WorldGen.I != null) WorldGen.I.viewRadius = ViewDistance;
        var pc = PlayerController.Instance;
        if (pc != null && pc.cam != null) pc.cam.farClipPlane = ViewDistance + 50f;
    }
}
