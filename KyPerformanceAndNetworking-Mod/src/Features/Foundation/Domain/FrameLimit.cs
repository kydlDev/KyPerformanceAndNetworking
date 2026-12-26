// FrameLimit.cs - The part of the PC that sets the frame rate (FND-09).

namespace KyPerformanceAndNetworking.Features.Foundation.Domain;

/// <summary>The part of the PC that sets the frame rate (FND-09).</summary>
internal enum FrameLimit
{
    /// <summary>The engine gives no times.</summary>
    Unknown,

    /// <summary>The game's own calculations on its main thread.</summary>
    MainThread,

    /// <summary>The thread that sends the picture to the graphics card.</summary>
    RenderThread,

    /// <summary>The graphics card.</summary>
    GraphicsCard,

    /// <summary>Screen sync or a frame limit: there is time to spare.</summary>
    FrameCap,

    /// <summary>The collector of unused memory stopped the game.</summary>
    GarbageCollection,

    /// <summary>The main thread waits for the picture: the graphics card, or the thread that feeds it.</summary>
    Picture
}
