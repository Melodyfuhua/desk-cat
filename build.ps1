param([string]$OutputDirectory = (Join-Path $PSScriptRoot 'dist'))
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$wpf = Join-Path $framework 'WPF'
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
New-Item -ItemType Directory -Path $output -Force | Out-Null
$soundResources = @(
    "/resource:$PSScriptRoot\assets\sounds\confront.wav,DeskCat.Sound.confront"
    "/resource:$PSScriptRoot\assets\sounds\hiss.wav,DeskCat.Sound.hiss"
    "/resource:$PSScriptRoot\assets\sounds\scared.wav,DeskCat.Sound.scared"
)
& $compiler @soundResources /nologo /target:winexe /optimize+ /platform:anycpu /out:"$output\DeskCat.exe" /reference:"$wpf\PresentationCore.dll" /reference:"$wpf\PresentationFramework.dll" /reference:"$wpf\WindowsBase.dll" /reference:"$framework\System.Xaml.dll" "$PSScriptRoot\DeskCat.cs" "$PSScriptRoot\CatTransition.cs" "$PSScriptRoot\CatAudio.cs" "$PSScriptRoot\CatRest.cs" "$PSScriptRoot\AssemblyInfo.cs"
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'DeskCat.exe.config') -Destination $output -Force
Write-Output "Built: $output\DeskCat.exe"
