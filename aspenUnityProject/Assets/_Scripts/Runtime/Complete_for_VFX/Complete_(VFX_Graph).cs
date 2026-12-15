
using UnityEngine;
using UnityEngine.VFX;
using UnityEngine.Events;

[RequireComponent(typeof(VisualEffect))]
public class Complete : MonoBehaviour
{
    private VisualEffect visualEffect;

    public UnityEvent OnComplete;

    private static readonly int CompleteEventID =
        Shader.PropertyToID("Complete");

    private void OnEnable()
    {
        visualEffect = GetComponent<VisualEffect>();

        if (visualEffect != null)
        {
            visualEffect.outputEventReceived += HandleOutputEvent;
        }
    }

    private void OnDisable()
    {
        if (visualEffect != null)
        {
            visualEffect.outputEventReceived -= HandleOutputEvent;
        }
    }

    private void HandleOutputEvent(VFXOutputEventArgs args)
    {
        if (args.nameId == CompleteEventID)
        {
            Debug.Log(gameObject.name + " Complete!");

            OnComplete?.Invoke();
        }
    }
}
