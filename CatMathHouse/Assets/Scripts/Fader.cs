using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// จอดำค่อยๆ จางตอนเข้าฉาก และค่อยๆ มืดก่อนเปลี่ยนฉาก
public class Fader : MonoBehaviour
{
    public static Fader instance;

    Image image;
    float alpha = 1;
    float target = 0;
    string nextScene;

    void Awake()
    {
        instance = this;
        image = GetComponent<Image>();
    }

    void Update()
    {
        alpha = Mathf.MoveTowards(alpha, target, Time.deltaTime * 3f);
        image.color = new Color(0, 0, 0, alpha);
        image.raycastTarget = alpha > 0.01f;

        if (nextScene != null && alpha >= 1)
        {
            SceneManager.LoadScene(nextScene);
            nextScene = null;
        }
    }

    public static void LoadScene(string name)
    {
        if (instance == null)
        {
            SceneManager.LoadScene(name);
            return;
        }
        instance.nextScene = name;
        instance.target = 1;
    }
}
