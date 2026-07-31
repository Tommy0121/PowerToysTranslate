using Microsoft.VisualStudio.TestTools.UnitTesting;
using Wox.Plugin;

namespace Community.PowerToys.Run.Plugin.DeepSeekTranslator.Tests;

[TestClass]
public sealed class MainTests
{
    [TestMethod]
    public void Query_WithEmptySearch_ReturnsUsageHint()
    {
        using var plugin = new Main();

        var results = plugin.Query(new Query("翻译 ", "翻译"));

        Assert.HasCount(2, results);
        Assert.AreEqual("输入要翻译的内容", results[0].Title);
        Assert.AreEqual("打开翻译设置", results[1].Title);
        Assert.IsNotNull(results[1].Action);
    }

    [TestMethod]
    public void Query_BeforeDelayedExecution_ReturnsLoadingState()
    {
        using var plugin = new Main();

        var results = plugin.Query(new Query("翻译 你好", "翻译"));

        Assert.HasCount(1, results);
        Assert.AreEqual("正在翻译…", results[0].Title);
        Assert.AreEqual("输入停顿后将调用 DeepSeek", results[0].SubTitle);
    }

    [TestMethod]
    [DataRow("翻译 设置")]
    [DataRow("翻译 配置")]
    public void Query_WithFormerSettingsWords_ReturnsLoadingState(string rawQuery)
    {
        using var plugin = new Main();

        var results = plugin.Query(new Query(rawQuery, "翻译"));

        Assert.HasCount(1, results);
        Assert.AreEqual("正在翻译…", results[0].Title);
    }

    [TestMethod]
    public void SplitTranslationCandidates_ReturnsSeparateShortWordAlternatives()
    {
        var candidates = Main.SplitTranslationCandidates("笔记本", "notebook\nlaptop");

        CollectionAssert.AreEqual(new[] { "notebook", "laptop" }, candidates.ToArray());
    }

    [TestMethod]
    public void SplitTranslationCandidates_PreservesMultilineSourceTranslation()
    {
        var translation = "Line one\nLine two";

        var candidates = Main.SplitTranslationCandidates("第一行\n第二行", translation);

        CollectionAssert.AreEqual(new[] { translation }, candidates.ToArray());
    }

    [TestMethod]
    public void SplitTranslationCandidates_LimitsResultsToTen()
    {
        var translation = string.Join('\n', Enumerable.Range(1, 12).Select(index => $"candidate {index}"));

        var candidates = Main.SplitTranslationCandidates("行", translation);

        Assert.HasCount(10, candidates);
        Assert.AreEqual("candidate 1", candidates[0]);
        Assert.AreEqual("candidate 10", candidates[9]);
    }
}
