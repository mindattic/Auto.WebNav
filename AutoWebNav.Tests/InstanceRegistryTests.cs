using System.Text.Json;
using NUnit.Framework;
using AutoWebNav;

namespace AutoWebNav.Tests;

[TestFixture]
public class InstanceRegistryTests
{
    // tools/awn-observe.mjs reads these exact keys out of this folder; it is how an app that hosts its
    // pages without WebView2 is found at all.
    [Test]
    public void Register_WritesTheEntryObserversRead_AndDisposeRemovesIt()
    {
        var registry = new InstanceRegistry("AwnRegistryTest");
        try
        {
            registry.Register("panel", 9373);
            registry.Register("board", 9373);
            registry.Unregister("panel");

            using var entry = JsonDocument.Parse(File.ReadAllText(registry.RegistryFile));
            var root = entry.RootElement;
            Assert.Multiple(() =>
            {
                Assert.That(root.GetProperty("app").GetString(), Is.EqualTo("AwnRegistryTest"));
                Assert.That(root.GetProperty("pid").GetInt32(), Is.EqualTo(Environment.ProcessId));
                Assert.That(root.GetProperty("panes").GetProperty("board").GetInt32(), Is.EqualTo(9373));
                Assert.That(root.GetProperty("panes").TryGetProperty("panel", out _), Is.False);
            });
        }
        finally { registry.Dispose(); }
        Assert.That(File.Exists(registry.RegistryFile), Is.False);
    }
}
