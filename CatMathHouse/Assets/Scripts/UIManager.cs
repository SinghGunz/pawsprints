using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public GameManager gm;
    public AudioPanel audioPanel;

    [Header("HUD")]
    public TMP_Text stageText;
    public TMP_Text queueText;
    public TMP_Text clueText;
    public GameObject toastPanel;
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
    public Sprite catPortrait;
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

    void Awake()
    {
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            int index = i;
            choiceButtons[i].onClick.AddListener(() => Choose(index));
        }
        overlayButton.onClick.AddListener(PressOverlayButton);
        menuButton.onClick.AddListener(GoToMenu);
        if (pathButton != null) pathButton.onClick.AddListener(() => gm.RequestPathfinding());
        dialogPanel.SetActive(false);
        overlayPanel.SetActive(false);
        if (toastPanel != null) toastPanel.SetActive(false);
    }

    void Update()
    {
        if (toastText.text != "" && Time.time > toastTime)
        {
            toastText.text = "";
            if (toastPanel != null) toastPanel.SetActive(false);
        }

        flashAlpha = Mathf.MoveTowards(flashAlpha, 0, Time.deltaTime * 1.5f);
        flashImage.color = new Color(flashImage.color.r, flashImage.color.g, flashImage.color.b, flashAlpha);

        bodyText.maxVisibleCharacters = (int)((Time.time - typeStart) * 75);

        // ถ้าเปิดแผงปรับเสียงอยู่ ปล่อยให้ AudioPanel จัดการ Esc ก่อน
        if (audioPanel != null && audioPanel.IsOpen()) return;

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
                if (bodyText.maxVisibleCharacters < bodyText.textInfo.characterCount) typeStart = -100;
                else PressContinue();
            }
            return;
        }

        if (Time.frameCount == closeFrame) return;
        if (Input.GetKeyDown(KeyCode.P)) gm.RequestPathfinding();
        if (Input.GetKeyDown(KeyCode.Space)) gm.StartAutoWalk();
    }

    public bool IsDialogOpen()
    {
        bool audioOpen = audioPanel != null && audioPanel.IsOpen();
        return dialogPanel.activeSelf || overlayPanel.activeSelf || audioOpen;
    }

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
            if (img != null) img.color = activeStyle ? new Color(0.98f, 0.68f, 0.32f) : new Color(0.52f, 0.5f, 0.45f);
        }
        if (pathStatusText != null) pathStatusText.text = FixThai(statusLine);
    }

    public void Toast(string msg)
    {
        if (toastPanel != null) toastPanel.SetActive(true);
        toastText.text = FixThai(msg);
        toastTime = Time.time + 2.8f;
        GameObject popTarget = toastPanel != null ? toastPanel : toastText.gameObject;
        UIPop pop = popTarget.GetComponent<UIPop>();
        if (pop != null) pop.Play();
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
        {
            if (speaker.Contains("น้องส้ม") && catPortrait != null) portraitImage.sprite = catPortrait;
            else if (speaker.Contains("กล่อง") && boxPortrait != null) portraitImage.sprite = boxPortrait;
            else portraitImage.sprite = owlPortrait;
        }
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
