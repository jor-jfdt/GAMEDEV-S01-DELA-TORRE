using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(BoxCollider))]
public class GoalTrigger : MonoBehaviour
{
    [Header("Net Catch & Feedback")]
    [Range(0.05f, 0.5f)] public float netVelocityDamping = 0.22f;
    public ParticleSystem celebrationBurst;
    public AudioSource audioSource;
    public AudioClip goalScoredClip;

    [Header("Events")]
    public UnityEvent onGoalScored;

    private Renderer limeAccentRenderer;
    private Color baseLimeColor;
    private Coroutine pulseRoutine;

    private void Reset()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        box.isTrigger = true;
    }

    private void Awake()
    {
        if (transform.parent != null)
        {
            Transform limeObj = transform.parent.Find("Goal_LimeAccents");
            if (limeObj != null)
            {
                limeAccentRenderer = limeObj.GetComponent<Renderer>();
                if (limeAccentRenderer != null)
                    baseLimeColor = limeAccentRenderer.material.color;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        WabobaBall ball = other.GetComponentInParent<WabobaBall>();
        if (ball == null || ball.hasScored)
            return;

        ball.hasScored = true;
        ball.CurrentVelocity *= netVelocityDamping;

        if (ball.skipCount < 1)
        {
            ball.MarkShotResolved(false, "NO SKIP! Ball must touch water first!");
            return;
        }

        if (audioSource != null && goalScoredClip != null)
            audioSource.PlayOneShot(goalScoredClip);

        TriggerCelebrationParticles();

        if (limeAccentRenderer != null)
        {
            if (pulseRoutine != null) StopCoroutine(pulseRoutine);
            pulseRoutine = StartCoroutine(PulseGoalFrameRoutine());
        }

        ball.MarkShotResolved(true, $"GOAL! ({ball.skipCount}x Water Skip)");
        onGoalScored?.Invoke();
    }

    private void TriggerCelebrationParticles()
    {
        if (celebrationBurst == null) return;

        if (celebrationBurst.gameObject.scene.IsValid())
        {
            celebrationBurst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            celebrationBurst.Play();
        }
        else
        {
            Vector3 spawnPos = transform.TransformPoint(new Vector3(0f, 0.35f, -0.25f));
            ParticleSystem fx = Instantiate(celebrationBurst, spawnPos, transform.rotation);
            fx.Play();
            Destroy(fx.gameObject, 2.0f);
        }
    }

    private IEnumerator PulseGoalFrameRoutine()
    {
        Material mat = limeAccentRenderer.material;
        Color flashColor = Color.white;
        float duration = 0.55f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Sin((elapsed / duration) * Mathf.PI);
            mat.color = Color.Lerp(baseLimeColor, flashColor, t * 0.85f);
            yield return null;
        }

        mat.color = baseLimeColor;
        pulseRoutine = null;
    }
}