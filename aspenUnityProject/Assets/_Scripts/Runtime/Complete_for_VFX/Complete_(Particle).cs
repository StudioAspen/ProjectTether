
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(ParticleSystem))]
public class Complete_Particle : Vfx
{

    private void OnParticleSystemStopped()
    {
        Debug.Log(gameObject.name + " Complete!");

        InvokeOnComplete();
    }
}

