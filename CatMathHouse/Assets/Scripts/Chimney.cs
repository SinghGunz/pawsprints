using UnityEngine;

// ปล่อยควันออกจากปล่องไฟบ้านหลักเรื่อยๆ
public class Chimney : MonoBehaviour
{
    public float interval = 0.6f;
    float timer;

    void Update()
    {
        timer += Time.deltaTime;
        if (timer < interval) return;
        timer = 0;

        Vector3 vel = new Vector3(Random.Range(-0.15f, 0.15f), 0.7f, 0);
        Particle p = Effects.instance.Spawn(Effects.instance.smoke, transform.position, vel, 2f, new Color(1, 1, 1, 0.8f));
        p.grow = 0.4f;
        p.transform.localScale = Vector3.one * 0.5f;
    }
}
