// BlockState.cs - What is a block of buildings made of now? (REN-36)

namespace KyPerformanceAndNetworking.Features.Drawing.Domain;

/// <summary>What is a block of buildings made of now (REN-36)?</summary>
internal enum BlockState
{
    /// <summary>Only a mesh: its pieces are known, but no object is made of them.</summary>
    Held,

    /// <summary>Its pieces are being made; until all of them stand there the mesh stays.</summary>
    Coming,

    /// <summary>All of its pieces stand there.</summary>
    Real
}
