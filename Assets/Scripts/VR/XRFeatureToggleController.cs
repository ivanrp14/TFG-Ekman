using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace TfgVrEkman.VR
{
    [AddComponentMenu("TFG VR/XR Feature Toggle Controller")]
    public sealed class XRFeatureToggleController : MonoBehaviour
    {
        [SerializeField] private bool applyOnAwake = true;
        [SerializeField] private bool autoCollectOnAwake;
        [SerializeField] private Transform searchRoot;

        [Header("Feature State")]
        [SerializeField] private bool movementEnabled = true;
        [SerializeField] private bool teleportEnabled = true;
        [SerializeField] private bool leftRayEnabled = true;
        [SerializeField] private bool rightRayEnabled = true;

        [Header("Targets")]
        [SerializeField] private ToggleTargets movementTargets = new ToggleTargets();
        [SerializeField] private ToggleTargets teleportTargets = new ToggleTargets();
        [SerializeField] private ToggleTargets leftRayTargets = new ToggleTargets();
        [SerializeField] private ToggleTargets rightRayTargets = new ToggleTargets();

        private void Awake()
        {
            if (autoCollectOnAwake)
            {
                AutoCollectFromChildren();
            }

            if (applyOnAwake)
            {
                ApplyCurrentState();
            }
        }

        private void OnValidate()
        {
            if (Application.isPlaying)
            {
                ApplyCurrentState();
            }
        }

        public void SetMovementEnabled(bool enabled)
        {
            movementEnabled = enabled;
            movementTargets.SetEnabled(enabled);
        }

        public void SetTeleportEnabled(bool enabled)
        {
            teleportEnabled = enabled;
            teleportTargets.SetEnabled(enabled);
        }

        public void SetLeftRayEnabled(bool enabled)
        {
            leftRayEnabled = enabled;
            leftRayTargets.SetEnabled(enabled);
        }

        public void SetRightRayEnabled(bool enabled)
        {
            rightRayEnabled = enabled;
            rightRayTargets.SetEnabled(enabled);
        }

        public void SetControllerRayEnabled(bool leftHand, bool enabled)
        {
            if (leftHand)
            {
                SetLeftRayEnabled(enabled);
                return;
            }

            SetRightRayEnabled(enabled);
        }

        [ContextMenu("Apply Current State")]
        public void ApplyCurrentState()
        {
            movementTargets.SetEnabled(movementEnabled);
            teleportTargets.SetEnabled(teleportEnabled);
            leftRayTargets.SetEnabled(leftRayEnabled);
            rightRayTargets.SetEnabled(rightRayEnabled);
        }

        [ContextMenu("Enable All")]
        public void EnableAll()
        {
            movementEnabled = true;
            teleportEnabled = true;
            leftRayEnabled = true;
            rightRayEnabled = true;
            ApplyCurrentState();
        }

        [ContextMenu("Disable All")]
        public void DisableAll()
        {
            movementEnabled = false;
            teleportEnabled = false;
            leftRayEnabled = false;
            rightRayEnabled = false;
            ApplyCurrentState();
        }

        [ContextMenu("Enable Movement")]
        public void EnableMovement()
        {
            SetMovementEnabled(true);
        }

        [ContextMenu("Disable Movement")]
        public void DisableMovement()
        {
            SetMovementEnabled(false);
        }

        [ContextMenu("Enable Teleport")]
        public void EnableTeleport()
        {
            SetTeleportEnabled(true);
        }

        [ContextMenu("Disable Teleport")]
        public void DisableTeleport()
        {
            SetTeleportEnabled(false);
        }

        [ContextMenu("Enable Left Ray")]
        public void EnableLeftRay()
        {
            SetLeftRayEnabled(true);
        }

        [ContextMenu("Disable Left Ray")]
        public void DisableLeftRay()
        {
            SetLeftRayEnabled(false);
        }

        [ContextMenu("Enable Right Ray")]
        public void EnableRightRay()
        {
            SetRightRayEnabled(true);
        }

        [ContextMenu("Disable Right Ray")]
        public void DisableRightRay()
        {
            SetRightRayEnabled(false);
        }

        [ContextMenu("Auto Collect From Children")]
        public void AutoCollectFromChildren()
        {
            var root = searchRoot != null ? searchRoot : transform;
            var components = root.GetComponentsInChildren<Component>(true);
            var movementComponents = new List<Component>();
            var teleportComponents = new List<Component>();
            var leftRayComponents = new List<Component>();
            var rightRayComponents = new List<Component>();

            for (var i = 0; i < components.Length; i++)
            {
                var component = components[i];
                if (!CanToggle(component) || component == this)
                {
                    continue;
                }

                var signature = BuildSearchText(root, component);
                var isTeleport = Contains(signature, "teleport");

                if (isTeleport)
                {
                    teleportComponents.Add(component);
                    continue;
                }

                if (IsMovementComponent(signature))
                {
                    movementComponents.Add(component);
                    continue;
                }

                if (!IsRayComponent(signature))
                {
                    continue;
                }

                if (IsLeftHand(signature))
                {
                    leftRayComponents.Add(component);
                }
                else if (IsRightHand(signature))
                {
                    rightRayComponents.Add(component);
                }
            }

            movementTargets.SetComponents(movementComponents);
            teleportTargets.SetComponents(teleportComponents);
            leftRayTargets.SetComponents(leftRayComponents);
            rightRayTargets.SetComponents(rightRayComponents);
        }

        private static bool IsMovementComponent(string value)
        {
            return Contains(value, "mov provider") ||
                   Contains(value, "moveprovider") ||
                   Contains(value, "move provider") ||
                   Contains(value, "turnprovider") ||
                   Contains(value, "turn provider") ||
                   Contains(value, "grabmove") ||
                   Contains(value, "grab move") ||
                   Contains(value, "continuousmove") ||
                   Contains(value, "continuous move") ||
                   Contains(value, "snapturn") ||
                   Contains(value, "snap turn");
        }

        private static bool IsRayComponent(string value)
        {
            return Contains(value, "xrrayinteractor") ||
                   Contains(value, "rayinteractor") ||
                   Contains(value, "ray interactor") ||
                   Contains(value, "nearfarinteractor") ||
                   Contains(value, "near-far interactor") ||
                   Contains(value, "interactorlinevisual") ||
                   Contains(value, "line visual") ||
                   Contains(value, "ray visual");
        }

        private static bool IsLeftHand(string value)
        {
            return Contains(value, "left hand") ||
                   Contains(value, "lefthand") ||
                   Contains(value, "left controller") ||
                   Contains(value, "leftcontroller") ||
                   Contains(value, "/left/");
        }

        private static bool IsRightHand(string value)
        {
            return Contains(value, "right hand") ||
                   Contains(value, "righthand") ||
                   Contains(value, "right controller") ||
                   Contains(value, "rightcontroller") ||
                   Contains(value, "/right/");
        }

        private static string BuildSearchText(Transform root, Component component)
        {
            return GetPath(root, component.transform) + " " +
                   component.gameObject.name + " " +
                   component.GetType().Name + " " +
                   component.GetType().FullName;
        }

        private static string GetPath(Transform root, Transform current)
        {
            if (current == null)
            {
                return string.Empty;
            }

            var path = current.name;
            while (current.parent != null && current != root)
            {
                current = current.parent;
                path = current.name + "/" + path;
            }

            return path;
        }

        private static bool Contains(string value, string pattern)
        {
            return !string.IsNullOrEmpty(value) &&
                   value.IndexOf(pattern, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool CanToggle(Component component)
        {
            if (component == null || component is Transform)
            {
                return false;
            }

            return component is Behaviour || FindEnabledProperty(component) != null;
        }

        private static void SetComponentEnabled(Component component, bool enabled)
        {
            if (component == null)
            {
                return;
            }

            if (component is Behaviour behaviour)
            {
                behaviour.enabled = enabled;
                return;
            }

            var enabledProperty = FindEnabledProperty(component);
            if (enabledProperty != null)
            {
                enabledProperty.SetValue(component, enabled, null);
            }
        }

        private static PropertyInfo FindEnabledProperty(Component component)
        {
            if (component == null)
            {
                return null;
            }

            var property = component.GetType().GetProperty("enabled", BindingFlags.Instance | BindingFlags.Public);
            return property != null && property.PropertyType == typeof(bool) && property.CanWrite
                ? property
                : null;
        }

        [Serializable]
        private sealed class ToggleTargets
        {
            [SerializeField] private GameObject[] gameObjects = new GameObject[0];
            [SerializeField] private Component[] components = new Component[0];

            public void SetEnabled(bool enabled)
            {
                for (var i = 0; i < gameObjects.Length; i++)
                {
                    if (gameObjects[i] != null)
                    {
                        gameObjects[i].SetActive(enabled);
                    }
                }

                for (var i = 0; i < components.Length; i++)
                {
                    SetComponentEnabled(components[i], enabled);
                }
            }

            public void SetComponents(List<Component> collectedComponents)
            {
                components = collectedComponents != null
                    ? collectedComponents.ToArray()
                    : new Component[0];
            }
        }
    }
}
