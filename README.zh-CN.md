# DeepSeek 翻译 PowerToys Run 插件

[English](README.md) | 简体中文

在 PowerToys Run 中使用 DeepSeek 翻译文本。默认情况下，中文翻译为英文，其他语言翻译为简体中文；也可以显式指定目标语言。

```text
翻译 你好
```

输入停顿后插件会请求 DeepSeek，并将译文显示在结果列表中。按回车可以复制译文。

对于没有上下文、存在多个常见译法的短词，插件会按常用程度显示最多 10 条候选结果，每条都可以单独复制。完整句子仍只显示一条完整译文。

单次输入最多支持 4000 个字符。

## 使用方法

输入 action keyword `翻译`，后面接需要翻译的文本：

```text
翻译 你好
```

如需指定目标语言，在正文前添加目标语言名称，并使用空格分隔：

```text
翻译 日文 你好
```

上例中，`日文` 表示目标语言为日文，只有 `你好` 会被翻译。`英文`、`韩文`、`法文` 等其他目标语言名称也使用相同格式。未指定目标语言时，插件仍按“中文翻译为英文，其他语言翻译为简体中文”的默认规则处理。

## 前置要求

- Windows 10 或 Windows 11
- PowerToys 0.97 或更高版本
- DeepSeek API Key
- 仅从源码构建时需要 .NET 9 SDK 或更高版本
- 运行脚本需要 PowerShell 5.1 或 PowerShell 7

## 安装

在项目根目录打开 PowerShell。

下文命令使用 PowerShell 7 的 `pwsh`。如果只安装了 Windows PowerShell 5.1，请将命令中的 `pwsh` 替换为 `powershell`。

1. 确认 PowerToys 已安装并关闭正在运行的 PowerToys。
2. 生成 x64 发布包：

   ```powershell
   pwsh -ExecutionPolicy Bypass -File .\scripts\build.ps1
   ```

   如果系统找不到 `dotnet`，使用已安装 SDK 的完整路径：

   ```powershell
   pwsh -ExecutionPolicy Bypass -File .\scripts\build.ps1 `
     -DotNet "C:\Program Files\dotnet\dotnet.exe"
   ```

3. 安装插件：

   ```powershell
   pwsh -ExecutionPolicy Bypass -File .\scripts\install.ps1
   ```

   默认安装到：

   ```text
   %LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Plugins\DeepSeekTranslator
   ```

4. 启动或重启 PowerToys，按 `Alt+Space`，输入 `翻译 你好`。

如果使用 ARM64 PowerToys，将两个脚本都追加 `-Architecture ARM64`。

## 配置 API Key

### 方法一：配置脚本（推荐）

在项目根目录运行：

```powershell
pwsh -ExecutionPolicy Bypass -File .\scripts\configure.ps1
```

脚本会以安全输入方式询问 API Key，并使用当前 Windows 用户的 DPAPI 加密保存。配置文件位置：

```text
%LOCALAPPDATA%\PowerToysRunDeepSeekTranslator\settings.json
```

默认配置为：

- API 地址：`https://api.deepseek.com`
- 模型：`deepseek-v4-flash`

也可以显式指定地址和模型：

```powershell
pwsh -ExecutionPolicy Bypass -File .\scripts\configure.ps1 `
  -ApiBaseUrl "https://api.deepseek.com" `
  -Model "deepseek-v4-pro"
```

### 方法二：PowerToys Run 设置入口

只输入 action keyword：

```text
翻译
```

在结果列表中选择“打开翻译设置”，填写 API Key、API 地址和模型并保存。

注意：`设置`、`配置` 等普通文本不会被插件占用。输入 `翻译 设置` 或 `翻译 配置` 时，它们会正常进入翻译流程。

### 方法三：环境变量

也可以设置 `DEEPSEEK_API_KEY` 环境变量：

```powershell
[Environment]::SetEnvironmentVariable(
  "DEEPSEEK_API_KEY",
  "你的 API Key",
  "User")
```

环境变量优先于配置文件。设置后重启 PowerToys。

## 模型

设置入口提供以下官方模型：

- `deepseek-v4-flash`：默认，适合日常快速翻译
- `deepseek-v4-pro`：更高能力，响应和成本可能更高

API 地址默认使用 DeepSeek 官方 OpenAI 兼容接口：

```text
POST https://api.deepseek.com/chat/completions
Authorization: Bearer <API_KEY>
```

## 测试

```powershell
dotnet test .\DeepSeekTranslator.sln -p:Platform=x64
```

## 直接测试 DeepSeek API

使用以下脚本可单独验证 API 返回内容。脚本会安全询问 API Key，默认以无示例词典模式测试“表”的多个候选译法：

```powershell
pwsh -ExecutionPolicy Bypass -File .\scripts\test-deepseek-api.ps1
```

传入其他文本或模型：

```powershell
pwsh -ExecutionPolicy Bypass -File .\scripts\test-deepseek-api.ps1 `
  -Text "文档" `
  -Model "deepseek-v4-pro"
```

如需改为普通翻译请求，追加 `-Mode Translation`。

## 常见问题

### 输入后没有结果

确认 PowerToys 已重启、API Key 已配置，并检查 API 地址是否为 `https://api.deepseek.com`。插件会在输入短暂停顿后发起请求。

### Visual Studio 找不到 `Microsoft.NET.Sdk`

在 Visual Studio 启动前确认安装了 .NET 9 SDK，并设置：

```text
DOTNET_ROOT=C:\Program Files\dotnet
DOTNET_ROOT_X64=C:\Program Files\dotnet
```

然后重新打开 Visual Studio。

### 修改代码后没有生效

重新运行 `build.ps1` 和 `install.ps1`，然后完全重启 PowerToys。可检查安装目录中的 `plugin.json` 版本号。

## 安全说明

- 配置脚本不会把 API Key 写入命令行参数。
- 配置文件中的 API Key 使用当前 Windows 用户 DPAPI 加密。
- 不要把 `settings.json`、API Key 或包含 Key 的日志提交到 Git。

## 官方文档

- [DeepSeek Chat Completions](https://api-docs.deepseek.com/api/create-chat-completion)
- [DeepSeek 模型列表](https://api-docs.deepseek.com/api/list-models)
- [DeepSeek Thinking Mode](https://api-docs.deepseek.com/guides/thinking_mode)
