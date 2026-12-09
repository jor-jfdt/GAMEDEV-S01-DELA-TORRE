using UnityEngine;
using UnityEngine.InputSystem;

public class FirstPersonController : MonoBehaviour
{
    [Header("Look Settings")]
    public float mouseSensitivity = 0.14f;
    public float minPitchAngle = -45f;
    public float maxPitchAngle = 60f;

    [Header("Pool Wading & Water Lunge")]
    public float moveSpeed = 1.35f;
    public float sprintSpeed = 2.15f;
    public float jumpImpulse = 3.4f;
    public float waterGravity = 13.5f;
    public float jumpCooldown = 1.2f;
    public float waterBobSpeed = 4.2f;
    public float waterBobAmount = 0.045f;

    [Header("Active Pool Zone Boundaries")]
    public float minX = -11.8f;
    public float maxX = 11.8f;
    public float minZ = 1.5f;
    public float maxZ = 48.0f;

    [HideInInspector] public bool lookEnabled = false;

    private Transform playerRoot;
    private float baseWaterY;
    private float verticalVelocity;
    private float cooldownTimer;
    private float yaw;
    private float pitch = 2f;
    private float bobTimer;

    private void Awake()
    {
        playerRoot = transform.parent != null ? transform.parent : transform;
        baseWaterY = playerRoot.position.y;
    }

    public void SetPlayableZone(float newMinX, float newMaxX, float newMinZ, float newMaxZ, Vector3 spawnPosition)
    {
        minX = newMinX;
        maxX = newMaxX;
        minZ = newMinZ;
        maxZ = newMaxZ;

        if (playerRoot == null)
            playerRoot = transform.parent != null ? transform.parent : transform;

        spawnPosition.y = baseWaterY;
        playerRoot.position = spawnPosition;
        verticalVelocity = 0f;

        yaw = 0f;
        pitch = 2f;
        transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private void Update()
    {
        if (!lookEnabled || Mouse.current == null || Keyboard.current == null)
            return;

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame)
                LockCursor(true);
            return;
        }

        HandleMouseLook();
        HandlePoolMovement();
    }

    private void HandleMouseLook()
    {
        Vector2 delta = Mouse.current.delta.ReadValue();
        yaw += delta.x * mouseSensitivity;
        pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, minPitchAngle, maxPitchAngle);

        transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private void HandlePoolMovement()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        float forwardInput = 0f;
        float rightInput = 0f;

        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) forwardInput += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) forwardInput -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) rightInput += 1f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) rightInput -= 1f;

        Vector3 inputDir = new Vector3(rightInput, 0f, forwardInput);
        if (inputDir.sqrMagnitude > 1f)
            inputDir.Normalize();

        Vector3 flatForward = transform.forward;
        flatForward.y = 0f;
        flatForward.Normalize();

        Vector3 flatRight = transform.right;
        flatRight.y = 0f;
        flatRight.Normalize();

        Vector3 moveDir = (flatForward * inputDir.z) + (flatRight * inputDir.x);
        float currentSpeed = Keyboard.current.leftShiftKey.isPressed ? sprintSpeed : moveSpeed;

        Vector3 pos = playerRoot.position + moveDir * (currentSpeed * Time.deltaTime);
        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        pos.z = Mathf.Clamp(pos.z, minZ, maxZ);

        bool isGroundedInWater = pos.y <= baseWaterY + 0.001f;
        if (isGroundedInWater && Keyboard.current.spaceKey.wasPressedThisFrame && cooldownTimer <= 0f)
        {
            verticalVelocity = jumpImpulse;
            cooldownTimer = jumpCooldown;
            isGroundedInWater = false;
        }

        if (!isGroundedInWater)
        {
            verticalVelocity -= waterGravity * Time.deltaTime;
            pos.y += verticalVelocity * Time.deltaTime;

            if (pos.y <= baseWaterY)
            {
                pos.y = baseWaterY;
                verticalVelocity = 0f;
            }
        }

        playerRoot.position = pos;

        if (playerRoot != transform)
        {
            if (isGroundedInWater && moveDir.sqrMagnitude > 0.01f)
            {
                bobTimer += Time.deltaTime * waterBobSpeed;
                float bobY = Mathf.Sin(bobTimer) * waterBobAmount;
                transform.localPosition = new Vector3(0f, bobY, 0f);
            }
            else
            {
                bobTimer = 0f;
                transform.localPosition = Vector3.Lerp(transform.localPosition, Vector3.zero, Time.deltaTime * 8f);
            }
        }
    }

    public void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}