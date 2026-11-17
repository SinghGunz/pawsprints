using UnityEngine;

public class NPC : Identity
{
    public Sprite[] frames;
    public Transform body;   // รูปนกฮูก (collider อยู่ที่ตัวแม่ ขนาดไม่เปลี่ยนตอนเด้ง)

    SpriteRenderer sr;
    float appearTime;

    void OnEnable()
    {
        appearTime = Time.time;
        body.localScale = Vector3.zero;
    }

    void Start()
    {
        sr = body.GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        // กระพือปีก 2 เฟรม
        int f = (int)(Time.time * 2) % frames.Length;
        sr.sprite = frames[f];

        // โผล่ขึ้นมาแบบเด้งๆ
        float t = (Time.time - appearTime) / 0.4f;
        body.localScale = Vector3.one * Effects.PopScale(t);
    }

    public override void Interact(GameManager gm)
    {
        gm.TalkToNpc();
    }
}
