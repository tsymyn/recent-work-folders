$ErrorActionPreference='Stop'
$base=Join-Path $env:LOCALAPPDATA 'Erickson\WorkFolders'
$hub=Join-Path $base 'Recent Work Folders'
$ini=Join-Path $hub 'desktop.ini'
$ico=Join-Path $base 'WorkClock.ico'
Copy-Item "$PSScriptRoot\WorkClock.ico" $ico -Force
if((Test-Path -LiteralPath $ini) -and !(Select-String -LiteralPath $ini -SimpleMatch 'WorkClock.ico' -Quiet)){throw 'Existing customization found'}
[IO.File]::WriteAllText($ini,"[.ShellClassInfo]`r`nIconResource=$ico,0`r`n",[Text.Encoding]::Unicode)
[IO.File]::SetAttributes($ini,([IO.FileAttributes]::Hidden -bor [IO.FileAttributes]::System))
[IO.File]::SetAttributes($hub,([IO.File]::GetAttributes($hub) -bor [IO.FileAttributes]::ReadOnly))
if(!('WorkFolderRefresh' -as [type])){
Add-Type -TypeDefinition 'using System;using System.Runtime.InteropServices;public static class WorkFolderRefresh{[DllImport("shell32.dll",CharSet=CharSet.Unicode)]public static extern void SHChangeNotify(int evt,uint flags,string path,IntPtr unused);}'
}
[WorkFolderRefresh]::SHChangeNotify(0x2000,0x2005,$hub,[IntPtr]::Zero)
[WorkFolderRefresh]::SHChangeNotify(0x1000,0x2005,$base,[IntPtr]::Zero)
