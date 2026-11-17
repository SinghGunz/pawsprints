using UnityEngine;

// เล่นเสียงจากโฟลเดอร์ Resources/Sounds และเปิดเพลงพื้นหลังวนไป
public class SoundManager : MonoBehaviour
{
    public static SoundManager instance;

    AudioSource sfx;
    AudioSource music;

    void Awake()
    {
        instance = this;
        sfx = gameObject.AddComponent<AudioSource>();
        music = gameObject.AddComponent<AudioSource>();
        music.clip = Resources.Load<AudioClip>("Sounds/music");
        music.loop = true;
        music.volume = 0.5f;
        music.Play();
    }

    public static void Play(string name, float volume = 1f)
    {
        if (instance == null) return;
        AudioClip clip = Resources.Load<AudioClip>("Sounds/" + name);
        if (clip != null) instance.sfx.PlayOneShot(clip, volume);
    }
}
