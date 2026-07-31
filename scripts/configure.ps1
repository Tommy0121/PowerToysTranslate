[CmdletBinding()]
param(
    [string]$ApiBaseUrl = "https://api.deepseek.com",
    [string]$Model = "deepseek-v4-flash"
)

$secureApiKey = Read-Host "请输入 DeepSeek API Key" -AsSecureString
$apiKeyPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureApiKey)
$apiKeyBytes = $null

try {
    $apiKey = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($apiKeyPointer)
    if ([string]::IsNullOrWhiteSpace($apiKey)) {
        throw "API Key 不能为空。"
    }

    $apiKeyBytes = [Text.Encoding]::UTF8.GetBytes($apiKey)
    $encryptedBytes = [Security.Cryptography.ProtectedData]::Protect(
        $apiKeyBytes,
        $null,
        [Security.Cryptography.DataProtectionScope]::CurrentUser)

    $settings = [ordered]@{
        encryptedApiKey = [Convert]::ToBase64String($encryptedBytes)
        apiBaseUrl = $ApiBaseUrl.TrimEnd('/')
        model = $Model
    }

    $settingsDirectory = Join-Path $env:LOCALAPPDATA "PowerToysRunDeepSeekTranslator"
    $settingsFile = Join-Path $settingsDirectory "settings.json"
    New-Item -ItemType Directory -Force -Path $settingsDirectory | Out-Null
    [IO.File]::WriteAllText(
        $settingsFile,
        ($settings | ConvertTo-Json),
        [Text.UTF8Encoding]::new($false))

    Write-Host "配置已保存：$settingsFile"
    Write-Host "API Key 已使用当前 Windows 用户的 DPAPI 加密。"
}
finally {
    if ($null -ne $apiKeyBytes) {
        [Array]::Clear($apiKeyBytes, 0, $apiKeyBytes.Length)
    }

    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($apiKeyPointer)
}
