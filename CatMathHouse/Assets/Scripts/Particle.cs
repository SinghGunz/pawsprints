using UnityEngine;

// อนุภาค 1 ชิ้น: เคลื่อนที่, หมุน, ค่อยๆ จางหายแล้วลบตัวเอง
public class Particle : MonoBehaviour
{
    public Vector3 velocity;
    public float gravity = 0;
    public float spin = 0;
    public float grow = 0;
    public float life = 1;

    float age = 0;
    SpriteRenderer sr;
    Color startColor;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        startColor = sr.color;
    }

    void Update()
    {
        age += Time.deltaTime;
        velocity.y -= gravity * Time.deltaTime;
        transform.position += velocity * Time.deltaTime;
        transform.Rotate(0, 0, spin * Time.deltaTime);
        transform.localScale += Vector3.one * grow * Time.deltaTime;

        float t = age / life;
        Color c = startColor;
        c.a = startColor.a * (1 - t * t);
        sr.color = c;

        if (age >= life || transform.localScale.x <= 0) Destroy(gameObject);
    }
}
