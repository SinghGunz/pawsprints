using UnityEngine;

// ประเภทของมินิเควสสุ่มที่สปอว์นบนแมพ
public enum QuestKind { Key, Fish, ClueBox }

// วัตถุมินิเควส สืบทอดจาก Identity เหมือน House และ NPC (แมวกด E โต้ตอบด้วยโค้ดเดียวกัน)
// พิเศษ: ถ้าเป็นปลาทู (Fish) จะกระโดดหนีน้องส้มได้สูงสุด 3 ครั้ง! (กด Shift พุ่งจับหรือไล่ต้อนให้จนมุม)
public class QuestObject : Identity
{
    public GameManager gm;
    public QuestKind kind;
    public Transform body; // รูปไอเทม (collider อยู่ที่ตัวแม่ ขนาดไม่เปลี่ยนตอนเด้ง)
    public int fleeLeft = 0;

    SpriteRenderer sr;
    float appearTime;
    bool isHopping;
    Vector3 hopStart;
    Vector3 hopTarget;
    float nextFleeTime;

    void OnEnable()
    {
        appearTime = Time.time;
        isHopping = false;
        if (body != null) body.localScale = Vector3.zero;
    }

    void Update()
    {
        if (body == null) return;
        float t = (Time.time - appearTime) / 0.4f;
        body.localScale = Vector3.one * Effects.PopScale(t);

        if (isHopping)
        {
            transform.position = Vector3.MoveTowards(transform.position, hopTarget, 8.5f * Time.deltaTime);
            float dist = Mathf.Max(0.01f, Vector3.Distance(hopStart, hopTarget));
            float p = 1f - Vector3.Distance(transform.position, hopTarget) / dist;
            body.localPosition = new Vector3(0, Mathf.Sin(Mathf.Clamp01(p) * Mathf.PI) * 0.35f, 0);

            if (transform.position == hopTarget)
            {
                isHopping = false;
                body.localPosition = Vector3.zero;
                Physics2D.SyncTransforms();
            }
            return;
        }

        // มินิเควสปลาทูจอมซน: เด้งหนีเมื่อแมวเดินเข้าใกล้ (ยกเว้นตอนแมวกด Shift พุ่งจับ!)
        if (kind == QuestKind.Fish && fleeLeft > 0 && gm != null && gm.CanMove()
            && gm.cat != null && !gm.cat.IsDashing() && Time.time >= nextFleeTime)
        {
            Vector2Int myPos = Vector2Int.RoundToInt(transform.position);
            Vector2Int catPos = gm.cat.GridPos();
            int manhattan = Mathf.Abs(myPos.x - catPos.x) + Mathf.Abs(myPos.y - catPos.y);
            if (manhattan <= 2)
            {
                TryFleeFrom(myPos, catPos);
            }
        }
    }

    void TryFleeFrom(Vector2Int myPos, Vector2Int catPos)
    {
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        Vector2Int best = myPos;
        int bestDist = Mathf.Abs(myPos.x - catPos.x) + Mathf.Abs(myPos.y - catPos.y);

        foreach (Vector2Int d in dirs)
        {
            Vector2Int c = myPos + d;
            if (c.x < 1 || c.x > 15 || c.y < 1 || c.y > 11) continue;
            if (c == catPos || gm.IsDoorTile(c)) continue;
            if (Physics2D.OverlapPoint(new Vector2(c.x, c.y)) != null) continue;

            int dist = Mathf.Abs(c.x - catPos.x) + Mathf.Abs(c.y - catPos.y);
            if (dist > bestDist)
            {
                bestDist = dist;
                best = c;
            }
        }

        if (best == myPos) return; // จนมุมแล้ว! จับได้เลย

        fleeLeft--;
        nextFleeTime = Time.time + 0.65f;
        hopStart = transform.position;
        hopTarget = new Vector3(best.x, best.y, 0);
        isHopping = true;
        SoundManager.Play("flee", 0.75f);
        Effects.instance.Burst(Effects.instance.dust, transform.position, 5, 2.0f, new Color(0.65f, 0.9f, 1f));
        gm.OnQuestObjectMoved();
    }

    public void Setup(QuestKind questKind, string title, Sprite icon)
    {
        kind = questKind;
        displayName = title;
        fleeLeft = (questKind == QuestKind.Fish) ? 3 : 0;
        isHopping = false;
        nextFleeTime = Time.time + 0.5f;
        if (sr == null && body != null) sr = body.GetComponent<SpriteRenderer>();
        if (sr != null) sr.sprite = icon;
    }

    public override void Interact(GameManager gm)
    {
        gm.CompleteMiniQuest(this);
    }
}
