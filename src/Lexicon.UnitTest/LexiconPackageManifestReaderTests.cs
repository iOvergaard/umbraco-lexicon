using Lexicon.Package;
using Moq;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace Lexicon.UnitTest;

public class LexiconPackageManifestReaderTests
{
    [Theory]
    [InlineData(RuntimeLevel.Install)]
    [InlineData(RuntimeLevel.Upgrade)]
    [InlineData(RuntimeLevel.Boot)]
    [InlineData(RuntimeLevel.BootFailed)]
    public async Task ReadPackageManifestsAsync_BeforeUmbracoRuns_ReturnsManifestWithoutReadingDictionary(RuntimeLevel level)
    {
        // The dictionary throws as it does without a database, so a read would fail the test.
        var dictionaryItemService = new Mock<IDictionaryItemService>(MockBehavior.Strict);
        var reader = new LexiconPackageManifestReader(dictionaryItemService.Object, RuntimeAt(level));

        var manifest = (await reader.ReadPackageManifestsAsync()).Single();

        Assert.Equal("Lexicon", manifest.Name);
        Assert.Empty(manifest.Extensions);
    }

    [Fact]
    public async Task ReadPackageManifestsAsync_WhenUmbracoRuns_ReturnsLocalizations()
    {
        var item = new Mock<IDictionaryItem>();
        item.Setup(i => i.ItemKey).Returns("Article_Title");
        item.Setup(i => i.Translations).Returns([Translation("en-US", "Title")]);
        var dictionaryItemService = new Mock<IDictionaryItemService>();
        dictionaryItemService.Setup(s => s.GetDescendantsAsync(null, null)).ReturnsAsync([item.Object]);
        var reader = new LexiconPackageManifestReader(dictionaryItemService.Object, RuntimeAt(RuntimeLevel.Run));

        var manifest = (await reader.ReadPackageManifestsAsync()).Single();

        var extension = Assert.Single(manifest.Extensions);
        Assert.Equal("Lexicon.Localization.en-US", ((Dictionary<string, object>)extension)["alias"]);
    }

    private static IRuntimeState RuntimeAt(RuntimeLevel level)
    {
        var runtimeState = new Mock<IRuntimeState>();
        runtimeState.Setup(r => r.Level).Returns(level);
        return runtimeState.Object;
    }

    private static IDictionaryTranslation Translation(string isoCode, string value)
    {
        var translation = new Mock<IDictionaryTranslation>();
        translation.Setup(t => t.LanguageIsoCode).Returns(isoCode);
        translation.Setup(t => t.Value).Returns(value);
        return translation.Object;
    }
}
