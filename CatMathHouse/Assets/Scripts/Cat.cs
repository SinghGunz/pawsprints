using System.Collections.Generic;
using UnityEngine;

public class Cat : MonoBehaviour
{
    public GameManager gm;
    public Transform body;        // รูปแมวเป็นลูกของตัวแมว จะได้กระโดด/ยืดหดได้โดยตำแหน่งจริงไม่เพี้ยน
    public float moveSpeed = 7f;
    public Sprite[] downSprites;
    public Sprite[] upSprites;
    public Sprite[] sideSprites;

    SpriteRenderer sr;
    Vector3 targetPos;
    Vector2 facing = Vector2.down;
    bool isMoving = false;
    int frame = 0;
    float squash = 0;             // ตอนลงพื้นตัวจะแบนนิดนึงแล้วเด้งกลับ

    Stack<Vector2Int> autoPath;   // เส้นทางจาก Pathfinding (Pop ออกมาเดินทีละก้าว)
    Vector2 autoEndFace = Vector2.up;

    void Start()
    {
        sr = body.GetComponent<SpriteRenderer>();
        targetPos = transform.position;
    }

    void Update()
    {
        // ยืดหดตัว
        squash = Mathf.MoveTowards(squash, 0, Time.deltaTime * 6);
        body.localScale = new Vector3(1 + squash * 0.25f, 1 - squash * 0.25f, 1);

        if (isMoving)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPos, moveSpeed * Time.deltaTime);
            // กระโดดเป็นเส้นโค้งระหว่างเดิน 1 ช่อง
            float progress = 1 - Vector3.Distance(transform.position, targetPos);
            body.localPosition = new Vector3(0, Mathf.Sin(progress * Mathf.PI) * 0.2f, 0);

            if (transform.position == targetPos)
            {
                isMoving = false;
                body.localPosition = Vector3.zero;
                squash = 1;

                // เดินตาม Stack จนครบทุกก้าวแล้ว หันหน้าเข้าหาเป้าหมายรอให้กด E
                if (autoPath != null && autoPath.Count == 0)
                {
                    autoPath = null;
                    facing = autoEndFace;
                    UpdateSprite();
                    gm.OnAutoWalkFinished();
                }
            }
            return;
        }

        if (!gm.CanMove()) return;

        if (Input.GetKeyDown(KeyCode.E))
        {
            StopAutoWalk();
            TryInteract();
            return;
        }

        Vector2 dir = Vector2.zero;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) dir = Vector2.up;
        else if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) dir = Vector2.down;
        else if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) dir = Vector2.left;
        else if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) dir = Vector2.right;

        if (dir != Vector2.zero)
        {
            StopAutoWalk(); // กดเดินเองจะหยุดโหมดเดินตาม Stack ทันที
            facing = dir;
            Vector3 next = transform.position + (Vector3)dir;
            // ถ้าช่องข้างหน้าไม่มี collider (ต้นไม้, บ้าน, หิน, NPC, มินิเควส) ถึงจะเดินได้
            if (Physics2D.OverlapPoint(next) == null)
            {
                StartStep(next);
                gm.OnCatManualStep(Vector2Int.RoundToInt(next));
            }
            UpdateSprite();
            return;
        }

        // โหมดเดินอัตโนมัติ: Pop พิกัดก้าวถัดไปออกจาก Stack ทีละช่อง
        if (autoPath != null && autoPath.Count > 0)
        {
            Vector2Int nextCell = autoPath.Pop();
            Vector3 next = new Vector3(nextCell.x, nextCell.y, 0);
            Vector2 stepDir = next - transform.position;
            if (stepDir.sqrMagnitude > 0.01f && Physics2D.OverlapPoint(next) == null)
            {
                facing = new Vector2(Mathf.Clamp(Mathf.Round(stepDir.x), -1, 1), Mathf.Clamp(Mathf.Round(stepDir.y), -1, 1));
                StartStep(next);
                UpdateSprite();
                gm.OnPathStepPopped();
            }
            else
            {
                StopAutoWalk();
            }
        }
    }

    void StartStep(Vector3 next)
    {
        targetPos = next;
        isMoving = true;
        frame = 1 - frame;
        SoundManager.Play("step", 0.5f);
        Effects.instance.Dust(transform.position);
    }

    // สั่งให้แมวเดินตามเส้นทางที่เก็บใน Stack
    public void FollowPath(Stack<Vector2Int> path, Vector2 endFace)
    {
        autoPath = path;
        autoEndFace = endFace;
    }

    public void StopAutoWalk()
    {
        autoPath = null;
    }

    public bool IsAutoWalking()
    {
        return autoPath != null && autoPath.Count > 0;
    }

    public Vector2Int GridPos()
    {
        return Vector2Int.RoundToInt(isMoving ? targetPos : transform.position);
    }

    // กด E: เช็คของที่อยู่ช่องตรงหน้าแมว (Identity = บ้าน, NPC, หรือมินิเควส)
    public void TryInteract()
    {
        Vector3 front = transform.position + (Vector3)facing;
        Collider2D hit = Physics2D.OverlapPoint(front);
        if (hit == null) return;

        Identity obj = hit.GetComponent<Identity>();
        if (obj != null) obj.Interact(gm);
    }

    public void Teleport(Vector3 pos, Vector2 face)
    {
        StopAutoWalk();
        transform.position = pos;
        targetPos = pos;
        isMoving = false;
        facing = face;
        body.localPosition = Vector3.zero;
        UpdateSprite();
    }

    void UpdateSprite()
    {
        if (sr == null) sr = body.GetComponent<SpriteRenderer>();
        if (facing == Vector2.up) sr.sprite = upSprites[frame];
        else if (facing == Vector2.down) sr.sprite = downSprites[frame];
        else sr.sprite = sideSprites[frame];
        sr.flipX = facing == Vector2.left;
    }
}
