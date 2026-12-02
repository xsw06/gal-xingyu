$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
& (Join-Path $PSScriptRoot 'build.ps1')
$checks=Join-Path $repo '.checks'
New-Item -ItemType Directory -Path $checks -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $repo 'build\app\GAL星屿.exe') -Destination $checks -Force
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler=Join-Path $framework 'csc.exe'
$wpf=@('/reference:System.Core.dll','/reference:System.Xaml.dll')
foreach($name in @('PresentationFramework.dll','PresentationCore.dll','WindowsBase.dll')){$wpf+='/reference:'+(Join-Path $framework "WPF\$name")}
& $compiler /nologo /target:exe "/out:$checks\PublicFrameworkChecks.exe" "/reference:$checks\GAL星屿.exe" $wpf (Join-Path $repo 'tests\PublicFrameworkChecks.cs')
if($LASTEXITCODE -ne 0){throw 'Framework check compilation failed.'}
& (Join-Path $checks 'PublicFrameworkChecks.exe') (Join-Path $repo 'assets\background.png')
if($LASTEXITCODE -ne 0){throw 'Framework checks failed.'}
& $compiler /nologo /target:winexe "/out:$checks\Probe.exe" (Join-Path $repo 'tests\Probe.cs')
if($LASTEXITCODE -ne 0){throw 'Probe compilation failed.'}
& $compiler /nologo /target:exe "/out:$checks\IntegrationChecks.exe" "/reference:$checks\GAL星屿.exe" (Join-Path $repo 'tests\IntegrationChecks.cs')
if($LASTEXITCODE -ne 0){throw 'Launch check compilation failed.'}
& (Join-Path $checks 'IntegrationChecks.exe')
if($LASTEXITCODE -ne 0){throw 'Launch checks failed.'}
Get-Content -LiteralPath (Join-Path $checks 'integration-checks.txt') -Encoding UTF8
& $compiler /nologo /target:winexe "/out:$checks\Fixture.exe" (Join-Path $repo 'tests\Fixture.cs')
if($LASTEXITCODE -ne 0){throw 'Tracking fixture compilation failed.'}
& $compiler /nologo /target:exe "/out:$checks\TrackingChecks.exe" "/reference:$checks\GAL星屿.exe" (Join-Path $repo 'tests\TrackingChecks.cs')
if($LASTEXITCODE -ne 0){throw 'Tracking check compilation failed.'}
& (Join-Path $checks 'TrackingChecks.exe')
if($LASTEXITCODE -ne 0){throw 'Tracking checks failed.'}
Write-Output 'Public framework and real process launch checks passed.'
