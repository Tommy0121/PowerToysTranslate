using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Community.PowerToys.Run.Plugin.DeepSeekTranslator.Tests;

[TestClass]
public sealed class PluginSettingsProviderTests
{
    [TestMethod]
    public void Save_ThenLoad_RoundTripsEncryptedApiKeyAndModel()
    {
        var settingsFile = Path.Combine(Path.GetTempPath(), $"deepseek-translator-{Guid.NewGuid():N}", "settings.json");
        try
        {
            var provider = new PluginSettingsProvider(settingsFile);

            provider.Save("secret-key", "https://api.deepseek.com/", "deepseek-v4-flash");
            var settings = provider.Load();

            Assert.AreEqual("secret-key", settings.ApiKey);
            Assert.AreEqual("https://api.deepseek.com", settings.ApiBaseUrl);
            Assert.AreEqual("deepseek-v4-flash", settings.Model);
            Assert.IsFalse(File.ReadAllText(settingsFile).Contains("secret-key", StringComparison.Ordinal));
        }
        finally
        {
            var directory = Path.GetDirectoryName(settingsFile);
            if (directory is not null && Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [TestMethod]
    public void Load_WithLegacyOfficialModel_UsesCurrentDefaultModel()
    {
        var settingsFile = Path.Combine(Path.GetTempPath(), $"deepseek-translator-{Guid.NewGuid():N}", "settings.json");
        try
        {
            var provider = new PluginSettingsProvider(settingsFile);
            provider.Save("secret-key", "https://api.deepseek.com", "deepseek-chat");

            var settings = provider.Load();

            Assert.AreEqual(PluginSettings.DefaultModel, settings.Model);
            Assert.AreEqual(PluginSettings.DefaultModel, provider.LoadForEditing().Model);
        }
        finally
        {
            var directory = Path.GetDirectoryName(settingsFile);
            if (directory is not null && Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [TestMethod]
    public void Load_WithCustomApiAndLegacyNamedModel_PreservesModel()
    {
        var settingsFile = Path.Combine(Path.GetTempPath(), $"deepseek-translator-{Guid.NewGuid():N}", "settings.json");
        try
        {
            var provider = new PluginSettingsProvider(settingsFile);
            provider.Save("secret-key", "https://example.com/v1", "deepseek-chat");

            var settings = provider.Load();

            Assert.AreEqual("deepseek-chat", settings.Model);
        }
        finally
        {
            var directory = Path.GetDirectoryName(settingsFile);
            if (directory is not null && Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }
}
