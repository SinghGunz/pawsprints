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
    public TMP_Text scoreText;
    public TMP_Text dashText;
    public GameObject controlsStrip;
    public GameObject toastPanel;
    public TMP_Text toastText;
    public TMP_Text timeText;
    public Image flashImage;     // จอแว้บตอนตอบผิดหรือโดนศัตรู
    public Image[] heartIcons;
    public Sprite heartFull;
    public Sprite heartEmpty;

    [Header("Pathfinding HUD")]
    public Button pathButton;
    public TMP_Text pathButtonText;
    public TMP_Text pathStatusText;
    public Sprite pathActiveSprite;
    public Sprite pathDisabledSprite;

    [Header("Dialog & Question Timer")]
    public GameObject dialogPanel;
    public Image portraitImage;
    public Sprite catPortrait;
    public Sprite owlPortrait;
    public Sprite boxPortrait;
    public TMP_Text nameText;
    public TMP_Text bodyText;
    public TMP_Text hintText;
    public GameObject timerBarRoot;
    public Image timerBarFill;
    public TMP_Text timerBarText;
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
        if (timerBarRoot != null) timerBarRoot.SetActive(false);
    }

    void Update()
    {
        if (controlsStrip != null)
        {
            bool showStrip = !dialogPanel.activeSelf && !overlayPanel.activeSelf && !IsAudioOpen();
            if (controlsStrip.activeSelf != showStrip) controlsStrip.SetActive(showStrip);
        }

        if (toastText.text != "" && Time.time > toastTime)
        {
            toastText.text = "";
            if (toastPanel != null) toastPanel.SetActive(false);
        }

        flashAlpha = Mathf.MoveTowards(flashAlpha, 0, Time.deltaTime * 1.6f);
        flashImage.color = new Color(flashImage.color.r, flashImage.color.g, flashImage.color.b, flashAlpha);

        bodyText.maxVisibleCharacters = (int)((Time.time - typeStart) * 125);

        // ถ้าเปิดแผงปรับเสียงอยู่ ปล่อยให้ AudioPanel จัดการ Esc ก่อน
        if (IsAudioOpen()) return;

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

    public bool IsAudioOpen()
    {
        return audioPanel != null && audioPanel.IsOpen();
    }

    public bool IsQuestionActive()
    {
        return dialogPanel.activeSelf && isQuestion;
    }

    public bool IsDialogOpen()
    {
        return dialogPanel.activeSelf || overlayPanel.activeSelf || IsAudioOpen();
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

    public void SetScore(int score, int combo)
    {
        if (scoreText == null) return;
        string txt = score.ToString();
        if (combo >= 2) txt += " <color=#9EFFA4>x" + combo + "</color>";
        scoreText.text = FixThai(txt);
    }

    public void SetDashStatus(bool ready, float cooldownLeft)
    {
        if (dashText == null) return;
        if (ready)
        {
            dashText.text = FixThai("พุ่ง [Shift]: พร้อม!");
            dashText.color = new Color(0.62f, 1f, 0.72f);
        }
        else
        {
            dashText.text = FixThai("พุ่ง: " + cooldownLeft.ToString("0.0") + "วิ");
            dashText.color = new Color(0.78f, 0.72f, 0.9f);
        }
    }

    public void SetHud(string stage, string queueLine, string clueLine)
    {
        stageText.text = FixThai(stage);
        if (queueText != null) queueText.text = FixThai(queueLine);
        if (clueText != null)
        {
            // ตัดคำว่า "คำใบ้: " ออกเมื่อมีป้ายหัวข้อ "ปริศนาคำใบ้" อยู่บนกรอบไม้แล้ว
            string cleanClue = clueLine.StartsWith("คำใบ้: ") ? clueLine.Substring("คำใบ้: ".Length) : clueLine;
            clueText.text = FixThai(cleanClue);
        }
    }

    public void SetPathUi(string buttonLabel, bool activeStyle, string statusLine)
    {
        if (pathButtonText != null)
        {
            pathButtonText.text = FixThai(buttonLabel);
            pathButtonText.color = activeStyle ? new Color(0.98f, 0.99f, 0.96f) : new Color(0.72f, 0.68f, 0.82f);
        }
        if (pathButton != null)
        {
            Image img = pathButton.GetComponent<Image>();
            if (img != null)
            {
                if (pathActiveSprite != null && pathDisabledSprite != null)
                {
                    img.sprite = activeStyle ? pathActiveSprite : pathDisabledSprite;
                    img.color = Color.white;
                }
                else
                {
                    img.color = activeStyle ? new Color(0.24f, 0.62f, 0.5f) : new Color(0.32f, 0.28f, 0.44f);
                }
            }
        }
        if (pathStatusText != null) pathStatusText.text = FixThai(statusLine);
    }

    public void Toast(string msg)
    {
        if (toastPanel != null) toastPanel.SetActive(true);
        toastText.text = FixThai(msg);
        toastTime = Time.time + 3.0f;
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
        flashAlpha = 0.42f;
    }

    public void ShowQuestion(string speaker, string text, int[] choices, float maxSeconds)
    {
        OpenDialog(speaker, text);
        isQuestion = true;
        if (timerBarRoot != null) timerBarRoot.SetActive(true);
        SetQuestionTimer(maxSeconds, maxSeconds);
        hintText.text = FixThai("กดเลข 1-4 หรือคลิกเพื่อตอบให้ทันเวลา!");
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            choiceButtons[i].gameObject.SetActive(true);
            choiceTexts[i].text = "[" + (i + 1) + "]  " + choices[i];
        }
    }

    public void SetQuestionTimer(float timeLeft, float maxSeconds)
    {
        if (timerBarFill == null || timerBarText == null) return;
        float ratio = maxSeconds > 0 ? Mathf.Clamp01(timeLeft / maxSeconds) : 0f;
        timerBarFill.rectTransform.anchorMax = new Vector2(ratio, 1f);

        if (ratio > 0.5f) timerBarFill.color = new Color(0.98f, 0.78f, 0.32f);
        else if (ratio > 0.28f) timerBarFill.color = new Color(1f, 0.52f, 0.24f);
        else timerBarFill.color = new Color(0.98f, 0.26f, 0.34f);

        timerBarText.text = FixThai("เวลา " + Mathf.CeilToInt(Mathf.Max(0f, timeLeft)) + " วิ");
    }

    public void CancelQuestion()
    {
        isQuestion = false;
        if (timerBarRoot != null) timerBarRoot.SetActive(false);
    }

    public void ShowMessage(string speaker, string text, Action next)
    {
        OpenDialog(speaker, text);
        isQuestion = false;
        onNext = next;
        if (timerBarRoot != null) timerBarRoot.SetActive(false);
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
        if (timerBarRoot != null) timerBarRoot.SetActive(false);
        gm.Answer(index);
    }

    public void PressContinue()
    {
        dialogPanel.SetActive(false);
        if (timerBarRoot != null) timerBarRoot.SetActive(false);
        closeFrame = Time.frameCount;
        Action next = onNext;
        onNext = null;
        if (next != null) next();
    }

    public void ShowOverlay(string title, string text, string button, Action onButton)
    {
        dialogPanel.SetActive(false);
        if (toastPanel != null) toastPanel.SetActive(false);
        if (timerBarRoot != null) timerBarRoot.SetActive(false);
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
