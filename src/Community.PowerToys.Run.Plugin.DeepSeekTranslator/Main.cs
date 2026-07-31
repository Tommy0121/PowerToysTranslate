using System.Net.Http;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using ManagedCommon;
using Wox.Plugin;

namespace Community.PowerToys.Run.Plugin.DeepSeekTranslator;

public sealed class Main : IPlugin, IDelayedExecutionPlugin, IContextMenu, IDisposable
{
    public static string PluginID => "5E0F4A438A394AE1AEBE2F621745F07C";

    public string Name => "DeepSeek 翻译";

    public string Description => "输入文本，通过 DeepSeek 自动中英互译";

    private readonly HttpClient _httpClient;
    private readonly DeepSeekClient _deepSeekClient;
    private readonly PluginSettingsProvider _settingsProvider = new();
    private readonly RequestTracker _requestTracker = new();
    private PluginInitContext? _context;
    private string _iconPath = "Images/translator.dark.png";
    private int _disposeStarted;
    private int _httpClientDisposed;

    public Main()
    {
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(20),
        };
        _deepSeekClient = new DeepSeekClient(_httpClient);
    }

    public List<Result> Query(Query query)
    {
        return Query(query, delayedExecution: false);
    }

    public List<Result> Query(Query query, bool delayedExecution)
    {
        ArgumentNullException.ThrowIfNull(query);

        var sourceText = query.Search.Trim();
        if (string.IsNullOrEmpty(sourceText))
        {
            CancelActiveRequest();
            return
            [
                CreateInformationResult("输入要翻译的内容", "示例：翻译 你好"),
                CreateSettingsResult("打开翻译设置", "配置 API Key、API 地址和模型"),
            ];
        }

        if (sourceText.Length > 4000)
        {
            CancelActiveRequest();
            return [CreateInformationResult("文本过长", "当前最多支持 4000 个字符")];
        }

        if (!delayedExecution)
        {
            CancelActiveRequest();
            return [CreateInformationResult("正在翻译…", "输入停顿后将调用 DeepSeek")];
        }

        PluginSettings settings;
        try
        {
            settings = _settingsProvider.Load();
        }
        catch (PluginConfigurationException exception)
        {
            return [CreateSettingsResult("DeepSeek 配置无效", exception.Message)];
        }

        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            return [CreateSettingsResult("请先配置 DeepSeek API Key", "回车打开安全设置")];
        }

        var request = _requestTracker.BeginRequest();
        if (request is null)
        {
            return [];
        }

        try
        {
            var translation = _deepSeekClient
                .TranslateAsync(sourceText, settings, request.Token)
                .GetAwaiter()
                .GetResult();

            if (request.IsCancellationRequested)
            {
                return [];
            }

            return CreateTranslationResults(sourceText, translation);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested)
        {
            return [];
        }
        catch (OperationCanceledException)
        {
            return [CreateInformationResult("翻译超时", "DeepSeek 在 20 秒内没有返回结果。")];
        }
        catch (TranslationException exception)
        {
            return [CreateInformationResult("翻译失败", exception.Message)];
        }
        catch (HttpRequestException)
        {
            return [CreateInformationResult("翻译失败", "无法连接 DeepSeek，请检查网络。")];
        }
        catch (ObjectDisposedException) when (Volatile.Read(ref _disposeStarted) != 0)
        {
            return [];
        }
        finally
        {
            if (_requestTracker.Complete(request))
            {
                DisposeHttpClient();
            }
        }
    }

    public void Init(PluginInitContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _context.API.ThemeChanged += OnThemeChanged;
        UpdateIconPath(_context.API.GetCurrentTheme());
    }

    public List<ContextMenuResult> LoadContextMenus(Result selectedResult)
    {
        if (selectedResult.ContextData is not string translation)
        {
            return [];
        }

        return
        [
            new ContextMenuResult
            {
                PluginName = Name,
                Title = "复制译文 (Ctrl+C)",
                Glyph = "\xE8C8",
                FontFamily = "Segoe Fluent Icons,Segoe MDL2 Assets",
                AcceleratorKey = Key.C,
                AcceleratorModifiers = ModifierKeys.Control,
                Action = _ => CopyToClipboard(translation),
            },
        ];
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposeStarted, 1) != 0)
        {
            return;
        }

        if (_context?.API is not null)
        {
            _context.API.ThemeChanged -= OnThemeChanged;
        }

        if (_requestTracker.CancelAllAndMarkDisposed())
        {
            DisposeHttpClient();
        }

        GC.SuppressFinalize(this);
    }

    private List<Result> CreateTranslationResults(string sourceText, string translation)
    {
        return SplitTranslationCandidates(sourceText, translation)
            .Select(candidate => CreateTranslationResult(sourceText, candidate))
            .ToList();
    }

    internal static IReadOnlyList<string> SplitTranslationCandidates(string sourceText, string translation)
    {
        if (sourceText.Contains('\n') || sourceText.Contains('\r'))
        {
            return [translation];
        }

        var lines = translation
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (sourceText.Length <= 80 && lines.Length >= 2)
        {
            return lines.Take(10).ToArray();
        }

        if (!sourceText.Contains('/') && translation.Contains(" / ", StringComparison.Ordinal))
        {
            var slashCandidates = translation
                .Split(" / ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (sourceText.Length <= 80 && slashCandidates.Length >= 2)
            {
                return slashCandidates.Take(10).ToArray();
            }
        }

        return [translation];
    }

    private Result CreateTranslationResult(string sourceText, string translation)
    {
        return new Result
        {
            Title = translation,
            SubTitle = "回车复制译文",
            QueryTextDisplay = sourceText,
            IcoPath = _iconPath,
            ToolTipData = new ToolTipData("DeepSeek 翻译", translation),
            ContextData = translation,
            Action = _ => CopyToClipboard(translation),
        };
    }

    private Result CreateInformationResult(string title, string subTitle)
    {
        return new Result
        {
            Title = title,
            SubTitle = subTitle,
            IcoPath = _iconPath,
        };
    }

    private Result CreateSettingsResult(string title, string subTitle)
    {
        return new Result
        {
            Title = title,
            SubTitle = subTitle,
            IcoPath = _iconPath,
            Action = _ => OpenSettings(),
        };
    }

    private bool OpenSettings()
    {
        try
        {
            var window = new TranslationSettingsWindow(_settingsProvider);
            if (window.ShowDialog() == true)
            {
                _context?.API.ShowMsg(Name, "配置已保存");
            }
        }
        catch (PluginConfigurationException exception)
        {
            _context?.API.ShowMsg(Name, exception.Message);
        }

        return true;
    }

    private bool CopyToClipboard(string text)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                Clipboard.SetDataObject(text);
                return true;
            }
            catch (ExternalException) when (attempt < 2)
            {
                Thread.Sleep(40);
            }
            catch (ExternalException)
            {
                _context?.API.ShowMsg(Name, "剪贴板暂时不可用，请重试。");
                return false;
            }
        }

        return false;
    }

    private void CancelActiveRequest()
    {
        _requestTracker.CancelActive();
    }

    private void DisposeHttpClient()
    {
        if (Interlocked.Exchange(ref _httpClientDisposed, 1) == 0)
        {
            _httpClient.Dispose();
        }
    }

    private void OnThemeChanged(Theme currentTheme, Theme newTheme)
    {
        UpdateIconPath(newTheme);
    }

    private void UpdateIconPath(Theme theme)
    {
        _iconPath = theme is Theme.Light or Theme.HighContrastWhite
            ? "Images/translator.light.png"
            : "Images/translator.dark.png";
    }
}
