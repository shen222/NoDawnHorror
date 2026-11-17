using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BloodPoolFrontWallPreview : MonoBehaviour
{
    [Serializable]
    public struct ViewPart
    {
        public MeshRenderer source;
        public Mesh replacement; // Null hides this part in the cutaway.
        public Mesh fullMesh;
    }

    [HideInInspector] public ViewPart[] parts = Array.Empty<ViewPart>();
}
