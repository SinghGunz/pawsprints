using System.Collections.Generic;
using UnityEngine;

// เล่นเสียงจาก Resources/Sounds (cache ไว้ใน Dictionary) และเปิดเพลงพื้นหลังต่อเนื่องข้ามฉาก
public class SoundManager : MonoBehaviour
{
    public static SoundManager instance;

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

        sfx = gameObject.AddComponent<AudioSource>();
        music = gameObject.AddComponent<AudioSource>();
        music.clip = Resources.Load<AudioClip>("Sounds/music");
        music.loop = true;
        music.volume = 0.45f;
        music.Play();
    }

    public static void Play(string name, float volume = 1f)
    {
        if (instance == null) return;
        // กันกรณีเบราว์เซอร์ WebGL บล็อกเพลงตอนเปิดหน้าแรก ให้เริ่มเพลงเมื่อผู้เล่นกดครั้งแรก
        if (instance.music.clip != null && !instance.music.isPlaying) instance.music.Play();

        if (!instance.clips.TryGetValue(name, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>("Sounds/" + name);
            instance.clips[name] = clip;
        }
        if (clip != null) instance.sfx.PlayOneShot(clip, volume);
    }
}
