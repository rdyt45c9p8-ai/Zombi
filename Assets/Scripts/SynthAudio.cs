using UnityEngine;

// 音声ファイルなしで効果音を自動生成する(仮の音)
public static class SynthAudio
{
    static AudioClip gun, shotgun, swing, hit, hurt, empty, groan;

    public static AudioClip Gun { get { if (gun == null) gun = Make("gun", 0.20f, 18f, 0f, 1f, 0.5f); return gun; } }
    public static AudioClip Shotgun { get { if (shotgun == null) shotgun = Make("shotgun", 0.35f, 10f, 0f, 1f, 0.3f); return shotgun; } }
    public static AudioClip Swing { get { if (swing == null) swing = Make("swing", 0.25f, 9f, 0f, 1f, 0.08f); return swing; } }
    public static AudioClip Hit { get { if (hit == null) hit = Make("hit", 0.15f, 25f, 90f, 0.3f, 0.3f); return hit; } }
    public static AudioClip Hurt { get { if (hurt == null) hurt = Make("hurt", 0.25f, 10f, 140f, 0.2f, 0.3f); return hurt; } }
    public static AudioClip Empty { get { if (empty == null) empty = Make("empty", 0.05f, 60f, 800f, 0f, 1f); return empty; } }
    public static AudioClip Groan { get { if (groan == null) groan = Make("groan", 0.6f, 3.5f, 65f, 0.35f, 0.15f); return groan; } }

    static AudioClip Make(string name, float duration, float decay, float freq, float noiseMix, float lowpass)
    {
        int rate = 44100;
        int n = (int)(duration * rate);
        var data = new float[n];
        var rng = new System.Random(12345);
        float prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            prev += lowpass * (noise - prev);
            float tone = freq > 0f ? Mathf.Sin(2f * Mathf.PI * freq * t) : 0f;
            float s = (prev * 1.8f * noiseMix + tone * (1f - noiseMix)) * Mathf.Exp(-decay * t);
            data[i] = Mathf.Clamp(s, -1f, 1f);
        }
        var clip = AudioClip.Create(name, n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public static void Play(AudioClip clip, Vector3 pos, float volume = 1f)
    {
        if (clip != null) AudioSource.PlayClipAtPoint(clip, pos, volume * Settings.EffectsVolume);
    }
}
