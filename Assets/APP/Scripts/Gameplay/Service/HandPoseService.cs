using System;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Hands;
using VContainer.Unity;

public class HandPoseService : IHandPoseService, ITickable, IDisposable
{
    private readonly XROrigin _xrOrigin;
    private readonly List<XRHandSubsystem> _subsystems = new();
    private XRHandSubsystem _handSubsystem;

    public bool IsLeftHandTracked => _handSubsystem != null && _handSubsystem.leftHand.isTracked;
    public bool IsRightHandTracked => _handSubsystem != null && _handSubsystem.rightHand.isTracked;

    public event Action<XRHand> OnLeftHandUpdated;
    public event Action<XRHand> OnRightHandUpdated;

    // XROrigin opsional, berguna untuk konversi ke World Space
    public HandPoseService(XROrigin xrOrigin = null)
    {
        _xrOrigin = xrOrigin;
    }

    public void Tick()
    {
        if (_handSubsystem != null) return;

        SubsystemManager.GetSubsystems(_subsystems);
        if (_subsystems.Count > 0 && _subsystems[0].running)
        {
            _handSubsystem = _subsystems[0];
            _handSubsystem.updatedHands += HandleUpdatedHands;
        }
    }

    private void HandleUpdatedHands(
        XRHandSubsystem subsystem,
        XRHandSubsystem.UpdateSuccessFlags flags,
        XRHandSubsystem.UpdateType updateType)
    {
        if (updateType != XRHandSubsystem.UpdateType.Dynamic) return;

        if (subsystem.leftHand.isTracked)
            OnLeftHandUpdated?.Invoke(subsystem.leftHand);

        if (subsystem.rightHand.isTracked)
            OnRightHandUpdated?.Invoke(subsystem.rightHand);
    }

    public bool TryGetJointPose(Handedness handedness, XRHandJointID jointId, out Pose worldPose)
    {
        worldPose = Pose.identity;
        if (_handSubsystem == null) return false;

        XRHand hand = handedness == Handedness.Left
            ? _handSubsystem.leftHand
            : _handSubsystem.rightHand;

        if (!hand.isTracked) return false;

        XRHandJoint joint = hand.GetJoint(jointId);
        if (!joint.TryGetPose(out Pose localPose)) return false;

        if (_xrOrigin != null)
        {
            Transform origin = _xrOrigin.transform;
            worldPose = new Pose(
                origin.TransformPoint(localPose.position),
                origin.rotation * localPose.rotation
            );
        }
        else
        {
            worldPose = localPose;
        }

        return true;
    }

    public void Dispose()
    {
        if (_handSubsystem != null)
        {
            _handSubsystem.updatedHands -= HandleUpdatedHands;
            _handSubsystem = null;
        }
    }
}