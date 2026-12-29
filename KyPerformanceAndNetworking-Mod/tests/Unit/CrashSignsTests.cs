// CrashSignsTests.cs - unit tests: only a failed graphics driver counts, and only while our drawing ran (REN-04).

using KyPerformanceAndNetworking.Features.Drawing.Domain;

namespace KyPerformanceAndNetworking.Tests.Unit;

public class CrashSignsTests
{
    [TestCase("d3d11: failed to create 2D texture [D3D error was 887a0005], device removed", true)]
    [TestCase("Present failed: DXGI_ERROR_DEVICE_HUNG", true)]
    [TestCase("D3D11: DEVICE LOST", true)]
    [TestCase("Could not allocate memory: System out of memory!", false)]
    [TestCase("12/29/2026 15:00:00: World saved", false)]
    public void TheLastLog_TellsWhetherTheDriverFailed(string line, bool expected)
    {
        Assert.That(CrashSigns.DriverFailed(true, new[] { "Loading", line, "" }), Is.EqualTo(expected));
    }

    [Test]
    public void WithoutOurMark_ItWasNotOurDrawing()
    {
        Assert.That(CrashSigns.DriverFailed(false, new[] { "device removed" }), Is.False);
        Assert.That(CrashSigns.DriverFailed(true, new string[0]), Is.False, "closed by hand, or no log");
    }
}
