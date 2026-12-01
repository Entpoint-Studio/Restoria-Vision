using System;
using UnityEngine;
using UnityEngine.XR.Hands;

public interface IHandPoseService
{
    bool IsLeftHandTracked { get; }
    bool IsRightHandTracked { get; }

    event Action<XRHand> OnLeftHandUpdated;
    event Action<XRHand> OnRightHandUpdated;

    bool TryGetJointPose(Handedness handedness, XRHandJointID jointId, out Pose worldPose);
}