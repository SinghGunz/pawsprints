using System.Collections.Generic;
using UnityEngine;

// ศัตรูลาดตระเวน (วิญญาณพายุ) เดินวนตามเส้นทางแบบคิววงกลม (Circular Queue<Vector2Int>)
// หยุดรอทันทีตอนเปิดบทสนทนา/ตอบโจทย์ เพื่อความยุติธรรมกับผู้เล่น
public class PatrolHazard : MonoBehaviour
{
    public GameManager gm;
    public Transform body;
    public Sprite[] frames;
    public Vector2Int[] waypoints;
    public float speed = 2.3f;

    // โครงสร้างข้อมูล Queue แบบวนรอบ: Dequeue จุดถัดไปมาเดิน แล้ว Enqueue กลับไปต่อท้ายคิว
    Queue<Vector2Int> patrolQueue = new Queue<Vector2Int>();
    Vector3 currentTarget;
    SpriteRenderer sr;
    float bobPhase;

    void Awake()
    {
        if (body != null) sr = body.GetComponent<SpriteRenderer>();
        bobPhase = Random.Range(0f, 6.28f);
    }

    // รีเซ็ตคิวลาดตระเวน โดยเลือกเริ่มที่จุดห่างจากแมวที่สุด กันโดนชนทันทีตอนเริ่มด่าน
    public void ResetPatrol(Vector3 catPos)
    {
        patrolQueue.Clear();
        if (waypoints == null || waypoints.Length == 0) return;

        int startIdx = 0;
        float bestDist = -1f;
        for (int i = 0; i < waypoints.Length; i++)
        {
            float d = Vector2.Distance(waypoints[i], catPos);
            if (d > bestDist)
            {
                bestDist = d;
                startIdx = i;
            }
        }

        transform.position = new Vector3(waypoints[startIdx].x, waypoints[startIdx].y, 0);
        for (int i = 1; i <= waypoints.Length; i++)
        {
            patrolQueue.Enqueue(waypoints[(startIdx + i) % waypoints.Length]);
        }

        NextWaypoint();
    }

    void NextWaypoint()
    {
        if (patrolQueue.Count == 0) return;
        Vector2Int next = patrolQueue.Dequeue();
        patrolQueue.Enqueue(next); // วนกลับเข้าท้ายคิว (Circular Queue)
        currentTarget = new Vector3(next.x, next.y, 0);
    }

    public int QueueCount()
    {
        return patrolQueue.Count;
    }

    void Update()
    {
        if (sr == null && body != null) sr = body.GetComponent<SpriteRenderer>();
        if (frames != null && frames.Length > 0 && sr != null)
        {
            sr.sprite = frames[(int)(Time.time * 6f) % frames.Length];
        }
        if (body != null)
        {
            body.localPosition = new Vector3(0, Mathf.Sin(Time.time * 4.5f + bobPhase) * 0.1f, 0);
        }

        // หยุดเดินระหว่างเปิดบทสนทนา โจทย์คณิต หรือแผงตั้งค่าเสียง
        if (gm == null || !gm.CanMove()) return;
        if (patrolQueue.Count == 0) return;

        Vector3 dir = currentTarget - transform.position;
        if (sr != null && Mathf.Abs(dir.x) > 0.05f) sr.flipX = dir.x < 0;

        transform.position = Vector3.MoveTowards(transform.position, currentTarget, speed * Time.deltaTime);
        if (Vector3.Distance(transform.position, currentTarget) < 0.03f)
        {
            transform.position = currentTarget;
            NextWaypoint();
        }

        // เช็คการชนกับแมว (ถ้าแมวไม่ได้อยู่ในสถานะอมตะจากการ Dash หรือเพิ่งโดนชน)
        if (gm.cat != null && !gm.cat.IsInvincible())
        {
            if (Vector2.Distance(transform.position, gm.cat.transform.position) < 0.56f)
            {
                gm.OnHitByHazard(this);
            }
        }
    }
}
