// FarMarkRulesTests.cs - unit tests: only what is surely wrong is changed in a saved world (FIX-30).

using KyPerformanceAndNetworking.Features.Gameplay.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class FarMarkRulesTests
{
    [TestCase(true, false, false, true, TestName = "Marked_KindIsNot_IsWrong")]
    [TestCase(true, true, false, false, TestName = "Marked_KindIsToo_IsRight")]
    [TestCase(false, false, false, false, TestName = "NotMarked_IsRight")]
    [TestCase(false, true, false, false, TestName = "MarkIsMissing_IsLeftAlone")]
    [TestCase(true, null, false, false, TestName = "KindOfAMissingMod_IsLeftAlone")]
    [TestCase(true, false, true, false, TestName = "AnotherPlayerCares_IsLeftAlone")]
    public void IsWrong(bool marked, bool? kindHasMark, bool othersCare, bool expected)
    {
        Assert.That(FarMarkRules.IsWrong(marked, kindHasMark, othersCare), Is.EqualTo(expected));
    }
}
