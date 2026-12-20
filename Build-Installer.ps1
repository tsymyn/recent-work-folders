param([string]$Compiler = 'ISCC.exe')
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $output = Join-Path $PSScriptRoot 'artifacts\app'
    if (Test-Path $output) { throw 'Build from a fresh checkout or move artifacts\app elsewhere first.' }
    dotnet publish WorkFolders.csproj -c Release -r win-x64 --self-contained true -o $output -p:DebugType=None -p:DebugSymbols=false
    if ($LASTEXITCODE) { throw 'Publish failed' }
    $assets = Get-Content obj\project.assets.json -Raw | ConvertFrom-Json
    $root = @($assets.packageFolders.psobject.Properties.Name)[0]
    $version = ((Get-Content "$output\WorkFoldersTray.runtimeconfig.json" -Raw | ConvertFrom-Json).runtimeOptions.includedFrameworks | Where-Object name -eq 'Microsoft.NETCore.App').version
    Copy-Item "$root\microsoft.netcore.app.runtime.win-x64\$version\LICENSE.TXT" "$output\DotNet-LICENSE.txt"
    Copy-Item "$root\microsoft.netcore.app.runtime.win-x64\$version\THIRD-PARTY-NOTICES.TXT" "$output\DotNet-ThirdPartyNotices.txt"
    Copy-Item "$root\microsoft.windowsdesktop.app.runtime.win-x64\$version\LICENSE" "$output\WindowsDesktop-LICENSE.txt"
    & $Compiler /Q setup.iss
    if ($LASTEXITCODE) { throw 'Installer compilation failed' }
    Get-FileHash .\artifacts\*.exe -Algorithm SHA256
} finally { Pop-Location }
