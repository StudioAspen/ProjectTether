using UnityEngine;
using UnityEngine.Events;

public abstract class Vfx : MonoBehaviour
{
    public UnityEvent OnComplete = new UnityEvent();

    protected void InvokeOnComplete()
    {
        OnComplete?.Invoke();
    }
}

