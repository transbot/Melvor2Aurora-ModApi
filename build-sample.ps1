#requires -Version 7.2
[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$kit=Join-Path $root 'lib'
$project=Join-Path $root 'sample/BankSpace.csproj'
if (!(Test-Path -LiteralPath "$kit/Aurora.ModApi.dll" -PathType Leaf)) {
    throw 'Run the script in the extracted author SDK. / 请在解压后的作者 SDK 中运行。'
}
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$build="$root/sample/bin/Release/net10.0"
& dotnet build $project -c Release --nologo -v:q -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false -p:NuGetAudit=false --configfile "$root/NuGet.Config"
if ($LASTEXITCODE) { throw 'Sample build failed. / 示例编译失败。' }
$plan=Get-Content -Raw -Encoding utf8 -LiteralPath "$root/sample/manifest.json" | ConvertFrom-Json
if ($plan.id -cne 'demo.bankspace') {throw 'Use Aurora.Pack directly for your own mod. / 自制插件请直接调用 Aurora.Pack。'}
& dotnet "$kit/Aurora.Pack.dll" $plan.game "$root/sample/manifest.json" "$build/demo.bankspace.dll" "$root/sample/words.tsv" "$root/demo.bankspace.auroramod"
if ($LASTEXITCODE) {throw 'Sample package failed. / 示例打包失败。'}
