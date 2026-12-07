using UnityEngine;

public sealed class TorchPickup : PickupItem
{
    public Light beam;
    protected override string DefaultName => "懐中電灯";

    protected override bool GiveTo(TankControls player, out string message)
    {
        message = "";
        if (player.TryGetComponent<PlayerTorch>(out _))
        {
            message = "すでに懐中電灯を持っている。";
            return false;
        }
        if (!previewModel || !beam || !beam.transform.IsChildOf(previewModel)) return false;
        var torch = player.gameObject.AddComponent<PlayerTorch>();
        torch.Equip(previewModel, beam);
        return true;
    }
}
