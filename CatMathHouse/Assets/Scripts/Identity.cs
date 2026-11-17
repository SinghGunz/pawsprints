using UnityEngine;

// คลาสแม่ของทุกอย่างที่แมวกด E ใส่ได้ (บ้าน, NPC)
public abstract class Identity : MonoBehaviour
{
    public string displayName;

    public abstract void Interact(GameManager gm);
}
