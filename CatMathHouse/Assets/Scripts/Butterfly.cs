using UnityEngine;

// ผีเสื้อบินสุ่มไปมาในแมพ ให้ฉากดูมีชีวิต (ไม่มี collider แมวเดินผ่านได้)
public class Butterfly : MonoBehaviour
{
    public Sprite[] frames;
    public Vector2 areaMin = new Vector2(1, 1);
    public Vector2 areaMax = new Vector2(15, 11);
    public float speed = 1.2f;

    SpriteRenderer sr;
    Vector3 target;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        NewTarget();
    }

    void Update()
    {
        sr.sprite = frames[(int)(Time.time * 8) % frames.Length]; // กระพือปีก
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
        sr.flipX = target.x < transform.position.x;
        if (Vector3.Distance(transform.position, target) < 0.1f) NewTarget();
    }

    void NewTarget()
    {
        target = new Vector3(Random.Range(areaMin.x, areaMax.x), Random.Range(areaMin.y, areaMax.y), 0);
    }
}
