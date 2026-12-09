using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum GameMode { Campaign, FreeShoot }
public enum GameState { MainMenu, Playing, Paused, LevelResult }

[System.Serializable]
public class PoolLevelConfig
{
    public string levelTitle;
    [TextArea] public string tipText;
    public int ballsAllowed;
    public int targetGoals;
    public float minX;
    public float maxX;
    public float minZ;
    public float maxZ;
    public Vector3 playerSpawn;
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Scene References (Auto-Found if Empty)")]
    public FirstPersonController playerController;
    public WabobaThrower thrower;
    public GameUIBuilder uiBuilder;
    public BallFollowCamera ballFollowCamera;

    [Header("8-Level Campaign Definitions")]
    public List<PoolLevelConfig> campaignLevels = new List<PoolLevelConfig>();

    [Header("Audio Clips (Assign from Assets/Audio)")]
    [Range(0.1f, 1.0f)] public float splashVolume = 0.55f;
    public AudioClip skipSplashClip;
    public AudioClip plungeSplashClip;
    public AudioClip goalClip;
    public AudioClip failClip;
    private AudioSource sfxSource;

    public GameMode CurrentMode { get; private set; } = GameMode.Campaign;
    public GameState CurrentState { get; private set; } = GameState.MainMenu;
    public int CurrentLevelIndex { get; private set; } = 0;

    public int BestFreeShootGoals
    {
        get => PlayerPrefs.GetInt("Pref_FreeShootBest", 0);
        private set
        {
            if (value > BestFreeShootGoals)
            {
                PlayerPrefs.SetInt("Pref_FreeShootBest", value);
                PlayerPrefs.Save();
            }
        }
    }

    private int ballsRemaining;
    private int ballsResolvedInLevel;
    private int goalsInLevel;
    private int totalCampaignGoals;

    private int freeShotsTaken;
    private int freeGoalsScored;

    private GameObject zoneBoundaryRoot;
    private Transform ropeNorth, ropeSouth, ropeWest, ropeEast;

    private void Reset()
    {
        InitializeDefaultLevels();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        bool hasValidLevels = campaignLevels != null
            && campaignLevels.Count > 0
            && campaignLevels[0] != null
            && campaignLevels[0].ballsAllowed > 0;

        if (!hasValidLevels)
            InitializeDefaultLevels();

        BuildZoneBoundaryVisuals();
    }

    private void Start()
    {
        if (playerController == null) playerController = FindAnyObjectByType<FirstPersonController>();
        if (thrower == null) thrower = FindAnyObjectByType<WabobaThrower>();
        if (uiBuilder == null) uiBuilder = FindAnyObjectByType<GameUIBuilder>();
        if (ballFollowCamera == null) ballFollowCamera = FindAnyObjectByType<BallFollowCamera>();

        if (uiBuilder != null)
            uiBuilder.InitializeUI(this);

        ShowMainMenu();
    }

