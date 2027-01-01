#requires -Version 7.2
[CmdletBinding()]
param([switch]$SdkOnly,[string]$ManagedDir=$env:MELVOR2_MANAGED)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$root=$PSScriptRoot
. "$root/installer/package.ps1"

function Invoke-CheckedDotnet {
    & dotnet @args
    if ($LASTEXITCODE) { throw "dotnet failed ($LASTEXITCODE)" }
}
function New-ContractPackage {
    $name='Aurora.ModApi.1.0.0-preview.1.nupkg'
    $fresh=Join-Path $root ('bin/contract-'+[Guid]::NewGuid().ToString('N'))
    $target=Join-Path $root "artifacts/nuget/$name"
    Assert-PackagePath $root $fresh
    Assert-PackagePath $root $target
    Invoke-CheckedDotnet pack src/Aurora.ModApi -c Release -o $fresh --no-build --nologo --verbosity quiet
    $package=Join-Path $fresh $name
    Assert-PackagePath $root $package
    # Normalise the timestamps of this newly built, unsigned local contract only.
    $zip=[IO.Compression.ZipFile]::Open($package,'Update')
    try {
        if ($zip.GetEntry('.signature.p7s')) {throw 'Cannot rewrite a signed package.'}
        foreach ($entry in $zip.Entries) {
            $entry.LastWriteTime=[DateTimeOffset]::new(2000,1,1,0,0,0,[TimeSpan]::Zero)
        }
    } finally { $zip.Dispose() }
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
    [IO.File]::Move($package,$target,$true)
    [IO.Directory]::Delete($fresh)
    Get-FileHash -LiteralPath $target
}

function New-AuthorKit {
    $kit="$root/artifacts/sdk"
    $tools="$root/src/Aurora.Pack/bin/Release/net10.0"
    $files=[ordered]@{}
    foreach($name in 'LICENSE','README.md','README.zh-CN.md','NuGet.Config','build-sample.ps1',
                      'sample/BankSpace.cs','sample/BankSpace.csproj','sample/manifest.json','sample/words.tsv') {
        $files[$name]=Join-Path $root $name
    }
    foreach ($name in 'Aurora.ModApi.dll','Aurora.ModApi.xml','Aurora.Pack.dll',
                      'Aurora.Pack.deps.json','Aurora.Pack.runtimeconfig.json') {
        $files["lib/$name"]=Join-Path $tools $name
    }
    $fileName="Aurora.ModApi-1.0.0-preview.1-sdk.zip"
    Assert-PackagePath $root $kit
    [void][IO.Directory]::CreateDirectory($kit)
    $path=Join-Path $kit $fileName
    $temp=Join-Path $kit ([Guid]::NewGuid().ToString('N')+'.tmp')
    Assert-PackagePath $root $path
    $archive=[IO.Compression.ZipFile]::Open($temp,'Create')
    try {
        foreach($name in $files.Keys) {
            Assert-PackagePath $root $files[$name]
            $entry=$archive.CreateEntry($name)
            $entry.LastWriteTime=[DateTimeOffset]::new(2000,1,1,0,0,0,[TimeSpan]::Zero)
            $inputFile=[IO.File]::OpenRead($files[$name])
            try {
                $output=$entry.Open()
                try { $inputFile.CopyTo($output) } finally { $output.Dispose() }
            } finally { $inputFile.Dispose() }
        }
    } finally { $archive.Dispose() }
    $check=[IO.Compression.ZipFile]::OpenRead($temp)
    try {
        if ($check.Entries.Count -ne $files.Count) { throw 'Unexpected SDK file count.' }
        foreach($name in $files.Keys) {
            $stream=$check.GetEntry($name).Open()
            try { $hash=Get-AuroraHash $stream } finally { $stream.Dispose() }
            if ($hash -cne (Get-AuroraPackageDigest $files[$name])) {throw "Invalid entry $name"}
        }
    } finally { $check.Dispose() }
    [IO.File]::Move($temp,$path,$true)
    Get-FileHash -LiteralPath $path
}

Push-Location -LiteralPath $root
try {
    if (!$SdkOnly) {
        if (!$IsWindows) { throw 'The player adapter targets Windows x64.' }
        if (!$ManagedDir) {throw 'Supply -ManagedDir or use -SdkOnly. / 请指定 -ManagedDir 或使用 -SdkOnly。'}
        $ManagedDir=(Resolve-Path -LiteralPath $ManagedDir).ProviderPath
        foreach($file in 'GamesByMalcs.Melvor2.dll','GodotSharp.dll') {
            if (!(Test-Path -LiteralPath "$ManagedDir/$file" -PathType Leaf)) {throw "Missing $file"}
        }
    }
    Invoke-CheckedDotnet build src/Aurora.Pack -c Release --nologo --verbosity quiet
    $contract="$root/src/Aurora.ModApi/bin/Release/net10.0/Aurora.ModApi.dll"
    Invoke-CheckedDotnet build sample/BankSpace.csproj -c Release --nologo --verbosity quiet "-p:ApiFile=$contract"
    Invoke-CheckedDotnet build fixtures/Probe.csproj -c Release --nologo --verbosity quiet
    Invoke-CheckedDotnet run --project tests/Spec.csproj -c Release
    New-ContractPackage
    New-AuthorKit
    if (!$SdkOnly) {
        New-AuroraPackage -Root $root -Module AuroraModApi -Project AuroraModApi.Core -ArchiveName 'Melvor2Aurora-ModApi-0.1.0-win64.zip' -Properties @("-p:Melvor2ManagedDir=$ManagedDir","-p:ApiFile=$contract")
    }
} finally { Pop-Location }
