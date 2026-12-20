# Recent Work Folders

Jump back to the folders where you recently saved files. One pinned Quick access folder holds numbered shortcuts in File Explorer and standard Windows Open and Save dialogs. A shortcut like **1 - Final (Spring Campaign)** opens the original folder. The parent name helps distinguish projects with similar folder names.

The helper runs in the background at sign-in. It keeps five shortcuts by default, with a range of 1 to 50. It works independently of other file managers.

## Install on Windows 11 x64

**[Download the Windows installer](https://github.com/tsymyn/recent-work-folders/releases/download/v1.0.0/Recent-Work-Folders-1.0.0-Setup-x64.exe)**

1. Run the downloaded Setup EXE under your normal Windows account. The installer includes the .NET desktop runtime. No developer tools, PowerShell commands or administrator account are required.
2. Choose whether to start at sign-in, pin the shortcut folder and add the folder creation command. Leave all three checked for the default experience.
3. Finish setup. The helper starts in the background. Open a fresh Explorer window or search Start for **Recent Work Folders Settings**.

This release is unsigned. Windows may display an unknown-publisher warning. Check the source and SHA-256 on the [release page](https://github.com/tsymyn/recent-work-folders/releases/latest) before installing. The installer targets Windows x64 and requires Windows Script Host COM for shortcuts. Some corporate policies disable this component.

To remove the installer version, close any settings or folder creation dialogs and use **Settings → Apps → Installed apps → Recent Work Folders → Uninstall**. Your work, generated shortcut folder and local preferences stay on disk. If you installed from source, run Disable.ps1 first and keep the old source checkout until setup completes.

## Build from source (optional)

Use Windows 11 x64 with File Explorer, Windows PowerShell 5.1 or PowerShell 7, [Git for Windows](https://git-scm.com/download/win) and the [.NET 10 SDK for Windows x64](https://dotnet.microsoft.com/download/dotnet/10.0). The SDK includes the desktop runtime. The scripts use Windows Script Host and Shell COM. Managed machines may restrict these features or unsigned scripts.

In a normal, non-administrator PowerShell window, run the commands below. If you downloaded and extracted the source ZIP, open PowerShell in the folder containing WorkFolders.csproj and skip the first two commands.

```powershell
git clone https://github.com/tsymyn/recent-work-folders.git
Set-Location recent-work-folders
dotnet publish WorkFolders.csproj -c Release -o release
```

After a successful build, run the isolated check. It creates sample shortcuts under `release\checks-<id>` without changing your pinned folders or installed history.

```powershell
$test = Start-Process .\release\WorkFoldersTray.exe -ArgumentList test -Wait -PassThru
if ($test.ExitCode -ne 0) { throw "Check failed. See release\checks-*\last-error.txt" }
```

Review the scripts before installing. Run the following in the same directory.

```powershell
.\Install.ps1
```

This copies the app to `%LOCALAPPDATA%\Erickson\WorkFolders`, starts it, adds a Startup shortcut and a Start menu settings shortcut, and registers **New named folder** in the current user's folder background menu. It also tries to pin **Recent Work Folders**. If your PowerShell policy blocks installation, follow your organization's script policy.

## Check that it works

1. Open a fresh Explorer window. If the pin is missing, paste `%LOCALAPPDATA%\Erickson\WorkFolders` into the address bar and right-click **Recent Work Folders** to pin it to Quick access. Automatic pinning relies on the English menu text. Drag the pin to your preferred position.
2. Save a new .txt file in Documents using Notepad. Wait a few seconds and check the first shortcut. The list can start empty until Windows reports a qualifying save.
3. Open a standard Save As dialog and select the same pin. Double-click a numbered link to navigate. Some apps use their own dialogs.
4. Search Start for **Recent Work Folders Settings** to change the count. Changes apply within a few seconds. The helper checks for stale or missing shortcuts every minute. Reserve this folder for generated links.
5. To create a folder with its final name in one step, right-click a folder background and choose **Show more options → New named folder**.

## Tracking and privacy

The helper reads Windows Recent shortcut targets and checks whether a recognized file's last write was within ten seconds of the shortcut timestamp. It also watches the user profile and a detected OneDrive folder outside that profile. For this fallback, a listed foreground app must show the filename including extension in its title and report recent write activity. Explorer is excluded from the fallback.

These are estimates of user activity. Recent opens can qualify, background exports can be missed, and disabling Windows recent-item history reduces coverage. Drive-letter paths are supported. Folder names such as Codex, ChatGPT, target, build, fingerprint and common cache directories are excluded even for manual saves. See Program.cs for the full filters.

Up to 50 folder paths are stored locally in `folders.json`. Window titles are checked in memory. The helper does not upload history or index file contents. Shortcut targets and diagnostic errors can contain private paths. Avoid posting them publicly.

Edit `apps.txt` in the installed folder for foreground app names without .exe. Edit `roots.txt` for additional watched directories, one absolute path per line. These roots only affect the fallback. Avoid overlapping paths. Restart the helper after edits using the update procedure below.

## Update or disable a source install

Close settings and folder creation dialogs first. To update, pull the latest source, repeat the publish and check steps, then run `.\Install.ps1` again. Existing preferences and history are retained.

Run `.\Disable.ps1` from the source folder to stop the helper and remove its sign-in, settings, Quick access and menu integrations. If the pin remains, unpin it manually. The installed folder and local history remain for reuse. To fully remove them, review the installation folder for personal files before deleting it. The numbered links are shortcuts to your work.


## Build the installer

Use a clean checkout with the .NET 10 SDK and Inno Setup 6.7.4. Run .\Build-Installer.ps1 -Compiler 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe' in PowerShell, substituting your compiler location. The resulting EXE is in artifacts. The build bundles a self-contained x64 desktop runtime and its notices. Run the self-test outside artifacts\app to keep generated test files out of the installer.

## License

Recent Work Folders is available under the [MIT License](LICENSE). The bundled .NET runtime and third-party components retain their own licenses and notices.
