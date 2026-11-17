using UnityEngine;
using UnityEngine.EventSystems;

// เอาเมาส์ชี้ปุ่มแล้วปุ่มขยายนิดนึง กดแล้วมีเสียง
public class ButtonBounce : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    float targetScale = 1;

    void Update()
    {
        // ถ้ากำลังเด้งโผล่ (UIPop) อยู่ ให้ UIPop คุมขนาดไปก่อน
        UIPop pop = GetComponent<UIPop>();
        if (pop != null && pop.playing) return;

        float s = Mathf.Lerp(transform.localScale.x, targetScale, Time.deltaTime * 15);
        transform.localScale = new Vector3(s, s, 1);
    }

    public void OnPointerEnter(PointerEventData e)
    {
        targetScale = 1.08f;
    }

    public void OnPointerExit(PointerEventData e)
    {
        targetScale = 1;
    }

    public void OnPointerClick(PointerEventData e)
    {
        SoundManager.Play("click");
    }
}
