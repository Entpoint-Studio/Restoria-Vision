using UnityEngine;

public interface IToolBrush
{
    Texture2D GetBrush { get; }
    float BrushScale { get; }
    float BrushStrength { get; }
    Color BrushColor { get; }
    Transform BrushTransform { get; }
    float BrushDepth { get; }
}