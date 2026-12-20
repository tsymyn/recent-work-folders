$ErrorActionPreference='Stop'
$base=Join-Path $env:LOCALAPPDATA 'Erickson\WorkFolders'
$exe=Join-Path $base 'WorkFoldersTray.exe'
$hub=Join-Path $base 'Recent Work Folders'
$startup=Join-Path ([Environment]::GetFolderPath('Startup')) 'Recent Work Folders.lnk'
$key='HKCU:\Software\Classes\Directory\Background\shell\EricksonNamedFolder'
Get-Process WorkFoldersTray -ErrorAction SilentlyContinue | Where-Object Path -eq $exe | Stop-Process
$w=New-Object -ComObject WScript.Shell
if((Test-Path $startup) -and $w.CreateShortcut($startup).TargetPath -eq $exe){Remove-Item -LiteralPath $startup}
if((Test-Path "$key\command") -and (Get-Item "$key\command").GetValue('') -eq ('"'+$exe+'" new "%V\."')){
Remove-Item -LiteralPath "$key\command"
Remove-Item -LiteralPath $key
}
$s=New-Object -ComObject Shell.Application
$s.Namespace('shell:::{3936E9E4-D92C-4EEE-A85A-BC16D5EA0819}').Items()|Where-Object Path -eq $hub|ForEach-Object {$_.InvokeVerb('unpinfromhome')}
"Stopped the helper and removed sign-in and menu integration. Files retained in $base."
$settingsPath=Join-Path ([Environment]::GetFolderPath('Programs')) 'Recent Work Folders Settings.lnk'
if((Test-Path $settingsPath) -and $w.CreateShortcut($settingsPath).TargetPath -eq $exe){Remove-Item -LiteralPath $settingsPath}
