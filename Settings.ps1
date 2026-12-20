$settingsPath=Join-Path ([Environment]::GetFolderPath('Programs')) 'Recent Work Folders Settings.lnk'
$settings=$w.CreateShortcut($settingsPath)
$settings.TargetPath=$exe
$settings.Arguments='settings'
$settings.IconLocation="$base\WorkClock.ico,0"
$settings.WorkingDirectory=$base
$settings.Save()
