using TMPro;
using UnityEngine;
using UnityEngine.UI;

// แผงปรับระดับเสียงเพลง (BGM), เสียงเอฟเฟกต์ (SFX) และปุ่มปิดเสียง [M] ใช้ได้ทั้งหน้าเมนูและในเกม
public class AudioPanel : MonoBehaviour
{
    public GameObject panel;
    public Button toggleButton;
    public TMP_Text toggleButtonText;
    public Slider bgmSlider;
    public TMP_Text bgmValueText;
    public Slider sfxSlider;
    public TMP_Text sfxValueText;
    public Button muteButton;
    public TMP_Text muteButtonText;
    public Button closeButton;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
    }

    void Start()
    {
        if (toggleButton != null) toggleButton.onClick.AddListener(TogglePanel);
        if (closeButton != null) closeButton.onClick.AddListener(ClosePanel);
        if (muteButton != null) muteButton.onClick.AddListener(() => { SoundManager.ToggleMute(); Refresh(); });

        if (bgmSlider != null)
        {
            bgmSlider.minValue = 0f;
            bgmSlider.maxValue = 1f;
            bgmSlider.onValueChanged.AddListener(v => { SoundManager.SetBgmVolume(v); Refresh(); });
        }
        if (sfxSlider != null)
        {
            sfxSlider.minValue = 0f;
            sfxSlider.maxValue = 1f;
            sfxSlider.onValueChanged.AddListener(v => { SoundManager.SetSfxVolume(v); Refresh(); });
        }

        SoundManager.OnVolumeChanged += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        SoundManager.OnVolumeChanged -= Refresh;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            SoundManager.ToggleMute();
            Refresh();
        }
        if (panel != null && panel.activeSelf && Input.GetKeyDown(KeyCode.Escape))
        {
            ClosePanel();
        }
    }

    public bool IsOpen()
    {
        return panel != null && panel.activeSelf;
    }

    public void TogglePanel()
    {
        if (panel == null) return;
        panel.SetActive(!panel.activeSelf);
        Refresh();
    }

    public void ClosePanel()
    {
        if (panel != null) panel.SetActive(false);
    }

    public void Refresh()
    {
        float bgm = SoundManager.BgmVolume;
        float sfx = SoundManager.SfxVolume;
        bool muted = SoundManager.IsMuted;

        if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(bgm);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(sfx);
        if (bgmValueText != null) bgmValueText.text = Mathf.RoundToInt(bgm * 100) + "%";
        if (sfxValueText != null) sfxValueText.text = Mathf.RoundToInt(sfx * 100) + "%";
        if (muteButtonText != null) muteButtonText.text = UIManager.FixThai(muted ? "เปิดเสียง  [M]" : "ปิดเสียงทั้งหมด  [M]");
        if (toggleButtonText != null) toggleButtonText.text = UIManager.FixThai(muted ? "เสียง: ปิด" : "เสียง");
    }
}
