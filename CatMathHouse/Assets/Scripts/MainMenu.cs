using TMPro;
using UnityEngine;
using UnityEngine.UI;

// หน้าเมนูหลักแบบ Live Pixel-Art Diorama: เริ่มเล่น / วิธีเล่น / ตั้งค่าเสียง / แสดงสถิติแรงก์ & คะแนนสูงสุด
public class MainMenu : MonoBehaviour
{
    public Button playButton;
    public Button howToButton;
    public Button quitButton;
    public Button closeHowToButton;
    public GameObject howToPanel;
    public GameObject bestBadge;
    public AudioPanel audioPanel;
    public TMP_Text bestText;

    // ตัวละครพิกเซลจริงในฉากปก (เคลื่อนไหวเบาๆ มีชีวิตชีวาแบบเกมอินดี้แท้)
    public SpriteRenderer worldCat;
    public Sprite[] catFrames;
    public SpriteRenderer worldOwl;
    public Sprite[] owlFrames;
    public SpriteRenderer worldSpirit;
    public Sprite[] spiritFrames;

    Vector3 catBasePos;
    Vector3 spiritBasePos;

    void Start()
    {
        playButton.onClick.AddListener(Play);
        howToButton.onClick.AddListener(OpenHowTo);
        quitButton.onClick.AddListener(Quit);
        closeHowToButton.onClick.AddListener(CloseHowTo);
        howToPanel.SetActive(false);

        if (worldCat != null) catBasePos = worldCat.transform.position;
        if (worldSpirit != null) spiritBasePos = worldSpirit.transform.position;

        int bestScore = PlayerPrefs.GetInt("bestScore", 0);
        string bestRank = PlayerPrefs.GetString("bestRank", "");
        float bestTime = PlayerPrefs.GetFloat("bestTime", 0);
        if (bestScore > 0)
        {
            if (bestBadge != null) bestBadge.SetActive(true);
            bestText.text = UIManager.FixThai("สถิติสูงสุด: แรงก์ " + bestRank + "  •  " + bestScore + " คะแนน  •  เวลา " + GameManager.TimeText(bestTime));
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
        if (worldCat != null && catFrames != null && catFrames.Length > 0)
        {
            worldCat.sprite = catFrames[(int)(Time.time * 3.5f) % catFrames.Length];
            float hop = Mathf.Abs(Mathf.Sin(Time.time * 2.8f)) * 0.12f;
            worldCat.transform.position = catBasePos + new Vector3(0, hop, 0);
        }
        if (worldOwl != null && owlFrames != null && owlFrames.Length > 0)
        {
            worldOwl.sprite = owlFrames[(int)(Time.time * 1.8f) % owlFrames.Length];
        }
        if (worldSpirit != null && spiritFrames != null && spiritFrames.Length > 0)
        {
            worldSpirit.sprite = spiritFrames[(int)(Time.time * 5.5f) % spiritFrames.Length];
            worldSpirit.transform.position = spiritBasePos + new Vector3(Mathf.Sin(Time.time * 0.9f) * 0.45f, Mathf.Sin(Time.time * 3.2f) * 0.15f, 0);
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
