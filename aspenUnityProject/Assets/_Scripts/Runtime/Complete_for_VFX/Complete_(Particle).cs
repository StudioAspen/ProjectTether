
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(ParticleSystem))]
public class Complete_Particle : MonoBehaviour
{
    public UnityEvent OnComplete;

    private void OnParticleSystemStopped()
    {
        Debug.Log(gameObject.name + " Complete!");

        OnComplete?.Invoke();
    }
}

