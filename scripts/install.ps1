[CmdletBinding()]
param(
    [ValidateSet("x64", "ARM64")]
    [string]$Architecture = "x64"
)

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$source = Join-Path $repositoryRoot "artifacts\DeepSeekTranslator-$Architecture"
$pluginRoot = Join-Path $env:LOCALAPPDATA "Microsoft\PowerToys\PowerToys Run\Plugins"
$destination = Join-Path $pluginRoot "DeepSeekTranslator"

if (-not (Test-Path -LiteralPath (Join-Path $source "plugin.json"))) {
    throw "没有找到构建产物，请先运行 scripts\build.ps1。"
}

New-Item -ItemType Directory -Force -Path $destination | Out-Null
Copy-Item -Path (Join-Path $source "*") -Destination $destination -Recurse -Force

Write-Host "插件已安装：$destination"
Write-Host "请重启 PowerToys，然后在 PowerToys Run 中输入：翻译 你好"

