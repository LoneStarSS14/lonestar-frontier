using Robust.Shared.Serialization;

namespace Content.Shared.Power
{
    [Serializable, NetSerializable]
    public enum PowerDeviceVisuals : byte
    {
        VisualState,
        Powered,
        BatteryPowered,
        SupplierEnabled // LoneStar
    }
    // LoneStar start
    [Serializable, NetSerializable]
    public enum PowerSupplierVisualLayers : byte
    {
        Enabled
    }
    // LoneStar end
}
