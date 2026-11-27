using System.Collections.Generic;
using UnityEngine;

public class House : Identity
{
    public bool isMainHouse;
    public Transform door; // จุดหน้าประตู แมวต้องยืนตรงนี้แล้วกด E

    float bounceTime = -10;

    void Update()
    {
        // บ้านเด้งยืดหดตอนเข้าถูกหลัง ค่อยๆ เบาลงจนหยุด
        float t = (Time.time - bounceTime) / 0.5f;
        if (t > 1)
        {
            transform.localScale = Vector3.one;
            return;
        }
        float s = Mathf.Sin(t * Mathf.PI * 3) * 0.08f * (1 - t);
        transform.localScale = new Vector3(1 - s, 1 + s, 1);
    }

    public void Bounce()
    {
        bounceTime = Time.time;
    }

    public override void Interact(GameManager gm)
    {
        gm.EnterHouse(this);
    }

    public Vector2Int DoorGrid()
    {
        return Vector2Int.RoundToInt(door.position);
    }

    // ระบบ Pathfinding ใน House: หาเส้นทางจากตำแหน่งแมวมาหน้าประตูบ้านนี้ แล้วเก็บลง Stack
    public Stack<Vector2Int> FindPathFrom(Vector2Int start)
    {
        return FindPath(start, DoorGrid(), false);
    }

    // หาทางสั้นสุดด้วย BFS (Queue + Dictionary) หลบต้นไม้/หิน/บ้าน/NPC
    // แล้วไล่ย้อนจากปลายทางกลับต้นทาง Push ลง Stack (LIFO)
    // ช่องแรกที่ Pop ออกมาจึงเป็นก้าวแรกที่แมวต้องเดินไปหาเป้าหมายพอดี
    public static Stack<Vector2Int> FindPath(Vector2Int start, Vector2Int goal, bool stopAdjacent = false)
    {
        Stack<Vector2Int> path = new Stack<Vector2Int>();
        if (Reached(start, goal, stopAdjacent)) return path;

        Queue<Vector2Int> frontier = new Queue<Vector2Int>();
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        frontier.Enqueue(start);
        cameFrom[start] = start;

        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        Vector2Int reached = start;
        bool found = false;

        while (frontier.Count > 0)
        {
            Vector2Int cur = frontier.Dequeue();
            if (Reached(cur, goal, stopAdjacent))
            {
                reached = cur;
                found = true;
                break;
            }

            foreach (Vector2Int d in dirs)
            {
                Vector2Int next = cur + d;
                if (next.x < 1 || next.x > 15 || next.y < 1 || next.y > 11) continue;
                if (cameFrom.ContainsKey(next)) continue;

                // ถ้าช่องนั้นไม่มี collider ขวาง จึงเดินผ่านได้
                if (Physics2D.OverlapPoint(new Vector2(next.x, next.y)) != null) continue;

                cameFrom[next] = cur;
                frontier.Enqueue(next);
            }
        }

        if (!found) return path;

        // ย้อนรอยจากปลายทางกลับจุดเริ่ม แล้ว Push ลง Stack
        Vector2Int step = reached;
        while (step != start)
        {
            path.Push(step);
            step = cameFrom[step];
        }
        return path;
    }

    static bool Reached(Vector2Int pos, Vector2Int goal, bool stopAdjacent)
    {
        if (!stopAdjacent) return pos == goal;
        return Mathf.Abs(pos.x - goal.x) + Mathf.Abs(pos.y - goal.y) == 1;
    }
}
