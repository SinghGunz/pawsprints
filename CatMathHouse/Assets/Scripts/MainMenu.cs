using TMPro;
using UnityEngine;
using UnityEngine.UI;

// หน้าเมนูหลัก: เริ่มเล่น / วิธีเล่น / ออกจากเกม
public class MainMenu : MonoBehaviour
{
    public Button playButton;
    public Button howToButton;
    public Button quitButton;
    public Button closeHowToButton;
    public GameObject howToPanel;
    public RectTransform catImage;
    public Image owlImage;
    public Sprite[] owlFrames;
    public TMP_Text bestText;

    void Start()
    {
        playButton.onClick.AddListener(Play);
        howToButton.onClick.AddListener(OpenHowTo);
        quitButton.onClick.AddListener(Quit);
        closeHowToButton.onClick.AddListener(CloseHowTo);
        howToPanel.SetActive(false);

        // โชว์สถิติเวลาเร็วที่สุดที่เคยเล่นได้
        float best = PlayerPrefs.GetFloat("bestTime", 0);
        if (best > 0) bestText.text = UIManager.FixThai("สถิติเร็วที่สุด  " + GameManager.TimeText(best));
        else bestText.text = "";
    }

    void Update()
    {
        // แมวกระโดดเบาๆ นกฮูกกระพือปีก หน้าเมนูจะได้ไม่นิ่งเกินไป
        float y = Mathf.Abs(Mathf.Sin(Time.time * 3f)) * 14f;
        catImage.anchoredPosition = new Vector2(catImage.anchoredPosition.x, -90 + y);
        owlImage.sprite = owlFrames[(int)(Time.time * 2) % owlFrames.Length];

        if (howToPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return)) CloseHowTo();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) Play();
    }

    public void Play()
    {
        Fader.LoadScene("Game");
    }

    public void OpenHowTo()
    {
        howToPanel.SetActive(true);
    }

    public void CloseHowTo()
    {
        howToPanel.SetActive(false);
    }

    public void Quit()
    {
        Debug.Log("Quit game");
        Application.Quit();
    }
}
