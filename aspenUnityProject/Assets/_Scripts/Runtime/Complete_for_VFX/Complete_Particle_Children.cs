
using UnityEngine;
using UnityEngine.Events;
using System.Collections;

[RequireComponent(typeof(ParticleSystem))]
public class Complete_Particle_Children : MonoBehaviour
{
    public UnityEvent OnComplete;

    private ParticleSystem particleSystem;
    private bool completionStarted;

    private void Awake()
    {
        particleSystem = GetComponent<ParticleSystem>();
    }

    private void OnEnable()
    {
        completionStarted = false;
    }

    private void OnParticleSystemStopped()
    {
        if (completionStarted)
        {
            return;
        }

        StartCoroutine(WaitForChildren());
    }

    private IEnumerator WaitForChildren()
    {
        completionStarted = true;

        while (particleSystem.IsAlive(true))
        {
            yield return null;
        }

        Debug.Log(gameObject.name + " Complete!");

        OnComplete?.Invoke();
    }
}
