using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public enum ThrowSpinMode { Backspin, LeftCurve, RightCurve }

public class WabobaThrower : MonoBehaviour
{
    [Header("References")]
    public GameObject wabobaPrefab;
    public Camera playerCamera;
    public LineRenderer aimLine;
    public Image chargeFillBar;

    [Header("Throw Power & Angles")]
    public float minThrowSpeed = 8f;
    public float maxThrowSpeed = 38f;
    public float chargeDuration = 0.85f;
    public float pitchAssistDegrees = -1.5f;
    public float throwCooldown = 0.65f;

    [Header("Spin Settings")]
    public float backspinSpeed = 30f;
    public float sidespinSpeed = 24f;
    public ThrowSpinMode spinMode = ThrowSpinMode.Backspin;

    [HideInInspector] public bool throwingEnabled = false;

    private float currentCharge;
    private bool isCharging;
    private float cooldownTimer;

    private void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        bool canThrowNow = throwingEnabled
            && Mouse.current != null
            && Cursor.lockState == CursorLockMode.Locked
            && (GameManager.Instance == null || GameManager.Instance.CanThrowBall());

        if (!canThrowNow)
        {
            ResetChargeVisuals();
            return;
        }

        HandleSpinToggle();

        if (cooldownTimer <= 0f && Mouse.current.leftButton.wasPressedThisFrame)
        {
            isCharging = true;
            currentCharge = 0f;
        }

        if (isCharging && Mouse.current.leftButton.isPressed)
        {
            currentCharge = Mathf.Clamp01(currentCharge + Time.deltaTime / chargeDuration);
            UpdateChargeUI(currentCharge);
            DrawTrajectoryPreview(ComputeLaunchVelocity());
        }

        if (isCharging && Mouse.current.leftButton.wasReleasedThisFrame)
        {
            LaunchBall(ComputeLaunchVelocity());
            cooldownTimer = throwCooldown;
            ResetChargeVisuals();
        }
    }

    private void HandleSpinToggle()
    {
        if (Keyboard.current == null) return;

        ThrowSpinMode previous = spinMode;
        if (Keyboard.current.qKey.wasPressedThisFrame)
            spinMode = ThrowSpinMode.LeftCurve;
        else if (Keyboard.current.eKey.wasPressedThisFrame)
            spinMode = ThrowSpinMode.RightCurve;
        else if (Keyboard.current.rKey.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame)
            spinMode = ThrowSpinMode.Backspin;

        if (spinMode != previous && GameManager.Instance != null)
            GameManager.Instance.UpdateSpinModeUI(spinMode);
    }

    private Vector3 ComputeLaunchVelocity()
    {
        float speed = Mathf.Lerp(minThrowSpeed, maxThrowSpeed, currentCharge);
        Vector3 dir = Quaternion.AngleAxis(pitchAssistDegrees, playerCamera.transform.right)
                      * playerCamera.transform.forward;
        return dir.normalized * speed;
    }

    private void LaunchBall(Vector3 velocity)
    {
        if (wabobaPrefab == null) return;

        GameObject ballObj = Instantiate(wabobaPrefab, transform.position, Quaternion.identity);
        Rigidbody rb = ballObj.GetComponent<Rigidbody>();

        rb.linearVelocity = velocity;

        Vector3 angularVel = playerCamera.transform.right * backspinSpeed;
        if (spinMode == ThrowSpinMode.LeftCurve)
            angularVel += Vector3.up * sidespinSpeed;
        else if (spinMode == ThrowSpinMode.RightCurve)
            angularVel -= Vector3.up * sidespinSpeed;

        rb.angularVelocity = angularVel;

        if (GameManager.Instance != null)
            GameManager.Instance.OnBallLaunched(ballObj);

        Destroy(ballObj, 7.5f);
    }

    public void ResetChargeVisuals()
    {
        isCharging = false;
        currentCharge = 0f;
        UpdateChargeUI(0f);
        if (aimLine != null)
            aimLine.positionCount = 0;
    }

    private void UpdateChargeUI(float charge)
    {
        if (chargeFillBar != null)
        {
            chargeFillBar.fillAmount = charge;
            chargeFillBar.color = Color.Lerp(
                new Color(0.22f, 0.78f, 0.96f),
                new Color(0.95f, 0.32f, 0.25f),
                charge
            );
        }
    }

    private void DrawTrajectoryPreview(Vector3 startVel)
    {
        if (aimLine == null) return;

        const int maxSteps = 50;
        const float dt = 0.025f;
        aimLine.positionCount = maxSteps;

        Vector3 pos = transform.position;
        Vector3 vel = startVel;

        for (int i = 0; i < maxSteps; i++)
        {
            aimLine.SetPosition(i, pos);
            vel += Physics.gravity * dt;
            pos += vel * dt;

            if (pos.y <= 0f)
            {
                pos.y = 0f;
                aimLine.positionCount = i + 1;
                aimLine.SetPosition(i, pos);
                break;
            }
        }
    }
}