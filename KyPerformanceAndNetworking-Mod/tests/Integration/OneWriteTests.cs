// OneWriteTests.cs - the settings file is written once after all settings are known (C20).

using System;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using KyPerformanceAndNetworking.Tests.Common;

namespace KyPerformanceAndNetworking.Tests.Integration;

public class OneWriteTests
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private ConfigFile _file;
    private string _path;

    [SetUp]
    public void NoFileYet()
    {
        _path = Path.Combine(TestContext.CurrentContext.WorkDirectory, "one-write-test.cfg");
        File.Delete(_path);
        _file = new ConfigFile(_path, false);
    }

    [TearDown]
    public void RemoveTheFile()
    {
        File.Delete(_path);
    }

    [Test]
    public void TheFile_IsWrittenAtTheEnd_WithEverySetting()
    {
        using (Begin())
        {
            _file.Bind("A", "First", 1);
            _file.Bind("A", "Second", 2);
            Assert.That(File.Exists(_path), Is.False, "written before the end");
        }

        string text = File.ReadAllText(_path);
        Assert.That(text, Does.Contain("First = 1").And.Contain("Second = 2"));
        Assert.That(_file.SaveOnConfigSet, Is.True, "later changes are written at once again");
    }

    [Test]
    public void AnError_StillLeavesAFile()
    {
        Assert.Throws<InvalidOperationException>(() =>
        {
            using (Begin())
            {
                _file.Bind("A", "First", 1);
                throw new InvalidOperationException("a setting could not be made");
            }
        });
        Assert.That(File.ReadAllText(_path), Does.Contain("First = 1"));
        Assert.That(_file.SaveOnConfigSet, Is.True);
    }

    [Test]
    public void AFileThatIsNotWritten_StaysThatWay()
    {
        _file.SaveOnConfigSet = false;
        using (Begin())
        {
            _file.Bind("A", "First", 1);
        }

        Assert.That(File.Exists(_path), Is.False);
        Assert.That(_file.SaveOnConfigSet, Is.False);
    }

    private IDisposable Begin()
    {
        Type type = ModAssembly.Type("KyPerformanceAndNetworking.Configuration.OneWrite");
        return (IDisposable)Activator.CreateInstance(type, Any, null, new object[] { _file }, null);
    }
}
