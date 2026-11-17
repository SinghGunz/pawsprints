using UnityEngine;

// เอฟเฟกต์ทั้งหมดในเกม: ดาวแตก, หัวใจ, ฝุ่น, ควัน, กระดาษสี, กล้องสั่น
public class Effects : MonoBehaviour
{
    public static Effects instance;

    public Camera cam;
    public Sprite star;
    public Sprite heart;
    public Sprite dust;
    public Sprite smoke;
    public Sprite confetti;

    Vector3 camStart;
    float shakeTime;
    float shakePower;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        camStart = cam.transform.position;
    }

    void Update()
    {
        // กล้องสั่น: ขยับกล้องไปมาแบบสุ่มจนหมดเวลา
        if (shakeTime > 0)
        {
            shakeTime -= Time.deltaTime;
            cam.transform.position = camStart + (Vector3)(Random.insideUnitCircle * shakePower);
        }
        else
        {
            cam.transform.position = camStart;
        }
    }

    public void Shake(float power, float time)
    {
        shakePower = power;
        shakeTime = time;
    }

    // สร้างอนุภาค 1 ชิ้น
    public Particle Spawn(Sprite sprite, Vector3 pos, Vector3 velocity, float life, Color color)
    {
        GameObject go = new GameObject("FX");
        go.transform.position = pos;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 20;
        Particle p = go.AddComponent<Particle>();
        p.velocity = velocity;
        p.life = life;
        return p;
    }

    // พุ่งออกรอบตัวเป็นวงกลม
    public void Burst(Sprite sprite, Vector3 pos, int count, float speed, Color color)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2 / count;
            Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            Particle p = Spawn(sprite, pos, dir * speed * Random.Range(0.7f, 1.2f), 0.8f, color);
            p.gravity = 3f;
            p.spin = Random.Range(-300f, 300f);
        }
    }

    // ฝุ่นเล็กๆ ตอนแมวก้าวเท้า
    public void Dust(Vector3 pos)
    {
        for (int i = 0; i < 2; i++)
        {
            Vector3 vel = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.2f, 0.6f), 0);
            Particle p = Spawn(dust, pos + new Vector3(0, -0.4f, 0), vel, 0.35f, Color.white);
            p.grow = -1.5f;
        }
    }

    // ควันฟุ้งตอนคุณนกฮูกโผล่หรือหายไป
    public void Puff(Vector3 pos)
    {
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI * 2 / 8;
            Vector3 vel = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * 1.5f;
            Particle p = Spawn(smoke, pos, vel, 0.5f, Color.white);
            p.grow = 1.5f;
        }
    }

    // กระดาษสีโปรยลงมาทั้งจอตอนชนะ
    public void Confetti()
    {
        Color[] colors = { new Color(1f, 0.4f, 0.5f), new Color(1f, 0.85f, 0.3f), new Color(0.4f, 0.8f, 1f), new Color(0.5f, 0.95f, 0.5f), new Color(0.8f, 0.6f, 1f) };
        for (int i = 0; i < 120; i++)
        {
            Vector3 pos = camStart + new Vector3(Random.Range(-11f, 11f), Random.Range(8f, 16f), 10);
            Vector3 vel = new Vector3(Random.Range(-1f, 1f), Random.Range(-4f, -2f), 0);
            Particle p = Spawn(confetti, pos, vel, 4f, colors[i % colors.Length]);
            p.spin = Random.Range(-400f, 400f);
        }
    }

    // ทำให้ขยายแบบเด้งๆ: t = 0 ถึง 1 ได้ขนาด 0 ไป 1.15 แล้วกลับมา 1
    public static float PopScale(float t)
    {
        if (t <= 0) return 0;
        if (t >= 1) return 1;
        if (t < 0.7f) return t / 0.7f * 1.15f;
        return 1.15f - (t - 0.7f) / 0.3f * 0.15f;
    }
}
