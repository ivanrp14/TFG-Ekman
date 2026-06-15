using UnityEngine;
#if UNITY_XR_CORE_UTILS
using Unity.XR.CoreUtils;
#endif

namespace TfgVrEkman.VR
{
    [AddComponentMenu("TFG VR/Embodied Avatar Rig")]
    public sealed class EmbodiedAvatarRig : MonoBehaviour
    {
        [Header("Tracked targets")]
        [SerializeField] private Transform headTarget;
        [SerializeField] private Transform leftHandTarget;
        [SerializeField] private Transform rightHandTarget;
        [SerializeField] private bool autoResolveTargets = true;

        [Header("Body")]
        [SerializeField] private float shoulderWidth = 0.42f;
        [SerializeField] private float shoulderDrop = 0.22f;
        [SerializeField] private float chestDrop = 0.48f;
        [SerializeField] private float pelvisDrop = 0.95f;
        [SerializeField] private float bodyForwardOffset = 0.05f;
        [SerializeField] private float fallbackHandForwardOffset = 0.36f;
        [SerializeField] private float fallbackHandDrop = 0.34f;

        [Header("Visuals")]
        [SerializeField] private bool showTorso = true;
        [SerializeField] private bool showArms = true;
        [SerializeField] private bool showHands = true;
        [SerializeField] private Color bodyColor = new Color(0.09f, 0.2f, 0.34f, 1f);
        [SerializeField] private Color handColor = new Color(0.82f, 0.67f, 0.55f, 1f);

        private Transform _visualRoot;
        private Transform _torso;
        private Transform _chest;
        private Transform _leftUpperArm;
        private Transform _leftForearm;
        private Transform _rightUpperArm;
        private Transform _rightForearm;
        private Transform _leftHand;
        private Transform _rightHand;
        private Material _bodyMaterial;
        private Material _handMaterial;

        private void Awake()
        {
            EnsureVisuals();
            ResolveTargets();
        }

        private void OnEnable()
        {
            EnsureVisuals();
            ResolveTargets();
            ApplyVisibility();
        }

        private void LateUpdate()
        {
            if (autoResolveTargets && (headTarget == null || leftHandTarget == null || rightHandTarget == null))
            {
                ResolveTargets();
            }

            if (headTarget == null)
            {
                return;
            }

            EnsureVisuals();
            ApplyVisibility();
            UpdateAvatarPose();
        }

        [ContextMenu("Resolve Targets")]
        public void ResolveTargets()
        {
            if (!autoResolveTargets)
            {
                return;
            }

            if (headTarget == null)
            {
                headTarget = ResolveHeadTarget();
            }

            if (leftHandTarget == null)
            {
                leftHandTarget = ResolveHandTarget(true, transform);
            }

            if (rightHandTarget == null)
            {
                rightHandTarget = ResolveHandTarget(false, transform);
            }
        }

        private void UpdateAvatarPose()
        {
            Vector3 headPosition = headTarget.position;
            Quaternion yawRotation = Quaternion.Euler(0f, headTarget.eulerAngles.y, 0f);
            Vector3 forward = yawRotation * Vector3.forward;
            Vector3 left = yawRotation * Vector3.left;
            Vector3 right = yawRotation * Vector3.right;

            Vector3 chestPosition = headPosition + forward * bodyForwardOffset + Vector3.down * chestDrop;
            Vector3 pelvisPosition = headPosition + forward * (bodyForwardOffset * 0.4f) + Vector3.down * pelvisDrop;
            Vector3 leftShoulder = headPosition + left * (shoulderWidth * 0.5f) + Vector3.down * shoulderDrop;
            Vector3 rightShoulder = headPosition + right * (shoulderWidth * 0.5f) + Vector3.down * shoulderDrop;

            Vector3 leftHandPosition = leftHandTarget != null
                ? leftHandTarget.position
                : leftShoulder + forward * fallbackHandForwardOffset + Vector3.down * fallbackHandDrop;
            Vector3 rightHandPosition = rightHandTarget != null
                ? rightHandTarget.position
                : rightShoulder + forward * fallbackHandForwardOffset + Vector3.down * fallbackHandDrop;

            PositionCapsule(_torso, chestPosition, pelvisPosition, 0.26f);
            PositionSphere(_chest, chestPosition, yawRotation, new Vector3(0.34f, 0.18f, 0.18f));
            PositionArm(_leftUpperArm, _leftForearm, leftShoulder, leftHandPosition, 0.07f);
            PositionArm(_rightUpperArm, _rightForearm, rightShoulder, rightHandPosition, 0.07f);
            PositionHand(_leftHand, leftHandPosition, leftHandTarget != null ? leftHandTarget.rotation : yawRotation);
            PositionHand(_rightHand, rightHandPosition, rightHandTarget != null ? rightHandTarget.rotation : yawRotation);
        }

