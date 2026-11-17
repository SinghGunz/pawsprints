using UnityEngine;

// ลอยขึ้นลงเบาๆ (ใช้กับป้ายตกใจ, ชื่อเกม)
public class Bob : MonoBehaviour
{
    public float height = 0.1f;
    public float speed = 3f;

    Vector3 start;

    void Start()
    {
        start = transform.localPosition;
    }

    void Update()
    {
        transform.localPosition = start + Vector3.up * Mathf.Sin(Time.time * speed) * height;
    }
}
