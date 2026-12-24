// FakePatchPart.cs - a patch for the unit tests that writes down what happens to it and can refuse.

using System.Collections.Generic;
using KyPerformanceAndNetworking.Features.Foundation.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

internal sealed class FakePatchPart : IPatchPart
{
    private readonly List<string> _diary;

    internal FakePatchPart(string name, List<string> diary)
    {
        Name = name;
        _diary = diary;
        Methods = new[] { $"Game.{name}" };
    }

    internal bool Fits { get; set; } = true;

    internal bool ComesOff { get; set; } = true;

    internal string Rival { get; set; }

    public string Name { get; }

    public IReadOnlyList<string> Methods { get; }

    public bool Attach()
    {
        _diary.Add($"+{Name}");
        return Fits;
    }

    public bool Detach()
    {
        _diary.Add($"-{Name}");
        return ComesOff;
    }

    public string FindRival()
    {
        return Rival;
    }
}
