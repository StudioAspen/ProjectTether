using Sirenix.OdinInspector;
using Unity.Cinemachine;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Camera
{
    /// <summary>
    /// Owns three Cinemachine cameras without knowing about combat state or actions.
    /// Configure framing on the cameras and blends on the Cinemachine Brain.
    /// </summary>
    public class CombatCameraRig : MonoBehaviour
    {
        public enum State
        {
            BirdsEye,
            Tile,
            FollowUnit
        }

        private CinemachineBrain _brain => UnityEngine.Camera.main.GetComponent<CinemachineBrain>();
        
        [SerializeField, Required] private CinemachineCamera _birdsEyeCamera;
        [SerializeField, Required] private CinemachineCamera _tileCamera;
        [SerializeField, Required] private CinemachineCamera _unitCamera;

        [ShowInInspector, ReadOnly] public State CurrentState { get; private set; }

        private CinemachineCamera _activeCamera;
        private Transform _activeTarget;
        private CinemachineBlendDefinition? _blendOverride;

        private void OnEnable()
        {
            CinemachineCore.GetBlendOverride += GetBlendOverride;
            CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);
            ChangeState(State.BirdsEye);
        }

        private void OnDisable()
        {
            CinemachineCore.GetBlendOverride -= GetBlendOverride;
            CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);
            SetCameraEnabled(_birdsEyeCamera, false);
            SetCameraEnabled(_tileCamera, false);
            SetCameraEnabled(_unitCamera, false);
            _activeCamera = null;
            _activeTarget = null;
            _blendOverride = null;
        }

        /// <summary>
        /// Activates one camera, falling back to BirdsEye when a close view is unavailable.
        /// The optional blend overrides only this camera transition; retargeting the same
        /// state does not start a new Cinemachine blend.
        /// </summary>
        public void ChangeState(State state, Transform target = null, CinemachineBlendDefinition? blendOverride = null)
        {
            CinemachineCamera targetCamera = GetCamera(state);
            if (targetCamera == null || (state != State.BirdsEye && target == null))
            {
                state = State.BirdsEye;
                targetCamera = _birdsEyeCamera;
            }

            if (state == State.BirdsEye)
                target = null;

            if (targetCamera == null)
                return;

            if (_activeCamera == targetCamera && _activeTarget == target)
                return;
            
            if (state != State.BirdsEye)
                targetCamera.Follow = target;

            if (_activeCamera != targetCamera)
                _blendOverride = blendOverride;

            SetCameraEnabled(_birdsEyeCamera, targetCamera == _birdsEyeCamera);
            SetCameraEnabled(_tileCamera, targetCamera == _tileCamera);
            SetCameraEnabled(_unitCamera, targetCamera == _unitCamera);
            _activeCamera = targetCamera;
            _activeTarget = target;
            CurrentState = state;
        }

        private CinemachineCamera GetCamera(State state)
        {
            return state switch
            {
                State.BirdsEye => _birdsEyeCamera,
                State.Tile => _tileCamera,
                State.FollowUnit => _unitCamera,
                _ => throw new System.ArgumentOutOfRangeException(nameof(state), state, null)
            };
        }

        private CinemachineBlendDefinition GetBlendOverride(ICinemachineCamera fromCamera,
            ICinemachineCamera toCamera, CinemachineBlendDefinition defaultBlend, Object owner)
        {
            return owner == _brain && ReferenceEquals(toCamera, _activeCamera) && _blendOverride.HasValue
                ? _blendOverride.Value
                : defaultBlend;
        }

        private void OnCameraUpdated(CinemachineBrain brain)
        {
            // Also expire requests that produced no blend, such as the first shot or a blocked camera.
            if (brain == _brain)
                _blendOverride = null;
        }

        private static void SetCameraEnabled(CinemachineCamera camera, bool enabled)
        {
            if (camera != null)
                camera.enabled = enabled;
        }
    }
}
