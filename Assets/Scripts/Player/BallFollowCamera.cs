using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class BallFollowCamera : MonoBehaviour
{
    [Header("Camera References")]
    public Camera mainFirstPersonCamera;

    [Header("Chase Framing & Smoothing")]
    public float followDistance = 2.15f;
    public float heightOffset = 0.58f;
    public float lookAheadDistance = 3.2f;
    public float minWaterClearance = 0.32f;
    public float positionSmoothTime = 0.06f;
    public float rotationLerpSpeed = 14f;

    private Camera followCam;
    private Transform targetBall;
    private Vector3 smoothVel;
    private Vector3 lastTravelDir = Vector3.forward;
    private bool isActive;
    private bool isLingering;
    private Coroutine returnRoutine;

    private void Awake()
    {
        followCam = GetComponent<Camera>();
        followCam.enabled = false;

        // Ensure only Main Camera's AudioListener stays active
        AudioListener extraListener = GetComponent<AudioListener>();
        if (extraListener != null)
            Destroy(extraListener);
    }

    private void Start()
    {
        if (mainFirstPersonCamera == null && Camera.main != null && Camera.main != followCam)
            mainFirstPersonCamera = Camera.main;
    }

    public void StartFollowing(Transform ball)
    {
        if (ball == null) return;

        if (returnRoutine != null)
        {
            StopCoroutine(returnRoutine);
            returnRoutine = null;
        }

        targetBall = ball;
        isLingering = false;
        isActive = true;
        smoothVel = Vector3.zero;

        // Determine initial horizontal travel direction
        Vector3 flatForward = ball.forward;
        flatForward.y = 0f;
        if (flatForward.sqrMagnitude > 0.001f)
            lastTravelDir = flatForward.normalized;
        else if (mainFirstPersonCamera != null)
        {
            Vector3 camFwd = mainFirstPersonCamera.transform.forward;
            camFwd.y = 0f;
            if (camFwd.sqrMagnitude > 0.001f)
                lastTravelDir = camFwd.normalized;
        }

        // Snap immediately behind the ball on frame 1 so there is no sweep from across the pool
        transform.position = ComputeDesiredPosition(ball.position);
        transform.rotation = Quaternion.LookRotation(ComputeLookTarget(ball.position) - transform.position, Vector3.up);

        if (mainFirstPersonCamera != null)
            mainFirstPersonCamera.enabled = false;

        followCam.enabled = true;

        if (GameManager.Instance != null)
        {
            if (GameManager.Instance.thrower != null)
                GameManager.Instance.thrower.throwingEnabled = false;
            if (GameManager.Instance.playerController != null)
                GameManager.Instance.playerController.lookEnabled = false;
        }
    }

    public void OnBallFinished(float lingerDuration = 0.9f)
    {
        if (!isActive || isLingering) return;

        // Freeze camera in place at the impact/goal view while fireworks or splash finish
        targetBall = null;
        isLingering = true;

        if (returnRoutine != null)
            StopCoroutine(returnRoutine);

        returnRoutine = StartCoroutine(LingerThenReturnRoutine(lingerDuration));
    }

    public void ReturnToFirstPersonImmediate()
    {
        if (returnRoutine != null)
        {
            StopCoroutine(returnRoutine);
            returnRoutine = null;
        }

        targetBall = null;
        isLingering = false;
        isActive = false;

        if (followCam != null)
            followCam.enabled = false;

        if (mainFirstPersonCamera != null)
            mainFirstPersonCamera.enabled = true;

        if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
        {
            if (GameManager.Instance.thrower != null)
                GameManager.Instance.thrower.throwingEnabled = true;
            if (GameManager.Instance.playerController != null)
                GameManager.Instance.playerController.lookEnabled = true;
        }
    }

    private IEnumerator LingerThenReturnRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        ReturnToFirstPersonImmediate();
    }

    private void LateUpdate()
    {
        if (!isActive || isLingering) return;

        if (targetBall == null)
        {
            ReturnToFirstPersonImmediate();
            return;
        }

        WabobaBall ballPhysics = targetBall.GetComponent<WabobaBall>();
        if (ballPhysics != null)
        {
            Vector3 horizVel = ballPhysics.CurrentVelocity;
            horizVel.y = 0f;
            if (horizVel.sqrMagnitude > 0.25f)
                lastTravelDir = horizVel.normalized;
        }

        Vector3 desiredPos = ComputeDesiredPosition(targetBall.position);
        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref smoothVel, positionSmoothTime);

        Vector3 lookTarget = ComputeLookTarget(targetBall.position);
        Quaternion targetRot = Quaternion.LookRotation(lookTarget - transform.position, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationLerpSpeed * Time.deltaTime);
    }

    private Vector3 ComputeDesiredPosition(Vector3 ballPos)
    {
        Vector3 pos = ballPos - lastTravelDir * followDistance + Vector3.up * heightOffset;

        pos.y = Mathf.Max(minWaterClearance, pos.y);
        return pos;
    }

    private Vector3 ComputeLookTarget(Vector3 ballPos)
    {
        return ballPos + lastTravelDir * lookAheadDistance + Vector3.up * 0.25f;
    }
}