    private void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame)
        {
            if (CurrentState == GameState.Playing)
                PauseGame();
            else if (CurrentState == GameState.Paused)
                ResumeGame();
        }
    }

    [ContextMenu("Reset Default 8 Campaign Levels")]
    public void InitializeDefaultLevels()
    {
        campaignLevels = new List<PoolLevelConfig>
        {
            new PoolLevelConfig
            {
                levelTitle = "LEVEL 1: CENTER LANE WARM-UP",
                tipText = "Aim low at 75-90% charge so the ball skips across the water into the net.",
                ballsAllowed = 5,
                targetGoals = 2,
                minX = -3.2f, maxX = 3.2f,
                minZ = 24.0f, maxZ = 30.0f,
                playerSpawn = new Vector3(0f, 0.55f, 27.0f)
            },
            new PoolLevelConfig
            {
                levelTitle = "LEVEL 2: LEFT LANE ANGLE",
                tipText = "Restricted to the left lanes. Angle your skip or press E for right curve.",
                ballsAllowed = 5,
                targetGoals = 2,
                minX = -9.5f, maxX = -3.2f,
                minZ = 22.0f, maxZ = 28.0f,
                playerSpawn = new Vector3(-6.3f, 0.55f, 25.0f)
            },
            new PoolLevelConfig
            {
                levelTitle = "LEVEL 3: RIGHT LANE CURVE",
                tipText = "Restricted to the right lanes. Press Q for left curve spin into the goal.",
                ballsAllowed = 5,
                targetGoals = 3,
                minX = 3.2f, maxX = 9.5f,
                minZ = 21.0f, maxZ = 27.0f,
                playerSpawn = new Vector3(6.3f, 0.55f, 24.0f)
            },
            new PoolLevelConfig
            {
                levelTitle = "LEVEL 4: MID-POOL CROSSOVER",
                tipText = "Wide mid-pool zone! Use Spacebar water-lunge + curve spin to beat the angle.",
                ballsAllowed = 6,
                targetGoals = 3,
                minX = -7.5f, maxX = 7.5f,
                minZ = 16.0f, maxZ = 22.0f,
                playerSpawn = new Vector3(0f, 0.55f, 19.0f)
            },
            new PoolLevelConfig
            {
                levelTitle = "LEVEL 5: DEEP POOL LONG-SKIP",
                tipText = "Deep pool zone! Use 90-100% power for multi-skip momentum onto the deck.",
                ballsAllowed = 6,
                targetGoals = 3,
                minX = -4.5f, maxX = 4.5f,
                minZ = 10.5f, maxZ = 16.0f,
                playerSpawn = new Vector3(0f, 0.55f, 13.0f)
            },
            new PoolLevelConfig
            {
                levelTitle = "LEVEL 6: DEEP LEFT CORNER",
                tipText = "Far-left deep box! Combine 95% charge with Right Curve [E] to bend into the net.",
                ballsAllowed = 6,
                targetGoals = 4,
                minX = -10.5f, maxX = -4.5f,
                minZ = 9.5f, maxZ = 15.0f,
                playerSpawn = new Vector3(-7.5f, 0.55f, 12.0f)
            },
            new PoolLevelConfig
            {
                levelTitle = "LEVEL 7: DEEP RIGHT CORNER",
                tipText = "Far-right deep box! Combine 95% charge with Left Curve [Q] to bend into the net.",
                ballsAllowed = 6,
                targetGoals = 4,
                minX = 4.5f, maxX = 10.5f,
                minZ = 9.5f, maxZ = 15.0f,
                playerSpawn = new Vector3(7.5f, 0.55f, 12.0f)
            },
            new PoolLevelConfig
            {
                levelTitle = "LEVEL 8: CHAMPIONSHIP FINALE",
                tipText = "Full-distance finale! Land 5 multi-skip goals from the far end of the pool.",
                ballsAllowed = 8,
                targetGoals = 5,
                minX = -11.0f, maxX = 11.0f,
                minZ = 3.5f, maxZ = 9.5f,
                playerSpawn = new Vector3(0f, 0.55f, 6.5f)
            }
        };
    }

    public void StartCampaign(int startLevelIndex = 0)
    {
        CurrentMode = GameMode.Campaign;
        totalCampaignGoals = 0;
        LoadCampaignLevel(Mathf.Clamp(startLevelIndex, 0, campaignLevels.Count - 1));
    }

    public void LoadCampaignLevel(int index)
    {
        ClearActiveBalls();
        CurrentMode = GameMode.Campaign;
        CurrentLevelIndex = Mathf.Clamp(index, 0, campaignLevels.Count - 1);
        PoolLevelConfig cfg = campaignLevels[CurrentLevelIndex];

        ballsRemaining = cfg.ballsAllowed;
        ballsResolvedInLevel = 0;
        goalsInLevel = 0;

        if (playerController != null)
            playerController.SetPlayableZone(cfg.minX, cfg.maxX, cfg.minZ, cfg.maxZ, cfg.playerSpawn);

        UpdateZoneBoundaryVisuals(cfg.minX, cfg.maxX, cfg.minZ, cfg.maxZ, new Color(0.84f, 0.96f, 0.35f));
        EnterPlayingState();
        RefreshHUD();

        if (uiBuilder != null)
            uiBuilder.ShowCallout($"{cfg.levelTitle} — Score {cfg.targetGoals}/{cfg.ballsAllowed}!", Color.white, 2.6f);
    }

    public void StartFreeShootMode()
    {
        ClearActiveBalls();
        CurrentMode = GameMode.FreeShoot;
        freeShotsTaken = 0;
        freeGoalsScored = 0;

        const float fMinX = -11.8f, fMaxX = 11.8f, fMinZ = 1.5f, fMaxZ = 48.0f;
        if (playerController != null)
            playerController.SetPlayableZone(fMinX, fMaxX, fMinZ, fMaxZ, new Vector3(0f, 0.55f, 22.0f));

        UpdateZoneBoundaryVisuals(fMinX, fMaxX, fMinZ, fMaxZ, new Color(0.28f, 0.85f, 0.96f));
        EnterPlayingState();
        RefreshHUD();

        if (uiBuilder != null)
            uiBuilder.ShowCallout("FREE SHOOT MODE — Swim anywhere & skip balls into the net!", Color.cyan, 2.8f);
    }

    public void RestartCurrentSession()
    {
        if (CurrentMode == GameMode.Campaign)
            LoadCampaignLevel(CurrentLevelIndex);
        else
            StartFreeShootMode();
    }

    public void NextCampaignLevel()
    {
        if (CurrentLevelIndex + 1 < campaignLevels.Count)
            LoadCampaignLevel(CurrentLevelIndex + 1);
        else
            StartCampaign(0);
    }

    private void EnterPlayingState()
    {
        CurrentState = GameState.Playing;
        Time.timeScale = 1f;
        if (playerController != null)
        {
            playerController.lookEnabled = true;
            playerController.LockCursor(true);
        }
        if (thrower != null)
        {
            thrower.throwingEnabled = true;
            UpdateSpinModeUI(thrower.spinMode);
        }
        if (uiBuilder != null)
            uiBuilder.SetActivePanel(GameUIBuilder.UIPanel.HUD);
        if (ballFollowCamera != null)
            ballFollowCamera.ReturnToFirstPersonImmediate();
    }

    public void PauseGame()
    {
        CurrentState = GameState.Paused;
        Time.timeScale = 0f;
        if (playerController != null)
        {
            playerController.lookEnabled = false;
            playerController.LockCursor(false);
        }
        if (thrower != null)
        {
            thrower.throwingEnabled = false;
            thrower.ResetChargeVisuals();
        }
        if (uiBuilder != null)
            uiBuilder.SetActivePanel(GameUIBuilder.UIPanel.Pause);
        if (ballFollowCamera != null)
            ballFollowCamera.ReturnToFirstPersonImmediate();
    }

    public void ResumeGame()
    {
        EnterPlayingState();
    }

    public void ShowMainMenu()
    {
        ClearActiveBalls();
        CurrentState = GameState.MainMenu;
        Time.timeScale = 1f;
        if (playerController != null)
        {
            playerController.lookEnabled = false;
            playerController.LockCursor(false);
        }
        if (thrower != null)
        {
            thrower.throwingEnabled = false;
            thrower.ResetChargeVisuals();
        }
        if (uiBuilder != null)
            uiBuilder.SetActivePanel(GameUIBuilder.UIPanel.MainMenu);
        if (ballFollowCamera != null)
            ballFollowCamera.ReturnToFirstPersonImmediate();
    }

    public bool CanThrowBall()
    {
        if (CurrentState != GameState.Playing) return false;
        if (CurrentMode == GameMode.FreeShoot) return true;
        return ballsRemaining > 0;
    }

    public void OnBallLaunched(GameObject ballObj)
    {
        if (CurrentMode == GameMode.Campaign)
            ballsRemaining = Mathf.Max(0, ballsRemaining - 1);
        else
            freeShotsTaken++;

        if (ballFollowCamera != null && ballObj != null)
            ballFollowCamera.StartFollowing(ballObj.transform);

        RefreshHUD();
    }

    public void OnBallResolved(bool scored, int skips, string message)
    {
        if (ballFollowCamera != null)
            ballFollowCamera.OnBallFinished(scored ? 0.95f : 0.60f);

        if (scored)
        {
            if (sfxSource != null && goalClip != null)
                sfxSource.PlayOneShot(goalClip);

            if (CurrentMode == GameMode.Campaign)
            {
                goalsInLevel++;
                totalCampaignGoals++;
            }
            else
            {
                freeGoalsScored++;
                if (freeGoalsScored > BestFreeShootGoals)
                    BestFreeShootGoals = freeGoalsScored;
            }

            if (uiBuilder != null)
                uiBuilder.ShowCallout(message, new Color(0.45f, 1f, 0.55f), 2.2f);
        }
        else
        {
            if (sfxSource != null && failClip != null)
                sfxSource.PlayOneShot(failClip, 0.65f);

            if (uiBuilder != null)
                uiBuilder.ShowCallout(message, new Color(1f, 0.52f, 0.42f), 1.9f);
        }

        RefreshHUD();

        if (CurrentMode == GameMode.Campaign && CurrentState == GameState.Playing)
        {
            ballsResolvedInLevel++;
            PoolLevelConfig cfg = campaignLevels[CurrentLevelIndex];

            if (ballsResolvedInLevel >= cfg.ballsAllowed)
                EvaluateCampaignLevelEnd(cfg);
        }
    }

    private void EvaluateCampaignLevelEnd(PoolLevelConfig cfg)
    {
        CurrentState = GameState.LevelResult;
        if (playerController != null)
        {
            playerController.lookEnabled = false;
            playerController.LockCursor(false);
        }
        if (thrower != null)
        {
            thrower.throwingEnabled = false;
            thrower.ResetChargeVisuals();
        }

        bool passed = goalsInLevel >= cfg.targetGoals;
        if (passed)
        {
            int highestCleared = Mathf.Max(PlayerPrefs.GetInt("Pref_HighestLevelCleared", 0), CurrentLevelIndex + 1);
            PlayerPrefs.SetInt("Pref_HighestLevelCleared", highestCleared);
            PlayerPrefs.Save();
        }

        bool isFinalLevel = CurrentLevelIndex >= campaignLevels.Count - 1;

        if (uiBuilder != null)
            uiBuilder.ShowLevelResult(passed, isFinalLevel, cfg.levelTitle, goalsInLevel, cfg.targetGoals, cfg.ballsAllowed, totalCampaignGoals, campaignLevels.Count);
    }

    public void UpdateSpinModeUI(ThrowSpinMode mode)
    {
        if (uiBuilder != null)
            uiBuilder.UpdateSpinDisplay(mode);
    }

    private void RefreshHUD()
    {
        if (uiBuilder == null) return;

        if (CurrentMode == GameMode.Campaign)
        {
            PoolLevelConfig cfg = campaignLevels[CurrentLevelIndex];
            uiBuilder.UpdateCampaignHUD(
                cfg.levelTitle,
                cfg.tipText,
                goalsInLevel,
                cfg.targetGoals,
                ballsRemaining,
                cfg.ballsAllowed
            );
        }
        else
        {
            uiBuilder.UpdateFreeShootHUD(freeGoalsScored, freeShotsTaken, BestFreeShootGoals);
        }
    }

    private void ClearActiveBalls()
    {
        WabobaBall[] activeBalls = FindObjectsByType<WabobaBall>(FindObjectsInactive.Exclude);
        for (int i = 0; i < activeBalls.Length; i++)
            Destroy(activeBalls[i].gameObject);
    }

    private void BuildZoneBoundaryVisuals()
    {
        zoneBoundaryRoot = new GameObject("ActivePlayZoneRopes");
        zoneBoundaryRoot.transform.SetParent(transform, false);

        Material ropeMat = new Material(Shader.Find("Standard"));
        ropeMat.color = new Color(0.84f, 0.96f, 0.35f);
        ropeMat.SetFloat("_Glossiness", 0.3f);

        ropeNorth = CreateRopeBar("Zone_North", ropeMat);
        ropeSouth = CreateRopeBar("Zone_South", ropeMat);
        ropeWest = CreateRopeBar("Zone_West", ropeMat);
        ropeEast = CreateRopeBar("Zone_East", ropeMat);
    }

    private Transform CreateRopeBar(string barName, Material mat)
    {
        GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bar.name = barName;
        bar.transform.SetParent(zoneBoundaryRoot.transform, false);
        bar.GetComponent<MeshRenderer>().sharedMaterial = mat;
        Destroy(bar.GetComponent<Collider>());
        return bar.transform;
    }

    private void UpdateZoneBoundaryVisuals(float xMin, float xMax, float zMin, float zMax, Color ropeColor)
    {
        if (zoneBoundaryRoot == null) return;

        float width = xMax - xMin;
        float depth = zMax - zMin;
        float midX = (xMin + xMax) * 0.5f;
        float midZ = (zMin + zMax) * 0.5f;
        const float y = 0.025f;
        const float thickness = 0.07f;

        ropeNorth.position = new Vector3(midX, y, zMax);
        ropeNorth.localScale = new Vector3(width + thickness, thickness, thickness);

        ropeSouth.position = new Vector3(midX, y, zMin);
        ropeSouth.localScale = new Vector3(width + thickness, thickness, thickness);

        ropeWest.position = new Vector3(xMin, y, midZ);
        ropeWest.localScale = new Vector3(thickness, thickness, depth + thickness);

        ropeEast.position = new Vector3(xMax, y, midZ);
        ropeEast.localScale = new Vector3(thickness, thickness, depth + thickness);

        ropeNorth.GetComponent<MeshRenderer>().sharedMaterial.color = ropeColor;
    }

    public void PlaySkipSfx(int skipIndex)
    {
        if (sfxSource == null || skipSplashClip == null) return;
        float basePitch = Mathf.Clamp(0.96f + (skipIndex - 1) * 0.06f, 0.96f, 1.25f);
        sfxSource.pitch = basePitch * Random.Range(0.95f, 1.05f);
        sfxSource.PlayOneShot(skipSplashClip, splashVolume * 0.85f);
    }

    public void PlayPlungeSfx()
    {
        if (sfxSource == null || plungeSplashClip == null) return;
        sfxSource.pitch = Random.Range(0.93f, 1.04f);
        sfxSource.PlayOneShot(plungeSplashClip, splashVolume);
    }
}