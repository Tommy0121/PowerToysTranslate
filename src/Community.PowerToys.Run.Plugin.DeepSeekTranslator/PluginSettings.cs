using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Community.PowerToys.Run.Plugin.DeepSeekTranslator;

internal sealed record PluginSettings(string ApiKey, string ApiBaseUrl, string Model)
{
    public const string DefaultApiBaseUrl = "https://api.deepseek.com";
    public const string DefaultModel = "deepseek-v4-flash";
}

internal sealed record EditablePluginSettings(bool HasApiKey, string ApiBaseUrl, string Model);

internal sealed class PluginSettingsProvider
{
    private const string ApiKeyEnvironmentVariable = "DEEPSEEK_API_KEY";
    private const string SettingsDirectoryName = "PowerToysRunDeepSeekTranslator";
    private const string SettingsFileName = "settings.json";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public PluginSettingsProvider(string? settingsFilePath = null)
    {
        SettingsFilePath = settingsFilePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            SettingsDirectoryName,
            SettingsFileName);
    }

    public string SettingsFilePath { get; }

    public PluginSettings Load()
    {
        var environmentApiKey = Environment.GetEnvironmentVariable(ApiKeyEnvironmentVariable);
        var localSettings = ReadLocalSettings();

        var apiKey = !string.IsNullOrWhiteSpace(environmentApiKey)
            ? environmentApiKey.Trim()
            : DecryptApiKey(localSettings?.EncryptedApiKey);

        var apiBaseUrl = string.IsNullOrWhiteSpace(localSettings?.ApiBaseUrl)
            ? PluginSettings.DefaultApiBaseUrl
            : localSettings.ApiBaseUrl.Trim();

        var model = ResolveModel(localSettings?.Model, apiBaseUrl);

        return new PluginSettings(apiKey, apiBaseUrl, model);
    }

    public EditablePluginSettings LoadForEditing()
    {
        var localSettings = ReadLocalSettings(ignoreInvalidJson: true);
        var hasEnvironmentApiKey = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ApiKeyEnvironmentVariable));
        var apiBaseUrl = string.IsNullOrWhiteSpace(localSettings?.ApiBaseUrl)
            ? PluginSettings.DefaultApiBaseUrl
            : localSettings.ApiBaseUrl.Trim();

        return new EditablePluginSettings(
            hasEnvironmentApiKey || !string.IsNullOrWhiteSpace(localSettings?.EncryptedApiKey),
            apiBaseUrl,
            ResolveModel(localSettings?.Model, apiBaseUrl));
    }

    public void Save(string? apiKey, string apiBaseUrl, string model)
    {
        if (!Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new PluginConfigurationException("请输入有效的 HTTP 或 HTTPS API 地址。");
        }

        if (string.IsNullOrWhiteSpace(model))
        {
            throw new PluginConfigurationException("请选择模型。");
        }

        var localSettings = ReadLocalSettings(ignoreInvalidJson: true);
        var encryptedApiKey = string.IsNullOrWhiteSpace(apiKey)
            ? localSettings?.EncryptedApiKey
            : EncryptApiKey(apiKey.Trim());
        var hasEnvironmentApiKey = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ApiKeyEnvironmentVariable));

        if (!hasEnvironmentApiKey && string.IsNullOrWhiteSpace(encryptedApiKey))
        {
            throw new PluginConfigurationException("请输入 DeepSeek API Key。");
        }

        try
        {
            var settingsDirectory = Path.GetDirectoryName(SettingsFilePath)
                ?? throw new PluginConfigurationException("配置文件路径无效。");
            Directory.CreateDirectory(settingsDirectory);

            var settings = new LocalSettings
            {
                EncryptedApiKey = encryptedApiKey,
                ApiBaseUrl = apiBaseUrl.TrimEnd('/'),
                Model = model.Trim(),
            };
            File.WriteAllText(SettingsFilePath, JsonSerializer.Serialize(settings, JsonOptions), new UTF8Encoding(false));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new PluginConfigurationException("无法保存配置文件，请检查目录权限或文件占用。", exception);
        }
    }

    private LocalSettings? ReadLocalSettings(bool ignoreInvalidJson = false)
    {
        try
        {
            if (!File.Exists(SettingsFilePath))
            {
                return null;
            }

            return JsonSerializer.Deserialize<LocalSettings>(File.ReadAllText(SettingsFilePath), JsonOptions);
        }
        catch (JsonException exception)
        {
            if (ignoreInvalidJson)
            {
                return null;
            }

            throw new PluginConfigurationException("配置文件格式无效，请重新打开设置并保存。", exception);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new PluginConfigurationException("无法读取配置文件，请检查目录权限或文件占用。", exception);
        }
    }

    private static string EncryptApiKey(string apiKey)
    {
        var plainBytes = Encoding.UTF8.GetBytes(apiKey);
        try
        {
            var encryptedBytes = ProtectedData.Protect(plainBytes, null, DataProtectionScope.CurrentUser);
            try
            {
                return Convert.ToBase64String(encryptedBytes);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(encryptedBytes);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plainBytes);
        }
    }

    private static string DecryptApiKey(string? encryptedApiKey)
    {
        if (string.IsNullOrWhiteSpace(encryptedApiKey))
        {
            return string.Empty;
        }

        try
        {
            var encryptedBytes = Convert.FromBase64String(encryptedApiKey);
            var plainBytes = ProtectedData.Unprotect(encryptedBytes, null, DataProtectionScope.CurrentUser);

            try
            {
                return Encoding.UTF8.GetString(plainBytes);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plainBytes);
                CryptographicOperations.ZeroMemory(encryptedBytes);
            }
        }
        catch (Exception exception) when (exception is FormatException or CryptographicException)
        {
            throw new PluginConfigurationException("API Key 无法解密，请以当前 Windows 用户重新运行 configure.ps1。", exception);
        }
    }

    private static string ResolveModel(string? configuredModel, string apiBaseUrl)
    {
        var model = string.IsNullOrWhiteSpace(configuredModel)
            ? PluginSettings.DefaultModel
            : configuredModel.Trim();
        var normalizedApiBaseUrl = apiBaseUrl.TrimEnd('/');
        var isOfficialApi = string.Equals(normalizedApiBaseUrl, PluginSettings.DefaultApiBaseUrl, StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalizedApiBaseUrl, PluginSettings.DefaultApiBaseUrl + "/v1", StringComparison.OrdinalIgnoreCase);
        var isLegacyModel = string.Equals(model, "deepseek-chat", StringComparison.OrdinalIgnoreCase)
            || string.Equals(model, "deepseek-reasoner", StringComparison.OrdinalIgnoreCase);

        return isOfficialApi && isLegacyModel ? PluginSettings.DefaultModel : model;
    }

    private sealed class LocalSettings
    {
        public string? EncryptedApiKey { get; init; }

        public string? ApiBaseUrl { get; init; }

        public string? Model { get; init; }
    }
}

internal sealed class PluginConfigurationException : Exception
{
    public PluginConfigurationException(string message)
        : base(message)
    {
    }

    public PluginConfigurationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
