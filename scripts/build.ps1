param([string]$OutputDirectory)
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
if(-not $OutputDirectory){$OutputDirectory=Join-Path $repo 'build\app'}
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler=Join-Path $framework 'csc.exe'
if(-not(Test-Path -LiteralPath $compiler)){throw 'Windows with .NET Framework 4.8 is required.'}
$src=Join-Path $repo 'src'
$arguments=@('/nologo','/target:winexe','/main:GlassEntry','/optimize+','/platform:anycpu',"/win32icon:$repo\assets\launcher.ico","/win32manifest:$src\app.manifest",'/reference:System.Windows.Forms.dll','/reference:System.Drawing.dll','/reference:System.Web.Extensions.dll','/reference:System.Management.dll','/reference:System.Core.dll',"/resource:$src\GlassStyles.xaml,GlassStyles.xaml","/out:$OutputDirectory\GAL星屿.exe")
foreach($name in @('PresentationFramework.dll','PresentationCore.dll','WindowsBase.dll')){$arguments+='/reference:'+(Join-Path $framework "WPF\$name")}
$arguments+='/reference:'+(Join-Path $framework 'System.Xaml.dll')
foreach($name in @('Launcher.cs','Tracking.cs','Wallpaper.cs','GlassUI.cs','FrameworkFeatures.cs','AssemblyInfo.cs')){$arguments+=Join-Path $src $name}
& $compiler $arguments
if($LASTEXITCODE -ne 0){throw 'Launcher compilation failed.'}
Copy-Item -LiteralPath (Join-Path $repo 'assets') -Destination $OutputDirectory -Recurse -Force
foreach($name in @('games.json','appearance.json')){
 if(-not(Test-Path -LiteralPath (Join-Path $OutputDirectory $name))){Copy-Item -LiteralPath (Join-Path $repo "defaults\$name") -Destination $OutputDirectory}
}
Copy-Item -LiteralPath (Join-Path $repo '使用说明.txt') -Destination $OutputDirectory -Force
Write-Output "Built: $OutputDirectory"
