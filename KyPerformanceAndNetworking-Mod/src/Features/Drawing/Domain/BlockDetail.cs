// BlockDetail.cs - Which models of its pieces is a block made of? (REN-02)

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>Which models of its pieces is a block made of (REN-02)?</summary>
internal enum BlockDetail
{
    /// <summary>The finest, good enough beside the player.</summary>
    Fine,

    /// <summary>Those the game shows from about 30 metres.</summary>
    Middle,

    /// <summary>Those the game shows from about 80 metres; they need half of the memory or less.</summary>
    Coarse
}
