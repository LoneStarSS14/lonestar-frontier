using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Shared._CS.SniffAndSmell;

/// <summary>
/// This defines a discrete scent that can be detected.
/// </summary>
// LoneStar: removed inert DataField attributes from this non-data-definition class.
public sealed class Scent(
    ProtoId<ScentPrototype> scentProto,
    string scentGuid)
{
    /// <summary>
    /// The proto for this scent
    /// </summary>
    public ProtoId<ScentPrototype> ScentProto = scentProto;

    /// <summary>
    /// The unique-ish ID for this scent instance
    /// </summary>
    public string ScentInstanceId = scentGuid;
}
