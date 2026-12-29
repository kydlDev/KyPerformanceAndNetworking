// ExactlyTests.cs - unit tests: a kept number is the same only when nothing at all changed (FND-01).

using System;
using FsCheck;
using KyPerformanceAndNetworking.Features.Foundation.Domain;
using KyPerformanceAndNetworking.Tests.Common;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class ExactlyTests
{
    [Test]
    public void Same_IsTheAnswerOfEquals_ForEveryNumber()
    {
        Props.Check(Prop.ForAll(Props.AnyFiniteFloat().ToArbitrary(), Props.AnyFiniteFloat().ToArbitrary(),
            (one, other) => Exactly.Same(one, one) && Exactly.Same(one, other).Equals(Equals(one, other)) &&
                            Exactly.Same((double)one, other).Equals(Equals((double)one, (double)other))));
    }

    [Test]
    public void Same_TheNextNumberIsAnotherOne_AndNoNumberIsTheSameAsItself()
    {
        int bits = BitConverter.ToInt32(BitConverter.GetBytes(1f), 0);
        float next = BitConverter.ToSingle(BitConverter.GetBytes(bits + 1), 0);
        Assert.That(Exactly.Same(1f, next), Is.False);
        Assert.That(Exactly.Same(float.NaN, float.NaN), Is.True);
        Assert.That(Exactly.Same(double.NaN, double.NaN), Is.True);
        Assert.That(Exactly.Same(0f, -0f), Is.True);
    }
}
