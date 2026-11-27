using System;
using System.Collections.Generic;
using UnityEngine;

// เล่นเสียงจาก Resources/Sounds (cache ไว้ใน Dictionary) พร้อมระบบปรับระดับเสียง BGM / SFX และปิดเสียง (บันทึกใน PlayerPrefs)
public class SoundManager : MonoBehaviour
{
    public static SoundManager instance;
    public static event Action OnVolumeChanged;

    public float bgmVolume = 0.28f;
    public float sfxVolume = 0.55f;
    public bool muted = false;

    AudioSource sfx;
    AudioSource music;
    Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        bgmVolume = PlayerPrefs.GetFloat("bgmVol", 0.28f);
        sfxVolume = PlayerPrefs.GetFloat("sfxVol", 0.55f);
        muted = PlayerPrefs.GetInt("muted", 0) == 1;

        sfx = gameObject.AddComponent<AudioSource>();
        music = gameObject.AddComponent<AudioSource>();
        music.clip = Resources.Load<AudioClip>("Sounds/music");
        music.loop = true;
        ApplyVolume();
        music.Play();
    }

    public static float BgmVolume => instance != null ? instance.bgmVolume : 0.28f;
    public static float SfxVolume => instance != null ? instance.sfxVolume : 0.55f;
    public static bool IsMuted => instance != null && instance.muted;

    public static void SetBgmVolume(float v)
    {
        if (instance == null) return;
        instance.bgmVolume = Mathf.Clamp01(v);
        if (instance.bgmVolume > 0.01f) instance.muted = false;
        instance.SaveAndApply();
    }

    public static void SetSfxVolume(float v)
    {
        if (instance == null) return;
        instance.sfxVolume = Mathf.Clamp01(v);
        if (instance.sfxVolume > 0.01f) instance.muted = false;
        instance.SaveAndApply();
    }

    public static void ToggleMute()
    {
        if (instance == null) return;
        instance.muted = !instance.muted;
        instance.SaveAndApply();
    }

    void SaveAndApply()
    {
        PlayerPrefs.SetFloat("bgmVol", bgmVolume);
        PlayerPrefs.SetFloat("sfxVol", sfxVolume);
        PlayerPrefs.SetInt("muted", muted ? 1 : 0);
        PlayerPrefs.Save();
        ApplyVolume();
        OnVolumeChanged?.Invoke();
    }

    void ApplyVolume()
    {
        if (music != null) music.volume = muted ? 0f : bgmVolume;
    }

    public static void Play(string name, float volume = 1f)
    {
        if (instance == null) return;
        if (instance.music.clip != null && !instance.music.isPlaying) instance.music.Play();
        if (instance.muted || instance.sfxVolume <= 0.001f) return;

        if (!instance.clips.TryGetValue(name, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>("Sounds/" + name);
            instance.clips[name] = clip;
        }
        if (clip != null) instance.sfx.PlayOneShot(clip, volume * instance.sfxVolume);
    }
}
