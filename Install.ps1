$ErrorActionPreference='Stop'
$base=Join-Path $env:LOCALAPPDATA 'Erickson\WorkFolders'
$exe=Join-Path $base 'WorkFoldersTray.exe'
$hub=Join-Path $base 'Recent Work Folders'
$startup=Join-Path ([Environment]::GetFolderPath('Startup')) 'Recent Work Folders.lnk'
$key='HKCU:\Software\Classes\Directory\Background\shell\EricksonNamedFolder'
if((Test-Path $key) -and (Get-Item "$key\command").GetValue('') -notlike "*$exe*"){throw 'Menu key already in use'}
foreach ($file in 'WorkFoldersTray.exe','WorkFoldersTray.dll','WorkFoldersTray.deps.json','WorkFoldersTray.runtimeconfig.json'){
    if(!(Test-Path -LiteralPath "$PSScriptRoot\release\$file")){throw "Missing $file. Run the README publish command first."}
}
$w=New-Object -ComObject WScript.Shell
foreach ($link in $startup,(Join-Path ([Environment]::GetFolderPath('Programs')) 'Recent Work Folders Settings.lnk')){
    if((Test-Path -LiteralPath $link) -and $w.CreateShortcut($link).TargetPath -ne $exe){throw "Unrelated shortcut exists at $link"}
}
New-Item -ItemType Directory -Force $base | Out-Null
$running=@(Get-Process WorkFoldersTray -ErrorAction SilentlyContinue | Where-Object Path -eq $exe)
if($running | Where-Object MainWindowHandle -ne 0){throw "Close the helper dialogs before updating."}
foreach($process in $running){Stop-Process -InputObject $process; $process.WaitForExit()}
Copy-Item "$PSScriptRoot\release\WorkFoldersTray.*" $base -Force
if(!(Test-Path "$base\apps.txt")){Copy-Item "$PSScriptRoot\apps.txt" $base}
if(!(Test-Path "$base\roots.txt")){
$roots=@($HOME)
if($env:OneDrive -and !$env:OneDrive.StartsWith("$HOME\",[StringComparison]::OrdinalIgnoreCase)){$roots+=$env:OneDrive}

[IO.File]::WriteAllLines("$base\roots.txt",[string[]]$roots)
}
$proc=Start-Process -FilePath $exe -WindowStyle Hidden -PassThru
for($i=0;$i -lt 60;$i++){Start-Sleep -Milliseconds 250; if($proc.HasExited -or ((Test-Path "$base\folders.json") -and (Test-Path $hub))){break}}
if($proc.HasExited -or !(Test-Path "$base\folders.json")){throw "Startup failed, check $base"}
& "$PSScriptRoot\Icon.ps1"
$w=New-Object -ComObject WScript.Shell
$shortcut=$w.CreateShortcut($startup)
$shortcut.TargetPath=$exe
$shortcut.WorkingDirectory=$base
$shortcut.Save()
. "$PSScriptRoot\Settings.ps1"
if(!(Test-Path "$key\command")){New-Item -Path "$key\command" -Force | Out-Null}
Set-Item -Path $key -Value 'New named folder...'
Set-Item -Path "$key\command" -Value ('"'+$exe+'" new "%V\."')
$s=New-Object -ComObject Shell.Application
$item=$s.Namespace($hub).Self
if(!($s.Namespace('shell:::{3936E9E4-D92C-4EEE-A85A-BC16D5EA0819}').Items()|Where-Object Path -eq $hub)){
$item.Verbs() | Where-Object {($_.Name -replace '&','') -eq 'Pin to Quick access'} | ForEach-Object {$_.DoIt()}
}
"Installed Recent Work Folders. If the pin is missing, open $base and right-click Recent Work Folders to pin it to Quick access."
