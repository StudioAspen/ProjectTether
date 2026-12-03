using System;
using _Scripts.Runtime.Managers;
using _Scripts.Runtime.Settings.Controls;
using Unity.Cinemachine;
using UnityEngine;

namespace _Scripts.Runtime.Overworld
{
    /// <summary>
    /// Custom input controller for Cinemachine.
    /// InputManager and SensitivitySetting values are used here.
    /// </summary>
    public class OverworldCameraInputController : InputAxisControllerBase<OverworldCameraInputController.Reader>
    {
        void Update()
        { 
            if (!Application.isPlaying) 
                return;
            UpdateControllers();
        }

        [Serializable]
        public class Reader : IInputAxisReader
        {
            public float GetValue(UnityEngine.Object context, IInputAxisOwner.AxisDescriptor.Hints hint)
            {
                Vector2 lookInput = InputManager.Instance.Actions.Player.Look.ReadValue<Vector2>();
                
                if (hint == IInputAxisOwner.AxisDescriptor.Hints.X)
                    return lookInput.x * SensitivitySetting.CurrentValue;

                return 0f;
            }
        }
    }
}