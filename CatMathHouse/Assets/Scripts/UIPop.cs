using UnityEngine;

// ทำให้ UI เด้งขยายขึ้นมาตอนเปิด (ใส่ delay ได้ ปุ่มจะได้เด้งทีละอัน)
public class UIPop : MonoBehaviour
{
    public float delay = 0;
    public float duration = 0.25f;

    float startTime;
    public bool playing;

    void OnEnable()
    {
        Play();
    }

    public void Play()
    {
        startTime = Time.time + delay;
        playing = true;
        transform.localScale = Vector3.zero;
    }

    void Update()
    {
        if (!playing) return;
        float t = (Time.time - startTime) / duration;
        transform.localScale = Vector3.one * Effects.PopScale(t);
        if (t >= 1) playing = false;
    }
}
