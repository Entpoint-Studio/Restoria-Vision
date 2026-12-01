using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Hands;
using VContainer;

public class HandPoseDebugger : MonoBehaviour
{
    [Header("Debug UI")]
    [SerializeField] private TMP_Text _debugText;

    [Header("Debug Settings")]
    [SerializeField] private XRHandJointID _targetJoint = XRHandJointID.IndexTip;
    [SerializeField] private float _updateInterval = 0.1f;

    private IHandPoseService _handPoseService;
    private readonly StringBuilder _sb = new();
    private float _nextUpdateTime;

    [Inject]
    public void Construct(IHandPoseService handPoseService)
    {
        _handPoseService = handPoseService;
    }

    private void Start()
    {
        if (_handPoseService == null)
        {
            SetText("<color=red>ERROR: IHandPoseService NULL!</color>\nCek Auto Inject Game Objects di LifetimeScope.");
        }
    }

    private void Update()
    {
        if (_handPoseService == null || _debugText == null) return;
        if (Time.time < _nextUpdateTime) return;

        _nextUpdateTime = Time.time + _updateInterval;

        _sb.Clear();
        _sb.AppendLine($"<b>Hand Pose Debug ({_targetJoint})</b>");
        _sb.AppendLine("-----------------------------");

        AppendHandInfo(Handedness.Left, _handPoseService.IsLeftHandTracked);
        _sb.AppendLine();
        AppendHandInfo(Handedness.Right, _handPoseService.IsRightHandTracked);

        _debugText.text = _sb.ToString();
    }

    private void AppendHandInfo(Handedness side, bool isTracked)
    {
        string status = isTracked ? "<color=green>TRACKED</color>" : "<color=red>NOT TRACKED</color>";
        _sb.AppendLine($"<b>{side} Hand:</b> {status}");

        if (isTracked && _handPoseService.TryGetJointPose(side, _targetJoint, out Pose pose))
        {
            _sb.AppendLine($"Pos: {pose.position:F3}");
            _sb.AppendLine($"Rot: {pose.rotation.eulerAngles:F1}");
        }
        else
        {
            _sb.AppendLine("Pos: -");
            _sb.AppendLine("Rot: -");
        }
    }

    private void SetText(string message)
    {
        if (_debugText != null)
            _debugText.text = message;
        else
            Debug.LogError(message);
    }
}