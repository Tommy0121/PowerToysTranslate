# DeepSeek Translator for PowerToys Run

English | [简体中文](README.zh-CN.md)

Translate text with DeepSeek in PowerToys Run. By default, Chinese text is translated into English, while text in other languages is translated into Simplified Chinese. You can also specify a target language explicitly.

```text
翻译 你好
```

After you pause typing, the plugin sends a request to DeepSeek and displays the translation in the results list. Press Enter to copy the translation.

For short words with no context and multiple common translations, the plugin displays up to 10 candidates in order of common usage. Each candidate can be copied separately. Complete sentences still produce a single complete translation.

Each input supports up to 4,000 characters.

## Usage

Use the action keyword `翻译`, followed by the text to translate:

```text
翻译 你好
```

To choose a target language, place its Chinese language name before the source text and separate them with a space:

```text
翻译 日文 你好
```

In this example, `日文` selects Japanese as the target language and only `你好` is translated. Other target language names, such as `英文`, `韩文`, or `法文`, follow the same format. Without a target language, the plugin uses the default Chinese-to-English or other-language-to-Simplified-Chinese behavior described above.

## Requirements

- Windows 10 or Windows 11
- PowerToys 0.97 or later
- A DeepSeek API key
- .NET 9 SDK or later, only when building from source
- PowerShell 5.1 or PowerShell 7 to run the scripts

## Installation

Open PowerShell in the project root.

The commands below use PowerShell 7 (`pwsh`). If you only have Windows PowerShell 5.1 installed, replace `pwsh` with `powershell` in the commands.

1. Make sure PowerToys is installed, then exit any running PowerToys instance.
2. Build the x64 release package:

   ```powershell
   pwsh -ExecutionPolicy Bypass -File .\scripts\build.ps1
   ```

   If `dotnet` cannot be found, provide the full path to the installed SDK:

   ```powershell
   pwsh -ExecutionPolicy Bypass -File .\scripts\build.ps1 `
     -DotNet "C:\Program Files\dotnet\dotnet.exe"
   ```

3. Install the plugin:

   ```powershell
   pwsh -ExecutionPolicy Bypass -File .\scripts\install.ps1
   ```

   The default installation directory is:

   ```text
   %LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Plugins\DeepSeekTranslator
   ```

4. Start or restart PowerToys, press `Alt+Space`, and enter `翻译 你好`.

For the ARM64 version of PowerToys, append `-Architecture ARM64` to both scripts.

## Configure the API Key

### Option 1: Configuration script (recommended)

Run this command from the project root:

```powershell
pwsh -ExecutionPolicy Bypass -File .\scripts\configure.ps1
```

The script securely prompts for the API key and encrypts it with DPAPI for the current Windows user. The configuration file is stored at:

```text
%LOCALAPPDATA%\PowerToysRunDeepSeekTranslator\settings.json
```

The default configuration is:

- API base URL: `https://api.deepseek.com`
- Model: `deepseek-v4-flash`

You can also specify the base URL and model explicitly:

```powershell
pwsh -ExecutionPolicy Bypass -File .\scripts\configure.ps1 `
  -ApiBaseUrl "https://api.deepseek.com" `
  -Model "deepseek-v4-pro"
```

### Option 2: PowerToys Run settings

Enter only the action keyword:

```text
翻译
```

Select **打开翻译设置** (Open translation settings) from the results, enter the API key, API base URL, and model, then save.

Note: ordinary text such as `设置` (settings) and `配置` (configuration) is not reserved by the plugin. Entering `翻译 设置` or `翻译 配置` sends the text through the normal translation flow.

### Option 3: Environment variable

You can also set the `DEEPSEEK_API_KEY` environment variable:

```powershell
[Environment]::SetEnvironmentVariable(
  "DEEPSEEK_API_KEY",
  "your API key",
  "User")
```

The environment variable takes precedence over the configuration file. Restart PowerToys after setting it.

## Models

The settings screen provides these official models:

- `deepseek-v4-flash`: the default model, suitable for fast everyday translations
- `deepseek-v4-pro`: a more capable model that may have higher latency and cost

The API base URL defaults to DeepSeek's official OpenAI-compatible endpoint:

```text
POST https://api.deepseek.com/chat/completions
Authorization: Bearer <API_KEY>
```

## Testing

```powershell
dotnet test .\DeepSeekTranslator.sln -p:Platform=x64
```

## Test the DeepSeek API Directly

Use the following script to inspect the API response independently. It securely prompts for an API key and, by default, tests multiple translations of the Chinese character “表” without example dictionary entries:

```powershell
pwsh -ExecutionPolicy Bypass -File .\scripts\test-deepseek-api.ps1
```

To use different text or another model:

```powershell
pwsh -ExecutionPolicy Bypass -File .\scripts\test-deepseek-api.ps1 `
  -Text "文档" `
  -Model "deepseek-v4-pro"
```

Append `-Mode Translation` to send a standard translation request instead.

## Troubleshooting

### No results appear after entering text

Make sure PowerToys has been restarted, the API key is configured, and the API base URL is `https://api.deepseek.com`. The plugin sends the request after a short pause in typing.

### Visual Studio cannot find `Microsoft.NET.Sdk`

Make sure .NET 9 SDK is installed and set the following variables before starting Visual Studio:

```text
DOTNET_ROOT=C:\Program Files\dotnet
DOTNET_ROOT_X64=C:\Program Files\dotnet
```

Then reopen Visual Studio.

### Code changes do not take effect

Run `build.ps1` and `install.ps1` again, then fully restart PowerToys. You can verify the `plugin.json` version in the installation directory.

## Security

- The configuration script does not place the API key in command-line arguments.
- The API key in the configuration file is encrypted with DPAPI for the current Windows user.
- Do not commit `settings.json`, API keys, or logs containing keys to Git.

## Official Documentation

- [DeepSeek Chat Completions](https://api-docs.deepseek.com/api/create-chat-completion)
- [DeepSeek Model List](https://api-docs.deepseek.com/api/list-models)
- [DeepSeek Thinking Mode](https://api-docs.deepseek.com/guides/thinking_mode)
