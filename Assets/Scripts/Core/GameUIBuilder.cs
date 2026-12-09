using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameUIBuilder : MonoBehaviour
{
    public enum UIPanel { MainMenu, HUD, Pause, Settings, LevelResult, ExitConfirm }

    [Header("Scene Canvas & Panels")]
    public GameObject gameCanvas;
    public GameObject panelMainMenu;
    public GameObject panelHUD;
    public GameObject panelPause;
    public GameObject panelSettings;
    public GameObject panelResult;
    public GameObject panelExitConfirm;

    [Header("HUD Elements")]
    public TextMeshProUGUI hudLevelTitle;
    public TextMeshProUGUI hudTipText;
    public TextMeshProUGUI hudScoreText;
    public TextMeshProUGUI hudBallsText;
    public TextMeshProUGUI hudSpinText;
    public TextMeshProUGUI hudCalloutText;
    public Image chargeFillImage;

    [Header("Result Screen Elements")]
    public TextMeshProUGUI resultHeaderText;
    public TextMeshProUGUI resultBodyText;
    public Button resultNextButton;
    public TextMeshProUGUI resultNextButtonLabel;
    public Button btnRetryLevel;
    public Button btnResultMenu;

    [Header("Main Menu & Pause Buttons")]
    public Button btnStartCampaign;
    public Button btnFreeShoot;
    public Button[] btnLevelSelect = new Button[5];
    public Button btnMainSettings;
    public Button btnMainExit;
    public Button btnResume;
    public Button btnRestart;
    public Button btnPauseSettings;
    public Button btnPauseMainMenu;
    public Button btnPauseExit;
    public Button btnConfirmYes;
    public Button btnConfirmNo;

    [Header("Settings Controls")]
    public TextMeshProUGUI labelSensitivity;
    public Slider sliderSensitivity;
    public TextMeshProUGUI labelVolume;
    public Slider sliderVolume;
    public TextMeshProUGUI labelFOV;
    public Slider sliderFOV;
    public Button btnSettingsBack;

    private GameManager gm;
    private UIPanel panelBeforeSubmenu = UIPanel.MainMenu;
    private float calloutTimer;

    private readonly Color colMintAccent = new Color(0.28f, 0.78f, 0.60f, 1f);
    private readonly Color colLimeAccent = new Color(0.82f, 0.96f, 0.38f, 1f);
    private readonly Color colCoralAccent = new Color(0.92f, 0.32f, 0.25f, 1f);

    public void InitializeUI(GameManager manager)
    {
        gm = manager;

        if (chargeFillImage != null && chargeFillImage.sprite == null)
        {
            Texture2D tex = new Texture2D(2, 2);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            chargeFillImage.sprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        }

        if (gm.thrower != null)
            gm.thrower.chargeFillBar = chargeFillImage;

        LoadSavedSettings();
        WireInteractiveControls();
    }

    private void Update()
    {
        if (calloutTimer > 0f)
        {
            calloutTimer -= Time.unscaledDeltaTime;
            if (calloutTimer <= 0f && hudCalloutText != null)
                hudCalloutText.gameObject.SetActive(false);
        }
    }

    private void LoadSavedSettings()
    {
        float savedSens = PlayerPrefs.GetFloat("Pref_Sensitivity", gm.playerController != null ? gm.playerController.mouseSensitivity : 0.14f);
        float savedVol = PlayerPrefs.GetFloat("Pref_Volume", 1.0f);
        float savedFov = PlayerPrefs.GetFloat("Pref_FOV", Camera.main != null ? Camera.main.fieldOfView : 65f);

        if (gm.playerController != null)
            gm.playerController.mouseSensitivity = savedSens;

        AudioListener.volume = savedVol;

        if (Camera.main != null)
            Camera.main.fieldOfView = savedFov;
    }

    private void WireInteractiveControls()
    {
        BindButton(btnStartCampaign, () => gm.StartCampaign(0));
        BindButton(btnFreeShoot, () => gm.StartFreeShootMode());

        if (btnLevelSelect != null)
        {
            for (int i = 0; i < btnLevelSelect.Length; i++)
            {
                int lvlIdx = i;
                BindButton(btnLevelSelect[i], () => gm.StartCampaign(lvlIdx));
            }
        }

        BindButton(btnMainSettings, () => OpenSubmenu(UIPanel.Settings, UIPanel.MainMenu));
        BindButton(btnMainExit, () => OpenSubmenu(UIPanel.ExitConfirm, UIPanel.MainMenu));

        BindButton(btnResume, () => gm.ResumeGame());
        BindButton(btnRestart, () => gm.RestartCurrentSession());
        BindButton(btnPauseSettings, () => OpenSubmenu(UIPanel.Settings, UIPanel.Pause));
        BindButton(btnPauseMainMenu, () => gm.ShowMainMenu());
        BindButton(btnPauseExit, () => OpenSubmenu(UIPanel.ExitConfirm, UIPanel.Pause));

        BindButton(resultNextButton, () => gm.NextCampaignLevel());
        BindButton(btnRetryLevel, () => gm.RestartCurrentSession());
        BindButton(btnResultMenu, () => gm.ShowMainMenu());

        BindButton(btnConfirmYes, QuitApplication);
        BindButton(btnConfirmNo, () => SetActivePanel(panelBeforeSubmenu));

        if (sliderSensitivity != null)
        {
            float initSens = gm.playerController != null ? gm.playerController.mouseSensitivity : 0.14f;
            sliderSensitivity.SetValueWithoutNotify(initSens);
            if (labelSensitivity != null) labelSensitivity.text = $"Mouse Sensitivity: {initSens:F2}";
            sliderSensitivity.onValueChanged.RemoveAllListeners();
            sliderSensitivity.onValueChanged.AddListener(val =>
            {
                if (labelSensitivity != null) labelSensitivity.text = $"Mouse Sensitivity: {val:F2}";
                if (gm.playerController != null) gm.playerController.mouseSensitivity = val;
                PlayerPrefs.SetFloat("Pref_Sensitivity", val);
                PlayerPrefs.Save();
            });
        }

        if (sliderVolume != null)
        {
            sliderVolume.SetValueWithoutNotify(AudioListener.volume);
            if (labelVolume != null) labelVolume.text = $"Master Volume: {AudioListener.volume:F2}";
            sliderVolume.onValueChanged.RemoveAllListeners();
            sliderVolume.onValueChanged.AddListener(val =>
            {
                if (labelVolume != null) labelVolume.text = $"Master Volume: {val:F2}";
                AudioListener.volume = val;
                PlayerPrefs.SetFloat("Pref_Volume", val);
                PlayerPrefs.Save();
            });
        }

        if (sliderFOV != null)
        {
            float initFov = Camera.main != null ? Camera.main.fieldOfView : 65f;
            sliderFOV.SetValueWithoutNotify(initFov);
            if (labelFOV != null) labelFOV.text = $"Camera FOV: {initFov:F0}";
            sliderFOV.onValueChanged.RemoveAllListeners();
            sliderFOV.onValueChanged.AddListener(val =>
            {
                if (labelFOV != null) labelFOV.text = $"Camera FOV: {val:F0}";
                if (Camera.main != null) Camera.main.fieldOfView = val;
                PlayerPrefs.SetFloat("Pref_FOV", val);
                PlayerPrefs.Save();
            });
        }

        BindButton(btnSettingsBack, () => SetActivePanel(panelBeforeSubmenu));
    }

    private void BindButton(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
    }

    public void SetActivePanel(UIPanel target)
    {
        if (panelMainMenu != null) panelMainMenu.SetActive(target == UIPanel.MainMenu);
        if (panelHUD != null) panelHUD.SetActive(target == UIPanel.HUD);
        if (panelPause != null) panelPause.SetActive(target == UIPanel.Pause);
        if (panelSettings != null) panelSettings.SetActive(target == UIPanel.Settings);
        if (panelResult != null) panelResult.SetActive(target == UIPanel.LevelResult);
        if (panelExitConfirm != null) panelExitConfirm.SetActive(target == UIPanel.ExitConfirm);
    }

    private void OpenSubmenu(UIPanel submenu, UIPanel returnTo)
    {
        panelBeforeSubmenu = returnTo;
        SetActivePanel(submenu);
    }

    public void UpdateCampaignHUD(string title, string tip, int goals, int targetGoals, int ballsLeft, int ballsTotal)
    {
        if (hudLevelTitle != null) hudLevelTitle.text = title;
        if (hudTipText != null) hudTipText.text = tip;
        if (hudScoreText != null) hudScoreText.text = $"GOALS: {goals} / {targetGoals}";

        if (hudBallsText != null)
        {
            string pips = "";
            for (int i = 0; i < ballsTotal; i++)
                pips += (i < ballsLeft) ? "● " : "○ ";
            hudBallsText.text = $"BALLS: {ballsLeft}/{ballsTotal}\n<size=22>{pips.Trim()}</size>";
        }
    }

    public void UpdateFreeShootHUD(int goals, int shots, int bestGoals)
    {
        if (hudLevelTitle != null) hudLevelTitle.text = "FREE SHOOT MODE (FULL POOL)";
        if (hudTipText != null) hudTipText.text = "Swim anywhere in the pool! Balls must skip on water before scoring.";
        float pct = shots > 0 ? (goals * 100f / shots) : 0f;
        if (hudScoreText != null) hudScoreText.text = $"GOALS: {goals} (BEST: {bestGoals})  |  SHOTS: {shots} ({pct:F0}%)";
        if (hudBallsText != null) hudBallsText.text = "BALLS: ∞ UNLIMITED\n<size=15>[ESC] Pause / Menu</size>";
    }

    public void UpdateSpinDisplay(ThrowSpinMode mode)
    {
        if (hudSpinText == null) return;
        string activeLabel = mode switch
        {
            ThrowSpinMode.LeftCurve => "<color=#D1F561>LEFT CURVE</color>",
            ThrowSpinMode.RightCurve => "<color=#D1F561>RIGHT CURVE</color>",
            _ => "<color=#47C799>BACKSPIN</color>"
        };
        hudSpinText.text = $"SPIN: {activeLabel}   <size=14>[Q] Left  |  [R/RMB] Back  |  [E] Right</size>";
    }

    public void ShowCallout(string message, Color color, float duration)
    {
        if (hudCalloutText == null) return;
        hudCalloutText.text = message;
        hudCalloutText.color = color;
        hudCalloutText.gameObject.SetActive(true);
        calloutTimer = duration;
    }

    public void ShowLevelResult(bool passed, bool isFinalLevel, string levelTitle, int goals, int target, int ballsTotal, int totalCampaignGoals, int totalLevels)
    {
        SetActivePanel(UIPanel.LevelResult);

        if (passed && isFinalLevel)
        {
            resultHeaderText.text = "CHAMPIONSHIP COMPLETE!";
            resultHeaderText.color = colLimeAccent;
            resultBodyText.text = $"You cleared all {totalLevels} pool challenges!\n\n{levelTitle}: {goals}/{ballsTotal} Goals\nTotal Campaign Goals: {totalCampaignGoals}";
            resultNextButtonLabel.text = "PLAY CAMPAIGN AGAIN";
            resultNextButton.gameObject.SetActive(true);
        }
        else if (passed)
        {
            resultHeaderText.text = "LEVEL CLEARED!";
            resultHeaderText.color = colMintAccent;
            resultBodyText.text = $"{levelTitle}\n\nGoals Scored: {goals} / {ballsTotal}  (Target: {target})\nTotal Campaign Goals: {totalCampaignGoals}";
            resultNextButtonLabel.text = "NEXT LEVEL";
            resultNextButton.gameObject.SetActive(true);
        }
        else
        {
            resultHeaderText.text = "TARGET NOT MET";
            resultHeaderText.color = colCoralAccent;
            resultBodyText.text = $"{levelTitle}\n\nGoals Scored: {goals} / {ballsTotal}  (Needed: {target})\nRemember: Balls must skip on the water first!";
            resultNextButton.gameObject.SetActive(false);
        }
    }

    private void QuitApplication()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}