# Builds dist\ElectronicTools.exe with the C# compiler that ships with Windows.
# -Test runs the tests instead. -Shots <folder> also saves pictures of every screen.
# -Art redraws src\app.ico and the pictures and videos in "guide" (the videos need ffmpeg).
param([switch]$Test, [string]$Shots, [switch]$Art)
$ErrorActionPreference = 'Stop'
$net = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path "$net\csc.exe")) { $net = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
$src = "Words.cs", "Engine.cs", "Updater.cs", "Desktop.cs", "Content.cs", "Scenes.cs", "Prism.cs", "MainWindow.cs" | ForEach-Object { "$PSScriptRoot\src\$_" }
$refs = @("/lib:$net\WPF", '/r:WindowsBase.dll', '/r:PresentationCore.dll', '/r:PresentationFramework.dll', '/r:System.Xaml.dll',
    '/r:System.ServiceProcess.dll', '/r:System.Xml.dll', '/r:System.Core.dll', '/r:Microsoft.CSharp.dll', '/r:UIAutomationTypes.dll', '/r:UIAutomationProvider.dll')
$xaml = "/resource:$PSScriptRoot\src\Window.xaml,Window.xaml", "/resource:$PSScriptRoot\src\Scenes.xaml,Scenes.xaml", "/resource:$PSScriptRoot\CHANGELOG.md,CHANGELOG.md"
$xaml += Get-ChildItem "$PSScriptRoot\src\text\*.txt" | ForEach-Object { "/resource:$($_.FullName),text/$($_.Name)" }

# WPF finds embedded fonts and pictures only in a resource file called <program name>.g.resources
$fonts = Join-Path ([IO.Path]::GetTempPath()) "electronictools-$PID.resources"
$writer = New-Object System.Resources.ResourceWriter $fonts
foreach ($f in Get-ChildItem "$PSScriptRoot\src\fonts\*.ttf", "$PSScriptRoot\src\flags\*.png") {
    $writer.AddResource("$($f.Directory.Name)/$($f.Name)".ToLowerInvariant(), (New-Object IO.MemoryStream (, [IO.File]::ReadAllBytes($f.FullName))))
}
$writer.Close()

try {
    if ($Test -or $Shots -or $Art) {
        $out = Join-Path ([IO.Path]::GetTempPath()) 'ElectronicTools.Tests.exe'
        & "$net\csc.exe" /nologo /utf8output /codepage:65001 /warn:4 /define:TEST /target:exe /r:System.Drawing.dll "/out:$out" $refs $xaml "/resource:$fonts,ElectronicTools.Tests.g.resources" $src "$PSScriptRoot\tests\Tests.cs" "$PSScriptRoot\tests\UpdateTests.cs" "$PSScriptRoot\tests\WindowTests.cs" "$PSScriptRoot\tests\Art.cs"
        if ($LASTEXITCODE) { throw 'Test build failed' }
        $run = @($PSScriptRoot)
        if ($Shots) { $run += 'shots', [IO.Path]::GetFullPath($Shots) }
        if ($Art) { $run += 'art', $PSScriptRoot }
        & $out @run
        $code = $LASTEXITCODE
        Remove-Item $out
        if ($code) { throw 'Tests failed' }
    } else {
        New-Item -ItemType Directory -Force "$PSScriptRoot\dist" | Out-Null
        $out = "$PSScriptRoot\dist\ElectronicTools.exe"
        & "$net\csc.exe" /nologo /utf8output /codepage:65001 /warn:4 /optimize+ /target:winexe "/win32manifest:$PSScriptRoot\src\app.manifest" "/win32icon:$PSScriptRoot\src\app.ico" "/out:$out" $refs $xaml "/resource:$fonts,ElectronicTools.g.resources" $src
        if ($LASTEXITCODE) { throw 'Build failed' }
        "$((Get-FileHash $out -Algorithm SHA256).Hash)  ElectronicTools.exe" | Set-Content -Encoding ASCII "$PSScriptRoot\dist\SHA256.txt"
    }
} finally { Remove-Item $fonts }
