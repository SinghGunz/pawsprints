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
}