        private void PositionArm(Transform upperArm, Transform forearm, Vector3 shoulder, Vector3 hand, float radius)
        {
            Vector3 elbow = Vector3.Lerp(shoulder, hand, 0.5f) + Vector3.down * 0.05f;
            PositionCapsule(upperArm, shoulder, elbow, radius);
            PositionCapsule(forearm, elbow, hand, radius * 0.9f);
        }

        private static void PositionSphere(Transform target, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            if (target == null)
            {
                return;
            }

            target.position = position;
            target.rotation = rotation;
            target.localScale = scale;
        }

        private static void PositionHand(Transform target, Vector3 position, Quaternion rotation)
        {
            PositionSphere(target, position, rotation, new Vector3(0.11f, 0.06f, 0.14f));
        }

        private static void PositionCapsule(Transform target, Vector3 start, Vector3 end, float radius)
        {
            if (target == null)
            {
                return;
            }

            Vector3 center = (start + end) * 0.5f;
            Vector3 direction = end - start;
            float length = Mathf.Max(direction.magnitude, 0.001f);

            target.position = center;
            target.rotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
            target.localScale = new Vector3(radius, length * 0.5f, radius);
        }

        private void EnsureVisuals()
        {
            if (_visualRoot != null)
            {
                return;
            }

            _bodyMaterial = CreateMaterial("Avatar Body Material", bodyColor);
            _handMaterial = CreateMaterial("Avatar Hand Material", handColor);

            _visualRoot = new GameObject("AvatarVisuals").transform;
            _visualRoot.SetParent(transform, false);

            _torso = CreatePrimitive("Torso", PrimitiveType.Capsule, _bodyMaterial);
            _chest = CreatePrimitive("Chest", PrimitiveType.Sphere, _bodyMaterial);
            _leftUpperArm = CreatePrimitive("LeftUpperArm", PrimitiveType.Capsule, _bodyMaterial);
            _leftForearm = CreatePrimitive("LeftForearm", PrimitiveType.Capsule, _bodyMaterial);
            _rightUpperArm = CreatePrimitive("RightUpperArm", PrimitiveType.Capsule, _bodyMaterial);
            _rightForearm = CreatePrimitive("RightForearm", PrimitiveType.Capsule, _bodyMaterial);
            _leftHand = CreatePrimitive("LeftHand", PrimitiveType.Sphere, _handMaterial);
            _rightHand = CreatePrimitive("RightHand", PrimitiveType.Sphere, _handMaterial);
        }

        private Transform CreatePrimitive(string objectName, PrimitiveType primitiveType, Material material)
        {
            GameObject primitive = GameObject.CreatePrimitive(primitiveType);
            primitive.name = objectName;
            primitive.transform.SetParent(_visualRoot, false);

            Collider collider = primitive.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            Renderer renderer = primitive.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }

            return primitive.transform;
        }

        private void ApplyVisibility()
        {
            SetActive(_torso, showTorso);
            SetActive(_chest, showTorso);
            SetActive(_leftUpperArm, showArms);
            SetActive(_leftForearm, showArms);
            SetActive(_rightUpperArm, showArms);
            SetActive(_rightForearm, showArms);
            SetActive(_leftHand, showHands);
            SetActive(_rightHand, showHands);
        }

        private static void SetActive(Transform target, bool active)
        {
            if (target != null && target.gameObject.activeSelf != active)
            {
                target.gameObject.SetActive(active);
            }
        }

        private static Material CreateMaterial(string materialName, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material material = new Material(shader);
            material.name = materialName;
            material.color = color;
            return material;
        }

        private static Transform ResolveHeadTarget()
        {
#if UNITY_XR_CORE_UTILS
            XROrigin origin = FindFirstObjectByType<XROrigin>(FindObjectsInactive.Include);
            if (origin != null && origin.Camera != null)
            {
                return origin.Camera.transform;
            }
#endif

            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                return mainCamera.transform;
            }

            Camera anyCamera = FindFirstObjectByType<Camera>(FindObjectsInactive.Include);
            return anyCamera != null ? anyCamera.transform : null;
        }

        private static Transform ResolveHandTarget(bool leftHand, Transform ignoredRoot)
        {
            string[] patterns = leftHand
                ? new[] { "left hand", "lefthand", "left controller", "leftcontroller" }
                : new[] { "right hand", "righthand", "right controller", "rightcontroller" };

            Transform[] transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int index = 0; index < transforms.Length; index++)
            {
                if (ignoredRoot != null && transforms[index].IsChildOf(ignoredRoot))
                {
                    continue;
                }

                string candidate = transforms[index].name.ToLowerInvariant();
                for (int patternIndex = 0; patternIndex < patterns.Length; patternIndex++)
                {
                    if (candidate.Contains(patterns[patternIndex]))
                    {
                        return transforms[index];
                    }
                }
            }

            return null;
        }
    }
}
