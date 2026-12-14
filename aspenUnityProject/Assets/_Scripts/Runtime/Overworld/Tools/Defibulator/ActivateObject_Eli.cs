using Sirenix.OdinInspector;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;

namespace _Scripts.Runtime.Overworld.Tools.Defibulator
{
    public class ActivateObject_Eli : MonoBehaviour
    {
        [Tooltip("Target object when activating")]
        [field: SerializeField] GameObject Object1;
        [Tooltip("When object 1 activates, this object will deactivate and vice versa")]
        [field: SerializeField] GameObject Object2;

        [field: SerializeField] PowerSource powerSource;
        [Tooltip("If true, the logic will be reversed. When the power source is on, the Object1 will deactivate and vice versa.")]
        [field: SerializeField] bool ReverseLogic;

        private void Update()
        {
            //If statement hell
            if (powerSource != null)
            {
                //Power Source is on
                if (powerSource.IsActive)
                {
                    if (ReverseLogic)
                    {
                        DeactivateDevice();
                    }
                    else
                    {
                        ActivateDevice();
                    }
                }
                //Power Source is off
                else if (!powerSource.IsActive)
                {
                    if (ReverseLogic)
                    {
                        ActivateDevice();
                    }
                    else
                    {
                        DeactivateDevice();
                    }
                }
            }
        }

        void ActivateDevice()
        {
            // Activate object1
            if (Object1 != null)
            {
                Object1.SetActive(true);
            }
            // Activate object2
            if (Object2 != null)
            {
                Object2.SetActive(false);
            }
        }

        void DeactivateDevice()
        {
            // Deactivate object1
            if (Object1 != null)
            {
                Object1.SetActive(false);    
            }
            // Activate object2
            if (Object2 != null)
            {
                Object2.SetActive(true);    
            }
        }
    }
}