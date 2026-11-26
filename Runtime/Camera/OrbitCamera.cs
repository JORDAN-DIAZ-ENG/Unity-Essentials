using UnityEngine;

namespace Essential.Cameras
{
    /// <summary>
    /// Third-person camera that orbits a target, follows it smoothly and pulls in when
    /// geometry blocks the view. It reads no input: the game calls <see cref="Look"/>,
    /// so it works with any input system. Juice shake composes on top without setup.
    ///
    /// Optional, driven by the game each frame: <see cref="FollowHeading"/> eases the orbit
    /// round behind where the target is going once the player stops looking around, and
    /// <see cref="SetFraming"/> pulls back, looks ahead or widens the view.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OrbitCamera : MonoBehaviour
    {
        private const float CollisionPaddingMeters = 0.05f;
        private const float ManualLookThresholdDegrees = 0.01f;

        [SerializeField] private Transform _target;

        [SerializeField, Tooltip("World-space offset from the target's pivot to the point the camera orbits.")]
        private Vector3 _focusOffset = new(0f, 0.6f, 0f);

        [SerializeField, Min(0.1f)] private float _distanceMeters = 3.5f;
        [SerializeField, Range(-89f, 89f)] private float _startPitchDegrees = 15f;
        [SerializeField, Range(-89f, 0f)] private float _minimumPitchDegrees = -30f;
        [SerializeField, Range(0f, 89f)] private float _maximumPitchDegrees = 70f;

        [SerializeField, Min(0f), Tooltip("How quickly the focus catches up with the target sideways. Higher is tighter; 0 snaps.")]
        private float _followSharpness = 12f;

        [SerializeField, Min(0f), Tooltip("How quickly the focus catches up up and down. Lower than sideways smooths out bobbing; 0 snaps.")]
        private float _verticalFollowSharpness = 6f;

        [SerializeField, Min(0f), Tooltip("Radius kept clear between the camera and walls. 0 turns collision off.")]
        private float _collisionRadiusMeters = 0.2f;

        [SerializeField] private LayerMask _collisionLayers = ~0;

        [Header("Auto-follow (when the game calls FollowHeading)")]
        [SerializeField, Min(0f), Tooltip("Seconds after the player last looked around before the camera starts easing behind.")]
        private float _autoFollowDelaySeconds = 1.2f;

        [SerializeField, Min(0f), Tooltip("How quickly the camera swings round behind, at full strength.")]
        private float _autoFollowSharpness = 1.5f;

        [SerializeField, Min(0f), Tooltip("Fastest the camera swings round on its own.")]
        private float _autoFollowMaxDegreesPerSecond = 120f;

        [Header("Framing (when the game calls SetFraming)")]
        [SerializeField, Min(0f), Tooltip("How quickly framing changes are eased in. 0 snaps.")]
        private float _framingSharpness = 2.5f;

        private OrbitAngles _angles;
        private Vector3 _focus;
        private Camera _camera;
        private float _baseFieldOfViewDegrees;
        private CameraFraming _framing;
        private CameraFraming _targetFraming;
        private float _secondsSinceManualLook = float.MaxValue;
        private bool _hasHeading;
        private float _headingYawDegrees;
        private float _headingStrength;

        public Transform Target
        {
            get => _target;
            set
            {
                _target = value;
                SnapToTarget();
            }
        }

        public float YawDegrees => _angles.YawDegrees;

        private void Awake()
        {
            _angles = new OrbitAngles(transform.eulerAngles.y, _startPitchDegrees, _minimumPitchDegrees, _maximumPitchDegrees);
            CacheCamera();
        }

        private void OnEnable()
        {
            // A script reload in Play mode keeps this component but drops plain C# state without calling Awake
            // again; rebuild the angles from the current view so the camera carries on where it was.
            if (_camera == null) CacheCamera();
            if (_angles != null) return;

            float currentPitch = Mathf.DeltaAngle(0f, transform.eulerAngles.x);
            _angles = new OrbitAngles(transform.eulerAngles.y, currentPitch, _minimumPitchDegrees, _maximumPitchDegrees);
        }

        private void Start() => SnapToTarget();

        /// <summary>Turn the orbit. Positive x turns right; positive y looks up. Any real turn holds off auto-follow for a while.</summary>
        public void Look(Vector2 deltaDegrees)
        {
            if (deltaDegrees.sqrMagnitude > ManualLookThresholdDegrees * ManualLookThresholdDegrees) _secondsSinceManualLook = 0f;
            _angles.Rotate(deltaDegrees);
        }

        /// <summary>
        /// Where the target is heading this frame, for auto-follow: the camera eases round
        /// behind it once the player hasn't looked around for a moment.
        /// </summary>
        /// <param name="yawDegrees">World yaw of the heading; 0 faces +Z.</param>
        /// <param name="strength">0 (don't follow, e.g. standing still) to 1 (follow fully).</param>
        public void FollowHeading(float yawDegrees, float strength)
        {
            _hasHeading = true;
            _headingYawDegrees = yawDegrees;
            _headingStrength = Mathf.Clamp01(strength);
        }

        /// <summary>How the game wants the target framed; eased toward every frame.</summary>
        public void SetFraming(in CameraFraming framing) => _targetFraming = framing;

        private void LateUpdate()
        {
            if (_target == null) return;

            float deltaSeconds = Time.deltaTime;
            _secondsSinceManualLook += Time.unscaledDeltaTime;
            AutoFollow(deltaSeconds);
            _framing = CameraFraming.Lerp(_framing, _targetFraming, Smooth.Factor(_framingSharpness, deltaSeconds));

            Vector3 desiredFocus = _target.position + _focusOffset + _framing.LookAheadOffset;
            float sideways = Smooth.Factor(_followSharpness, deltaSeconds);
            float vertical = Smooth.Factor(_verticalFollowSharpness, deltaSeconds);
            _focus = new Vector3(
                Mathf.Lerp(_focus.x, desiredFocus.x, sideways),
                Mathf.Lerp(_focus.y, desiredFocus.y, vertical),
                Mathf.Lerp(_focus.z, desiredFocus.z, sideways));

            Quaternion rotation = _angles.Rotation;
            Vector3 backward = rotation * Vector3.back;
            float distance = Mathf.Max(0.1f, _distanceMeters + _framing.ExtraDistanceMeters);
            transform.SetPositionAndRotation(_focus + backward * UnblockedDistance(backward, distance), rotation);
            if (_camera != null) _camera.fieldOfView = _baseFieldOfViewDegrees + _framing.ExtraFieldOfViewDegrees;
        }

        private void AutoFollow(float deltaSeconds)
        {
            if (!_hasHeading || _headingStrength <= 0f || _secondsSinceManualLook < _autoFollowDelaySeconds) return;

            float difference = Mathf.DeltaAngle(_angles.YawDegrees, _headingYawDegrees);
            float step = difference * Smooth.Factor(_autoFollowSharpness * _headingStrength, deltaSeconds);
            float maxStep = _autoFollowMaxDegreesPerSecond * deltaSeconds;
            _angles.Rotate(new Vector2(Mathf.Clamp(step, -maxStep, maxStep), 0f));
        }

        private float UnblockedDistance(Vector3 backward, float distance)
        {
            if (_collisionRadiusMeters <= 0f) return distance;

            bool isBlocked = Physics.SphereCast(
                _focus, _collisionRadiusMeters, backward, out RaycastHit hit, distance, _collisionLayers, QueryTriggerInteraction.Ignore);

            return isBlocked ? Mathf.Max(0f, hit.distance - CollisionPaddingMeters) : distance;
        }

        private void CacheCamera()
        {
            _camera = GetComponent<Camera>();
            if (_camera != null) _baseFieldOfViewDegrees = _camera.fieldOfView;
        }

        private void SnapToTarget()
        {
            if (_target == null || _angles == null) return;

            _focus = _target.position + _focusOffset;
        }
    }
}
