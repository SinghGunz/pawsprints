using TMPro;
using UnityEngine;
using UnityEngine.UI;

// หน้าเมนูหลัก: เริ่มเล่น / วิธีเล่น / ตั้งค่าเสียง / แสดงสถิติแรงก์ & คะแนนสูงสุด / ออกจากเกม
public class MainMenu : MonoBehaviour
{
    public Button playButton;
    public Button howToButton;
    public Button quitButton;
    public Button closeHowToButton;
    public GameObject howToPanel;
    public GameObject bestBadge;
    public AudioPanel audioPanel;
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

        int bestScore = PlayerPrefs.GetInt("bestScore", 0);
        string bestRank = PlayerPrefs.GetString("bestRank", "");
        float bestTime = PlayerPrefs.GetFloat("bestTime", 0);
        if (bestScore > 0)
        {
            if (bestBadge != null) bestBadge.SetActive(true);
            bestText.text = UIManager.FixThai("สถิติสูงสุด: แรงก์ " + bestRank + "  |  " + bestScore + " คะแนน  |  เวลา " + GameManager.TimeText(bestTime));
        }
        else if (bestTime > 0)
        {
            if (bestBadge != null) bestBadge.SetActive(true);
            bestText.text = UIManager.FixThai("สถิติเร็วที่สุด  " + GameManager.TimeText(bestTime));
        }
        else
        {
            if (bestBadge != null) bestBadge.SetActive(false);
            bestText.text = "";
        }
    }

    void Update()
    {
        if (catImage != null)
        {
            float y = Mathf.Abs(Mathf.Sin(Time.time * 3f)) * 14f;
            catImage.anchoredPosition = new Vector2(catImage.anchoredPosition.x, -90 + y);
        }
        if (owlImage != null && owlFrames != null && owlFrames.Length > 0)
        {
            owlImage.sprite = owlFrames[(int)(Time.time * 2) % owlFrames.Length];
        }

        if (audioPanel != null && audioPanel.IsOpen()) return;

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
