using System.Text.Json;
using NUnit.Framework;
using AutoWebNav;

namespace AutoWebNav.Tests;

[TestFixture]
public class WebNavJsonTests
{
    // fingerprint.js and resolver.js read these exact keys; a naming-policy change breaks every
    // resolve silently (the page just never finds anything), so pin the wire shape here.
    [Test]
    public void Fingerprint_SerializesWithTheKeysThePageScriptsRead()
    {
        var json = JsonSerializer.Serialize(new ElementFingerprint
        {
            Tag = "button", XPath = "/html/body/button", CssSelector = "#go", AriaLabel = "Go",
        }, WebNavJson.Options);

        Assert.Multiple(() =>
        {
            Assert.That(json, Does.Contain("\"xPath\""));
            Assert.That(json, Does.Contain("\"cssSelector\""));
            Assert.That(json, Does.Contain("\"ariaLabel\""));
            Assert.That(json, Does.Not.Contain("\"nameAttr\""), "nulls are omitted");
        });
    }

    [Test]
    public void DocumentStartBundle_ContainsEveryToolkitScript()
    {
        Assert.Multiple(() =>
        {
            foreach (var part in new[] { ToolkitScripts.ClosedRootsJs, ToolkitScripts.StabilityJs,
                         ToolkitScripts.FingerprintJs, ToolkitScripts.ResolverJs, ToolkitScripts.FramesJs,
                         ToolkitScripts.ActJs, ToolkitScripts.HarvestJs })
            {
                Assert.That(part, Is.Not.Empty);
                Assert.That(ToolkitScripts.DocumentStartJs, Does.Contain(part));
            }
        });
    }

    // Both scripts listen on document in the capture phase, where the first listener added runs
    // first. Recorder first would write a harvest pick down as an ordinary click.
    [Test]
    public void RecorderBundle_PutsPickingAheadOfRecording()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ToolkitScripts.RecorderJs, Does.StartWith(ToolkitScripts.PickJs));
            Assert.That(ToolkitScripts.RecorderJs[ToolkitScripts.PickJs.Length..],
                Does.Contain("clients.recorder").And.Not.Contain("__automataPick"));
        });
    }

    // The bridge routes a request to the client named by its op. A client that lost its registration
    // is a question a frame silently never answers.
    [Test]
    public void FrameBridge_CarriesNoFeature_AndEveryFeatureRegistersItsOwnClient()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ToolkitScripts.ResolverJs, Does.Contain("clients.resolve = "));
            Assert.That(ToolkitScripts.ActJs, Does.Contain("clients.act = "));
            Assert.That(ToolkitScripts.HarvestJs, Does.Contain("clients.call = "));
            foreach (var feature in new[] { "__automataResolveLocal", "__automataLastResolved", "__automataHarvest", "new Function" })
                Assert.That(ToolkitScripts.FramesJs, Does.Not.Contain(feature));
        });
    }
}
