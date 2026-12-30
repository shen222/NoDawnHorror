using UnityEngine;

// Uses the same baked right-hand meshes as the player's inventory inspection.
internal sealed class MorgueSearchHand
{
    public Transform Wrist { get; private set; }

    internal bool Build(Transform parent)
    {
        var asset = Resources.Load<GameObject>("Inspection/Hands");
        var prefab = asset != null ? asset.GetComponent<InspectionViewModel>() : null;
        if (prefab == null || prefab.rightHand == null) return false;
        Wrist = new GameObject("Officer's search hand").transform;
        Wrist.SetParent(parent, false);
        int parts = 0;
        foreach (var filter in prefab.rightHand.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.name.StartsWith("glock_", System.StringComparison.OrdinalIgnoreCase) ||
                filter.sharedMesh == null || !filter.TryGetComponent<MeshRenderer>(out var source)) continue;

            var part = new GameObject(filter.name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(Wrist, false);
            part.GetComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = source.sharedMaterials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            parts++;
        }
        if (parts > 0) return true;
        Release();
        return false;
    }

    internal void Release()
    {
        if (Wrist != null) Object.Destroy(Wrist.gameObject);
        Wrist = null;
    }
}
