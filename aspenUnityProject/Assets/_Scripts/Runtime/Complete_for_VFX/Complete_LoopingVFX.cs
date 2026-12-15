
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.VFX;
using System.Collections;

[RequireComponent(typeof(VisualEffect))]
public class Complete_LoopingVFX : MonoBehaviour
{
    public UnityEvent OnComplete;

    private VisualEffect visualEffect;
    private bool completionStarted;

    private void Awake()
    {
        visualEffect = GetComponent<VisualEffect>();
    }

    private void OnEnable()
    {
        completionStarted = false;
    }

    public void StopEffect()
    {
        if (completionStarted)
            return;

        StartCoroutine(WaitForCompletion());
    }

    private IEnumerator WaitForCompletion()
    {
        completionStarted = true;

        // Stop creating new particles.
        visualEffect.Stop();

        // Wait for existing particles to disappear.
        while (visualEffect.aliveParticleCount > 0)
        {
            yield return null;
        }

        Debug.Log(gameObject.name + " Complete!");

        OnComplete?.Invoke();
    }
}
