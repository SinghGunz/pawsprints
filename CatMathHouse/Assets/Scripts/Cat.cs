using System.Collections.Generic;
using UnityEngine;

public class Cat : MonoBehaviour
{
    public GameManager gm;
    public Transform body;        // รูปแมวเป็นลูกของตัวแมว จะได้กระโดด/ยืดหดได้โดยตำแหน่งจริงไม่เพี้ยน
    public float moveSpeed = 7f;
    public float dashCooldown = 2.2f;
    public float dashInvincibleDuration = 0.38f;
    public Sprite[] downSprites;
    public Sprite[] upSprites;
    public Sprite[] sideSprites;

    SpriteRenderer sr;
    Vector3 startPos;
    Vector3 targetPos;
    Vector2 facing = Vector2.down;
    bool isMoving = false;
    bool isDashing = false;
    int frame = 0;
    float squash = 0;             // ตอนลงพื้นตัวจะแบนนิดนึงแล้วเด้งกลับ
    float nextDashTime = 0;
    float invincibleUntil = 0;
    bool hitBlink = false;

    Stack<Vector2Int> autoPath;   // เส้นทางจาก Pathfinding (Pop ออกมาเดินทีละก้าว)
    Vector2 autoEndFace = Vector2.up;

    void Start()
    {
        sr = body.GetComponent<SpriteRenderer>();
        startPos = transform.position;
        targetPos = transform.position;
    }

    void Update()
    {
        UpdateVisualEffects();

        // ยืดหดตัว
        squash = Mathf.MoveTowards(squash, 0, Time.deltaTime * 6);
        body.localScale = new Vector3(1 + squash * 0.25f, 1 - squash * 0.25f, 1);

        if (isMoving)
        {
            float spd = isDashing ? moveSpeed * 2.5f : moveSpeed;
            transform.position = Vector3.MoveTowards(transform.position, targetPos, spd * Time.deltaTime);

            float totalDist = Mathf.Max(0.01f, Vector3.Distance(startPos, targetPos));
            float progress = 1f - Vector3.Distance(transform.position, targetPos) / totalDist;
            float arcHeight = isDashing ? 0.32f : 0.2f;
            body.localPosition = new Vector3(0, Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI) * arcHeight, 0);

            if (transform.position == targetPos)
            {
                isMoving = false;
                isDashing = false;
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

        Vector2 dir = ReadMoveInput();

        // สกิล Dash [Shift]: พุ่งเร็ว 2 ช่อง + อมตะชั่วคราวผ่านวิญญาณพายุได้!
        if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
        {
            if (dir != Vector2.zero) facing = dir;
            if (TryDash()) return;
        }

        if (dir != Vector2.zero)
        {
            StopAutoWalk(); // กดเดินเองจะหยุดโหมดเดินตาม Stack ทันที
            facing = dir;
            Vector3 next = transform.position + (Vector3)dir;
            // ถ้าช่องข้างหน้าไม่มี collider (ต้นไม้, พุ่มไม้, รั้ว, บ้าน, หิน, NPC, มินิเควส) ถึงจะเดินได้
            if (IsWalkable(next))
            {
                StartStep(next, false);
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
            if (stepDir.sqrMagnitude > 0.01f && IsWalkable(next))
            {
                facing = new Vector2(Mathf.Clamp(Mathf.Round(stepDir.x), -1, 1), Mathf.Clamp(Mathf.Round(stepDir.y), -1, 1));
                StartStep(next, false);
                UpdateSprite();
                gm.OnPathStepPopped();
            }
            else
            {
                StopAutoWalk();
            }
        }
    }

    Vector2 ReadMoveInput()
    {
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) return Vector2.up;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) return Vector2.down;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) return Vector2.left;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) return Vector2.right;
        return Vector2.zero;
    }

    bool IsWalkable(Vector3 pos)
    {
        int x = Mathf.RoundToInt(pos.x);
        int y = Mathf.RoundToInt(pos.y);
        if (x < 1 || x > 15 || y < 1 || y > 11) return false;
        return Physics2D.OverlapPoint(new Vector2(x, y)) == null;
    }

    // พุ่งตัว 2 ช่อง (หรือ 1 ช่องถ้าติดกำแพง) พร้อมอมตะ 0.38 วินาที
    public bool TryDash()
    {
        if (isMoving || !IsDashReady()) return false;

        Vector3 step1 = transform.position + (Vector3)facing;
        Vector3 step2 = transform.position + (Vector3)(facing * 2f);
        Vector3 dest = transform.position;

        if (IsWalkable(step1))
        {
            dest = IsWalkable(step2) ? step2 : step1;
        }
        else
        {
            return false;
        }

        StopAutoWalk();
        nextDashTime = Time.time + dashCooldown;
        invincibleUntil = Mathf.Max(invincibleUntil, Time.time + dashInvincibleDuration);
        hitBlink = false;

        StartStep(dest, true);
        UpdateSprite();
        SoundManager.Play("dash", 0.85f);
        Effects.instance.Burst(Effects.instance.star, transform.position, 6, 2.2f, new Color(1f, 0.88f, 0.42f));
        gm.OnCatManualStep(Vector2Int.RoundToInt(dest));
        return true;
    }

    void StartStep(Vector3 next, bool dashing)
    {
        startPos = transform.position;
        targetPos = next;
        isMoving = true;
        isDashing = dashing;
        frame = 1 - frame;
        if (!dashing) SoundManager.Play("step", 0.5f);
        Effects.instance.Dust(transform.position);
    }

    void UpdateVisualEffects()
    {
        if (sr == null && body != null) sr = body.GetComponent<SpriteRenderer>();
        if (sr == null) return;

        if (Time.time < invincibleUntil)
        {
            if (isDashing)
            {
                sr.color = new Color(1f, 0.92f, 0.55f, 1f);
            }
            else if (hitBlink)
            {
                float alpha = ((int)(Time.time * 16f) % 2 == 0) ? 0.35f : 1f;
                sr.color = new Color(1f, 0.7f, 0.78f, alpha);
            }
            else
            {
                sr.color = new Color(1f, 0.95f, 0.72f, 1f);
            }
        }
        else
        {
            hitBlink = false;
            sr.color = Color.white;
        }
    }

    public void TriggerHitInvincibility(float duration)
    {
        invincibleUntil = Mathf.Max(invincibleUntil, Time.time + duration);
        hitBlink = true;
    }

    public bool IsInvincible() { return Time.time < invincibleUntil; }
    public bool IsDashing() { return isDashing; }
    public bool IsDashReady() { return Time.time >= nextDashTime; }
    public float DashCooldownLeft() { return Mathf.Max(0f, nextDashTime - Time.time); }

    public void ResetSkills()
    {
        nextDashTime = 0;
        invincibleUntil = 0;
        isDashing = false;
        hitBlink = false;
        if (sr != null) sr.color = Color.white;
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
        startPos = pos;
        targetPos = pos;
        isMoving = false;
        isDashing = false;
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
