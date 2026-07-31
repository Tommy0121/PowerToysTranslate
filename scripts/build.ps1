[CmdletBinding()]
param(
    [ValidateSet("x64", "ARM64")]
    [string]$Architecture = "x64",
    [string]$DotNet = "dotnet"
)

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repositoryRoot "src\Community.PowerToys.Run.Plugin.DeepSeekTranslator\Community.PowerToys.Run.Plugin.DeepSeekTranslator.csproj"
$output = Join-Path $repositoryRoot "artifacts\DeepSeekTranslator-$Architecture"

& $DotNet publish $project `
    --configuration Release `
    --runtime "win-$($Architecture.ToLowerInvariant())" `
    --self-contained false `
    -p:Platform=$Architecture `
    --output $output

if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

Write-Host "插件已生成：$output"

