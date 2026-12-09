using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public class WabobaBall : MonoBehaviour
{
    [Header("Water Surface")]
    public float waterLevel = 0f;

    [Header("Hydrodynamic Skip Thresholds")]
    public float minHorizontalSkipSpeed = 12.5f;
    public float maxSkipAngleDegrees = 18f;

    [Header("Multi-Skip & Full-Power Hydroplane Rebound")]
    [Range(0.2f, 0.8f)] public float verticalRestitution = 0.52f;
    [Range(0.75f, 0.98f)] public float horizontalSpeedRetention = 0.89f;
    public float minSkipUpwardSpeed = 1.45f;
    public float fullPowerThresholdSpeed = 25.5f;
    public float maxFullPowerUpwardSpeed = 4.5f;

    [Header("Aerodynamic Magnus Spin")]
    public float magnusCoefficient = 0.00035f;

    [Header("Submerged Buoyancy & Drag")]
    [Range(0.1f, 0.95f)] public float specificGravity = 0.48f;
    public float waterDragCoefficient = 3.4f;

    [Header("Visuals & Audio")]
    public Transform waterShadow;
    public ParticleSystem splashPrefab;
    public AudioSource audioSource;
    public AudioClip skipClip;
    public AudioClip plungeClip;

    [HideInInspector] public bool hasScored = false;
    [HideInInspector] public int skipCount = 0;

    private Rigidbody rb;
    private float radius;
    private float airDrag;
    private float prevBottomY;
    private Vector3 prevPosition;
    private float skipCooldown;
    private bool hasPlunged;
    private float plungedTimer;
    private float aliveTimer;
    private bool shotResolved;

    public Vector3 CurrentVelocity
    {
        get
        {
            return rb != null ? rb.linearVelocity : Vector3.zero;
        }
        set
        {
            if (rb == null) return;
            rb.linearVelocity = value;
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        SphereCollider col = GetComponent<SphereCollider>();
        radius = col.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.y, transform.lossyScale.z);

        airDrag = rb.linearDamping;
    }

    private void Start()
    {
        prevPosition = transform.position;
        prevBottomY = transform.position.y - radius;
    }

    private void Update()
    {
        aliveTimer += Time.deltaTime;

        if (shotResolved) return;

        // Resolve shot if it sinks and settles in water, goes out of bounds, or times out
        if (hasPlunged)
        {
            plungedTimer += Time.deltaTime;
            if (plungedTimer >= 1.1f)
            {
                MarkShotResolved(false, skipCount == 0 ? "SANK WITHOUT SKIPPING" : "MISSED SHOT");
            }
        }
        else if (transform.position.z > 55.5f || Mathf.Abs(transform.position.x) > 16.5f || transform.position.y < -3.0f || aliveTimer >= 6.0f)
        {
            MarkShotResolved(false, "OUT OF BOUNDS");
        }
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (skipCooldown > 0f)
            skipCooldown -= dt;

        Vector3 vel = CurrentVelocity;
        float currBottomY = transform.position.y - radius;

        if (currBottomY <= waterLevel)
        {
            bool movingDown = vel.y < 0f;
            if (movingDown && skipCooldown <= 0f && !hasPlunged)
            {
                float horizSpeed = new Vector2(vel.x, vel.z).magnitude;
                float impactAngle = horizSpeed > 0.001f
                    ? Mathf.Atan2(Mathf.Abs(vel.y), horizSpeed) * Mathf.Rad2Deg
                    : 90f;

                if (horizSpeed >= minHorizontalSkipSpeed && impactAngle <= maxSkipAngleDegrees)
                {
                    ExecuteSubSteppedSkip(vel, currBottomY, impactAngle, horizSpeed, dt);
                    prevPosition = transform.position;
                    prevBottomY = transform.position.y - radius;
                    return;
                }
            }

            if (!hasPlunged && vel.y < -0.6f)
            {
                hasPlunged = true;
                SpawnSplash(new Vector3(transform.position.x, waterLevel, transform.position.z), 1.15f);
                if (audioSource != null && plungeClip != null)
                    audioSource.PlayOneShot(plungeClip);
            }

            ApplySubmergedHydrodynamics(currBottomY, vel);
        }
        else
        {
            if (currBottomY > waterLevel + radius * 0.6f)
                hasPlunged = false;

            SetLinearDrag(airDrag);
            ApplyMagnusForce(vel);
        }

        prevPosition = transform.position;
        prevBottomY = transform.position.y - radius;
    }

    private void ExecuteSubSteppedSkip(Vector3 incomingVel, float currBottomY, float impactAngle, float horizSpeed, float dt)
    {
        float t = 0f;
        float travelY = prevBottomY - currBottomY;
        if (prevBottomY > waterLevel && travelY > 0.0001f)
            t = Mathf.Clamp01((prevBottomY - waterLevel) / travelY);

        Vector3 impactPos = Vector3.Lerp(prevPosition, transform.position, t);
        impactPos.y = waterLevel + radius;

        float angleFactor = 1f - (impactAngle / maxSkipAngleDegrees) * 0.25f;
        float lowSkipVy = Mathf.Clamp(Mathf.Abs(incomingVel.y) * verticalRestitution * angleFactor, minSkipUpwardSpeed, 2.5f);

        float fullPowerBlend = Mathf.SmoothStep(fullPowerThresholdSpeed, 35f, horizSpeed);
        float reflectedVy = Mathf.Lerp(lowSkipVy, maxFullPowerUpwardSpeed, fullPowerBlend);

        Vector3 postSkipVel = new Vector3(
            incomingVel.x * horizontalSpeedRetention,
            reflectedVy,
            incomingVel.z * horizontalSpeedRetention
        );

        float remainingDt = (1f - t) * dt;
        Vector3 finalPos = impactPos + postSkipVel * remainingDt + 0.5f * Physics.gravity * (remainingDt * remainingDt);
        Vector3 finalVel = postSkipVel + Physics.gravity * remainingDt;

        rb.MovePosition(finalPos);
        CurrentVelocity = finalVel;

        rb.angularVelocity *= 0.85f;
        SetLinearDrag(airDrag);
        skipCooldown = 0.04f;
        skipCount++;

        SpawnSplash(new Vector3(impactPos.x, waterLevel, impactPos.z), 0.65f);
        if (GameManager.Instance != null)
            GameManager.Instance.PlaySkipSfx(skipCount);
        else if (audioSource != null && skipClip != null)
            audioSource.PlayOneShot(skipClip);
    }

    public void MarkShotResolved(bool scored, string reasonMessage)
    {
        if (shotResolved) return;
        shotResolved = true;

        if (GameManager.Instance != null)
            GameManager.Instance.OnBallResolved(scored, skipCount, reasonMessage);
    }

    private void ApplyMagnusForce(Vector3 vel)
    {
        Vector3 magnusForce = magnusCoefficient * Vector3.Cross(rb.angularVelocity, vel);
        rb.AddForce(magnusForce, ForceMode.Force);
    }

    private void ApplySubmergedHydrodynamics(float currBottomY, Vector3 vel)
    {
        float submergedHeight = Mathf.Clamp(waterLevel - currBottomY, 0f, radius * 2f);
        float u = submergedHeight / (radius * 2f);
        float submergedVolumeFraction = u * u * (3f - 2f * u);

        float gravityMag = Mathf.Abs(Physics.gravity.y);
        float buoyancyAccel = (gravityMag / specificGravity) * submergedVolumeFraction;
        rb.AddForce(Vector3.up * buoyancyAccel, ForceMode.Acceleration);

        float speed = vel.magnitude;
        if (speed > 0.001f)
        {
            Vector3 quadDragAccel = -vel.normalized * (waterDragCoefficient * submergedVolumeFraction * speed * speed);
            rb.AddForce(quadDragAccel, ForceMode.Acceleration);
        }

        SetLinearDrag(Mathf.Lerp(airDrag, 2.5f, submergedVolumeFraction));
    }

    private void SetLinearDrag(float value)
    {
        rb.linearDamping = value;
    }

    private void LateUpdate()
    {
        if (waterShadow != null)
        {
            waterShadow.position = new Vector3(transform.position.x, waterLevel + 0.015f, transform.position.z);
            waterShadow.rotation = Quaternion.Euler(90f, 0f, 0f);
        }
    }

    private void SpawnSplash(Vector3 pos, float scaleMultiplier)
    {
        if (splashPrefab != null)
        {
            ParticleSystem fx = Instantiate(splashPrefab, pos, Quaternion.identity);
            fx.transform.localScale = Vector3.one * scaleMultiplier;
            Destroy(fx.gameObject, 1.5f);
        }
    }
}