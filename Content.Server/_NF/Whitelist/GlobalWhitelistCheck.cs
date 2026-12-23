using Content.Shared._NF.Whitelist;
using Robust.Shared.Network;

namespace Content.Server._NF.Whitelist;

public sealed class GlobalWhitelistCheck : IGlobalWhitelistCheck
{
    /// <inheritdoc/>
    public bool IsUserWhitelisted(NetUserId netUser)
    {
        return false; // LoneStar: global whitelisting is disabled.
    }
}
