using System;
using UnityEngine;

// Resolves a surface at the instant the walk or run animation plants a foot.
internal sealed class PlayerFootstepSurfaces
{
    private readonly AudioClip grass = Resources.Load<AudioClip>("Footsteps/GrassStep");
    private readonly AudioClip concrete = Resources.Load<AudioClip>("Footsteps/ConcreteStep");
    private readonly AudioClip metal = Resources.Load<AudioClip>("Footsteps/MetalStep");
    private readonly RaycastHit[] contacts = new RaycastHit[12];
    private readonly Transform bloodPool;

    internal PlayerFootstepSurfaces(Transform player)
    {
        foreach (var elevator in UnityEngine.Object.FindObjectsByType<BloodPoolElevator>(FindObjectsSortMode.None))
        {
            if (elevator.gameObject.scene != player.gameObject.scene) continue;
            bloodPool = elevator.transform.parent;
            break;
        }
    }

    internal AudioClip ClipUnderFoot(CharacterController controller)
    {
        if (controller == null || !controller.enabled) return null;
        Bounds bounds = controller.bounds;
        Vector3 origin = bounds.center;
        origin.y = bounds.min.y + .28f;
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, contacts, .8f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        float nearest = float.PositiveInfinity;
        Collider floor = null;
        Vector3 point = default;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = contacts[i];
            if (hit.distance >= nearest || hit.normal.y < .45f ||
                hit.collider.transform.IsChildOf(controller.transform)) continue;
            nearest = hit.distance;
            floor = hit.collider;
            point = hit.point;
        }
        if (floor == null) return null;

        AudioClip material = MatchSurface(floor.sharedMaterial != null ? floor.sharedMaterial.name : null);
        if (material != null) return material;
        for (Transform part = floor.transform; part != null; part = part.parent)
        {
            if (part == bloodPool || Has(part.name, "Bloodpool")) return metal;
            AudioClip named = MatchSurface(part.name);
            if (named != null) return named;
        }

        if (floor is TerrainCollider terrain && terrain.terrainData != null)
        {
            TerrainData data = terrain.terrainData;
            Vector3 local = point - terrain.transform.position;
            int x = Mathf.Clamp(Mathf.FloorToInt(local.x / data.size.x * data.alphamapWidth), 0, data.alphamapWidth - 1);
            int z = Mathf.Clamp(Mathf.FloorToInt(local.z / data.size.z * data.alphamapHeight), 0, data.alphamapHeight - 1);
            if (data.alphamapLayers == 0) return grass;
            float[,,] weights = data.GetAlphamaps(x, z, 1, 1);
            int layer = 0;
            for (int i = 1; i < weights.GetLength(2); i++)
                if (weights[0, 0, i] > weights[0, 0, layer]) layer = i;
            TerrainLayer painted = data.terrainLayers[layer];
            if (painted != null)
            {
                AudioClip surface = MatchSurface(painted.name) ??
                    MatchSurface(painted.diffuseTexture != null ? painted.diffuseTexture.name : null);
                if (surface != null) return surface;
            }
            return grass;
        }
        return concrete;
    }

    private AudioClip MatchSurface(string name)
    {
        if (Has(name, "metal") || Has(name, "steel") || Has(name, "grating")) return metal;
        if (Has(name, "grass") || Has(name, "lawn") || Has(name, "soil") || Has(name, "dirt")) return grass;
        if (Has(name, "concrete") || Has(name, "road") || Has(name, "asphalt") ||
            Has(name, "sidewalk") || Has(name, "rock")) return concrete;
        return null;
    }

    private static bool Has(string name, string pattern) =>
        name != null && name.IndexOf(pattern, StringComparison.OrdinalIgnoreCase) >= 0;
}
