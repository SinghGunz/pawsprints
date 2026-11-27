using UnityEngine;

// ประเภทของมินิเควสสุ่มที่สปอว์นบนแมพ
public enum QuestKind { Key, Fish, ClueBox }

// วัตถุมินิเควส สืบทอดจาก Identity เหมือน House และ NPC (แมวกด E โต้ตอบด้วยโค้ดเดียวกัน)
public class QuestObject : Identity
{
    public QuestKind kind;
    public Transform body; // รูปไอเทม (collider อยู่ที่ตัวแม่ ขนาดไม่เปลี่ยนตอนเด้ง)

    SpriteRenderer sr;
    float appearTime;

    void OnEnable()
    {
        appearTime = Time.time;
        if (body != null) body.localScale = Vector3.zero;
    }

    void Update()
    {
        if (body == null) return;
        float t = (Time.time - appearTime) / 0.4f;
        body.localScale = Vector3.one * Effects.PopScale(t);
    }

    public void Setup(QuestKind questKind, string title, Sprite icon)
    {
        kind = questKind;
        displayName = title;
        if (sr == null && body != null) sr = body.GetComponent<SpriteRenderer>();
        if (sr != null) sr.sprite = icon;
    }

    public override void Interact(GameManager gm)
    {
        gm.CompleteMiniQuest(this);
    }
}
