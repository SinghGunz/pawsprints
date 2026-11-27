using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public GameManager gm;

    [Header("HUD")]
    public TMP_Text stageText;
    public TMP_Text queueText;
    public TMP_Text clueText;
    public TMP_Text toastText;
    public TMP_Text timeText;
    public Image flashImage;     // จอแดงแว้บตอนตอบผิด
    public Image[] heartIcons;
    public Sprite heartFull;
    public Sprite heartEmpty;

    [Header("Pathfinding HUD")]
    public Button pathButton;
    public TMP_Text pathButtonText;
    public TMP_Text pathStatusText;

    [Header("Dialog")]
    public GameObject dialogPanel;
    public Image portraitImage;
    public Sprite owlPortrait;
    public Sprite boxPortrait;
    public TMP_Text nameText;
    public TMP_Text bodyText;
    public TMP_Text hintText;
    public Button[] choiceButtons;
    public TMP_Text[] choiceTexts;

    [Header("Game Over / Win")]
    public GameObject overlayPanel;
    public TMP_Text overlayTitle;
    public TMP_Text overlayText;
    public Button overlayButton;
    public TMP_Text overlayButtonText;
    public Button menuButton;

    Action onNext;
    Action onOverlayButton;
    bool isQuestion;
    int openFrame;
    int closeFrame;
    float toastTime;
    float typeStart;             // เวลาเริ่มพิมพ์ข้อความทีละตัว
    float flashAlpha;

    void Start()
    {
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            int index = i; // ต้อง copy ไว้ก่อน ไม่งั้นทุกปุ่มจะได้ค่า i ตัวสุดท้าย
            choiceButtons[i].onClick.AddListener(() => Choose(index));
        }
        overlayButton.onClick.AddListener(PressOverlayButton);
        menuButton.onClick.AddListener(GoToMenu);
        if (pathButton != null) pathButton.onClick.AddListener(() => gm.RequestPathfinding());
        dialogPanel.SetActive(false);
        overlayPanel.SetActive(false);
    }

    void Update()
    {
        if (toastText.text != "" && Time.time > toastTime) toastText.text = "";

        // จอแดงค่อยๆ จางหาย
        flashAlpha = Mathf.MoveTowards(flashAlpha, 0, Time.deltaTime * 1.5f);
        flashImage.color = new Color(flashImage.color.r, flashImage.color.g, flashImage.color.b, flashAlpha);

        // ข้อความในกล่องคุยค่อยๆ ขึ้นทีละตัว (75 ตัวต่อวินาที)
        bodyText.maxVisibleCharacters = (int)((Time.time - typeStart) * 75);

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            GoToMenu();
            return;
        }

        if (overlayPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) PressOverlayButton();
            return;
        }

        if (dialogPanel.activeSelf)
        {
            if (Time.frameCount == openFrame) return;

            if (isQuestion)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) Choose(0);
                if (Input.GetKeyDown(KeyCode.Alpha2)) Choose(1);
                if (Input.GetKeyDown(KeyCode.Alpha3)) Choose(2);
                if (Input.GetKeyDown(KeyCode.Alpha4)) Choose(3);
            }
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E))
            {
                // ถ้ายังพิมพ์ไม่จบ กดครั้งแรกให้ข้อความขึ้นครบก่อน
                if (bodyText.maxVisibleCharacters < bodyText.textInfo.characterCount) typeStart = -100;
                else PressContinue();
            }
            return;
        }

        // คีย์ลัดระหว่างเดินบนแมพ: P = เปิดนำทาง Pathfinding, Space = เดินตาม Stack
        if (Time.frameCount == closeFrame) return;
        if (Input.GetKeyDown(KeyCode.P)) gm.RequestPathfinding();
        if (Input.GetKeyDown(KeyCode.Space)) gm.StartAutoWalk();
    }

    public bool IsDialogOpen()
    {
        return dialogPanel.activeSelf || overlayPanel.activeSelf;
    }

    // วรรณยุกต์ที่อยู่บนสระบน (เช่น ที่, เริ่ม, เพื่อ) จะทับกับสระจนมองไม่เห็น
    // เลยใช้ tag <voffset> ของ TextMeshPro ยกวรรณยุกต์ขึ้นไปเอง
    public static string FixThai(string s)
    {
        string upperVowels = "ัิีึื็";
        string result = "";
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            bool isTone = c >= '่' && c <= '์';
            if (isTone && i > 0 && upperVowels.IndexOf(s[i - 1]) >= 0)
                result += "<voffset=0.3em>" + c + "</voffset>";
            else
                result += c;
        }
        return result;
    }

    public void SetHearts(int hp, int maxHp)
    {
        if (heartIcons == null) return;
        for (int i = 0; i < heartIcons.Length; i++)
        {
            heartIcons[i].gameObject.SetActive(i < maxHp);
            heartIcons[i].sprite = i < hp ? heartFull : heartEmpty;
        }
    }

    public void SetHud(string stage, string queueLine, string clueLine)
    {
        stageText.text = FixThai(stage);
        if (queueText != null) queueText.text = FixThai(queueLine);
        if (clueText != null) clueText.text = FixThai(clueLine);
    }

    public void SetPathUi(string buttonLabel, bool activeStyle, string statusLine)
    {
        if (pathButtonText != null) pathButtonText.text = FixThai(buttonLabel);
        if (pathButton != null)
        {
            Image img = pathButton.GetComponent<Image>();
            if (img != null) img.color = activeStyle ? new Color(0.95f, 0.62f, 0.3f) : new Color(0.55f, 0.5f, 0.45f);
        }
        if (pathStatusText != null) pathStatusText.text = FixThai(statusLine);
    }

    public void Toast(string msg)
    {
        toastText.text = FixThai(msg);
        toastTime = Time.time + 2.8f;
        toastText.GetComponent<UIPop>().Play();
    }

    public void SetTime(string time)
    {
        timeText.text = FixThai(time);
    }

    public void Flash(Color color)
    {
        flashImage.color = color;
        flashAlpha = 0.45f;
    }

    public void ShowQuestion(string speaker, string text, int[] choices)
    {
        OpenDialog(speaker, text);
        isQuestion = true;
        hintText.text = FixThai("กดเลข 1-4 หรือคลิกเพื่อตอบ");
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            choiceButtons[i].gameObject.SetActive(true);
            choiceTexts[i].text = "[" + (i + 1) + "]  " + choices[i];
        }
    }

    public void ShowMessage(string speaker, string text, Action next)
    {
        OpenDialog(speaker, text);
        isQuestion = false;
        onNext = next;
        hintText.text = FixThai("กด Enter / E เพื่อไปต่อ");
        foreach (Button b in choiceButtons) b.gameObject.SetActive(false);
    }

    void OpenDialog(string speaker, string text)
    {
        dialogPanel.SetActive(true);
        openFrame = Time.frameCount;
        if (portraitImage != null)
            portraitImage.sprite = (speaker.Contains("กล่อง") && boxPortrait != null) ? boxPortrait : owlPortrait;
        nameText.text = FixThai(speaker);
        bodyText.text = FixThai(text);
        bodyText.maxVisibleCharacters = 0;
        typeStart = Time.time;
    }

    public void Choose(int index)
    {
        if (!isQuestion) return;
        isQuestion = false;
        gm.Answer(index);
    }

    public void PressContinue()
    {
        dialogPanel.SetActive(false);
        closeFrame = Time.frameCount;
        Action next = onNext;
        onNext = null;
        if (next != null) next();
    }

    public void ShowOverlay(string title, string text, string button, Action onButton)
    {
        dialogPanel.SetActive(false);
        overlayPanel.SetActive(true);
        overlayTitle.text = FixThai(title);
        overlayText.text = FixThai(text);
        overlayButtonText.text = FixThai(button) + "  [Enter]";
        onOverlayButton = onButton;
    }

    public void GoToMenu()
    {
        Fader.LoadScene("Menu");
    }

    public void PressOverlayButton()
    {
        overlayPanel.SetActive(false);
        closeFrame = Time.frameCount;
        if (onOverlayButton != null) onOverlayButton();
    }
}
