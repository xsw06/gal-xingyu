param([string]$Version='3.6.0')
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$staging=Join-Path $repo ('build\package-'+[guid]::NewGuid().ToString('N'))
$app=Join-Path $staging 'GAL-Xingyu'
& (Join-Path $PSScriptRoot 'build.ps1') -OutputDirectory $app
$allowed=@('GAL星屿.exe','games.json','appearance.json','使用说明.txt','assets/background.png','assets/launcher.png','assets/launcher.ico')
$files=@(Get-ChildItem -LiteralPath $app -Recurse -File)
$manifest=@()
foreach($file in $files){
 $relative=$file.FullName.Substring($app.Length+1).Replace('\','/')
 if($relative -notin $allowed){throw "Unexpected release file: $relative"}
 $manifest+=@{path=$relative;bytes=$file.Length;sha256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}
}
if($files.Count -ne $allowed.Count){throw 'Release file list is incomplete.'}
if((Get-Content -LiteralPath (Join-Path $app 'games.json') -Raw -Encoding UTF8).Trim() -ne '[]'){throw 'Release must start with an empty library.'}
$settings=Get-Content -LiteralPath (Join-Path $app 'appearance.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if($settings.CustomFile -ne 'assets/background.png'){throw 'Release must use the bundled generic background.'}
$dist=Join-Path $repo 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$zip=Join-Path $dist "GAL-Xingyu-v$Version-windows-portable.zip"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$tempZip=$zip+'.'+[guid]::NewGuid().ToString('N')+'.tmp'
[System.IO.Compression.ZipFile]::CreateFromDirectory($app,$tempZip,[System.IO.Compression.CompressionLevel]::Optimal,$true,[System.Text.Encoding]::UTF8)
Move-Item -LiteralPath $tempZip -Destination $zip -Force
$hash=(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
[System.IO.File]::WriteAllText((Join-Path $dist 'SHA256SUMS.txt'),"$hash  $([System.IO.Path]::GetFileName($zip))`n",[System.Text.UTF8Encoding]::new($false))
$releaseManifest=@{version=$Version;files=$manifest}
[System.IO.File]::WriteAllText((Join-Path $dist 'package-manifest.json'),($releaseManifest | ConvertTo-Json -Depth 5),[System.Text.UTF8Encoding]::new($false))
Write-Output "Packaged: $zip"
Write-Output "SHA256: $hash"
