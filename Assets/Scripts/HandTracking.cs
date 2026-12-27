using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace MR
{
    [DisallowMultipleComponent]
    public sealed class HandTracking : MonoBehaviour
    {
        [Tooltip("Optional transform that maps XR tracking space to world space.")]
        [SerializeField] private Transform trackingSpace = null;

        private readonly List<XRHandSubsystem> subsystems = new List<XRHandSubsystem>();
        private XRHandSubsystem handSubsystem;

        private void OnDisable()
        {
            handSubsystem = null;
            subsystems.Clear();
        }

        public bool IsTracked(Handedness handedness)
        {
            return TryGetTrackedHand(handedness, out _);
        }

        /// <summary>
        /// Gets a joint pose in XR tracking space.
        /// </summary>
        public bool TryGetJointPose(Handedness handedness, XRHandJointID jointId, out Pose pose)
        {
            pose = Pose.identity;
            if (jointId < XRHandJointID.BeginMarker || jointId >= XRHandJointID.EndMarker)
                return false;

            if (!TryGetTrackedHand(handedness, out XRHand hand))
                return false;

            return hand.GetJoint(jointId).TryGetPose(out pose);
        }

        /// <summary>
        /// Gets a joint pose relative to the scene's world origin.
        /// </summary>
        public bool TryGetWorldJointPose(Handedness handedness, XRHandJointID jointId, out Pose pose)
        {
            pose = Pose.identity;
            if (trackingSpace == null || !TryGetJointPose(handedness, jointId, out Pose localPose))
                return false;

            pose = new Pose(
                trackingSpace.TransformPoint(localPose.position),
                trackingSpace.rotation * localPose.rotation);
            return true;
        }

        private bool TryGetTrackedHand(Handedness handedness, out XRHand hand)
        {
            hand = default;
            if (!isActiveAndEnabled || (handedness != Handedness.Left && handedness != Handedness.Right))
                return false;

            if (handSubsystem == null || !handSubsystem.running)
            {
                handSubsystem = null;
                SubsystemManager.GetSubsystems(subsystems);
                foreach (XRHandSubsystem subsystem in subsystems)
                {
                    if (!subsystem.running)
                        continue;

                    handSubsystem = subsystem;
                    break;
                }
            }

            if (handSubsystem == null)
                return false;

            hand = handedness == Handedness.Left ? handSubsystem.leftHand : handSubsystem.rightHand;
            return hand.isTracked;
        }
    }
}
