using UnityEngine;

namespace _Scripts.Runtime.Utilities
{
    public class LookAtCamera : MonoBehaviour
    {
        public enum UpdateMode
        {
            Default,
            Fixed,
            Late
        }

        [SerializeField] private UpdateMode _updateMode = UpdateMode.Late;
        [SerializeField] private bool _flip;
        [Tooltip("Keep the object upright relative to the camera's screen.")]
        [SerializeField] private bool _keepUpright = true;

        private Transform _cameraTransform;

        private void Awake()
        {
            CacheCamera();
        }

        private void Update()
        {
            if (_updateMode == UpdateMode.Default)
                FaceCamera();
        }

        private void FixedUpdate()
        {
            if (_updateMode == UpdateMode.Fixed)
                FaceCamera();
        }

        private void LateUpdate()
        {
            if (_updateMode == UpdateMode.Late)
                FaceCamera();
        }

        private void FaceCamera()
        {
            if (_cameraTransform == null)
                CacheCamera();

            if (_cameraTransform == null)
                return;

            Vector3 direction = _keepUpright
                ? -_cameraTransform.forward
                : _cameraTransform.position - transform.position;
            if (direction.sqrMagnitude <= Mathf.Epsilon)
                return;

            Vector3 up = _keepUpright ? _cameraTransform.up : Vector3.up;
            Quaternion rotation = Quaternion.LookRotation(direction, up);
            if (_flip)
                rotation *= Quaternion.Euler(0f, 180f, 0f);

            transform.rotation = rotation;
        }

        private void CacheCamera()
        {
            Camera mainCamera = Camera.main;
            _cameraTransform = mainCamera != null ? mainCamera.transform : null;
        }
    }
}
