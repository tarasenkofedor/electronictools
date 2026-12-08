#requires -Version 7
# A real update on this PC, with your own clicks. The released app has no way to change its address or keys, so this changes copies of the source code.
#   pwsh -File tests\real-update.ps1            before a release: 9.1 updates to 9.2, with throwaway keys, from a small server in this window. Ctrl+C ends it
#   pwsh -File tests\real-update.ps1 -GitHub    after a release: an old version (0.9.9) of the current code updates to the newest release on GitHub
# -NoAdmin runs the first one without administrator rights. -DontOpen only prepares everything.
param([switch]$GitHub, [switch]$NoAdmin, [string]$Folder = (Join-Path ([IO.Path]::GetTempPath()) 'electronictools-real-update'), [switch]$DontOpen)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$port = 48626
$app = "$Folder\app\ElectronicTools.exe"
if (Test-Path $Folder) {
    if (-not (Test-Path "$Folder\app")) { throw "$Folder is not from this script, so it stays as it is." }
    Remove-Item -Recurse -Force $Folder
}
New-Item -ItemType Directory -Force "$Folder\app" | Out-Null

function Build-Version($v, [switch]$Test) {
    $dir = New-Item -ItemType Directory -Force "$Folder\$v"
    Copy-Item -Recurse "$root\src", "$root\build.ps1", "$root\CHANGELOG.md" $dir
    $edit = { param($file, $from, $to) $p = "$dir\$file"; $t = [IO.File]::ReadAllText($p); $n = [regex]::Replace($t, $from, $to); if ($n -ceq $t) { throw "$file has changed: $from" }; [IO.File]::WriteAllText($p, $n) }
    & $edit 'src\MainWindow.cs' '(Assembly(?:File)?Version\(")[\d.]+' "`${1}$v$('.0' * (4 - $v.Split('.').Count))"
    & $edit 'CHANGELOG.md' '(?ms)\A(.*?)^## ' "`$1## $v - 8 December 2026`n- A test build. Please delete it.`n`n## "
    if ($Test) {
        & $edit 'src\Updater.cs' 'Releases = Project \+ "/releases/"' "Releases = `"http://localhost:$port/`""
        & $edit 'src\Updater.cs' '(?s)(PublicKeys =\s*\{).*?\};' "`$1 `"$($rsa.ToXmlString($false))`" };"
        & $edit 'src\Engine.cs' '(Settings = @"Software\\ElectronicTools)"' '$1UpdateTest"'   # keeps your real settings as they are
        if ($NoAdmin) { & $edit 'src\Updater.cs' 'Locked = true' 'Locked = false' }
    }
    pwsh -NoProfile -File "$dir\build.ps1"
    if ($LASTEXITCODE) { throw "Version $v doesn't build." }
    "$dir\dist\ElectronicTools.exe"
}

if ($GitHub) {
    Copy-Item (Build-Version '0.9.9') $app
    Write-Host "Ready. Version 0.9.9 is $app"
    if (-not $DontOpen) { Start-Process $app }
    return
}

$rsa = [Security.Cryptography.RSA]::Create(3072)
Copy-Item (Build-Version '9.1' -Test) $app
$exe = Build-Version '9.2' -Test
$text = "ElectronicTools update`nversion 9.2`nsize $((Get-Item $exe).Length)`nsha256 $((Get-FileHash $exe).Hash)`n"
$sign = $rsa.SignData([Text.Encoding]::ASCII.GetBytes($text), [Security.Cryptography.HashAlgorithmName]::SHA256, [Security.Cryptography.RSASignaturePadding]::Pkcs1)
$pages = @{ '/latest/download/update.txt' = [Text.Encoding]::ASCII.GetBytes($text + "signature $([Convert]::ToBase64String($sign))`n"); '/download/v9.2/ElectronicTools.exe' = [IO.File]::ReadAllBytes($exe) }
$web = [Net.HttpListener]::new()
$web.Prefixes.Add("http://localhost:$port/")
$web.Start()
try {
    Write-Host "Ready. Version 9.1 is $app"
    if ($NoAdmin) { $env:__COMPAT_LAYER = 'RunAsInvoker' }
    if (-not $DontOpen) { Start-Process $app }
    while ($true) {
        $next = $web.GetContextAsync()
        while (-not $next.Wait(300)) { }
        $c = $next.Result
        $page = $pages[$c.Request.Url.AbsolutePath]
        Write-Host "$(Get-Date -Format T)  $($c.Request.Url.AbsolutePath)"
        if ($page) { $c.Response.ContentLength64 = $page.Length; $c.Response.OutputStream.Write($page) } else { $c.Response.StatusCode = 404 }
        $c.Response.Close()
    }
} finally {
    $web.Stop()
    Remove-Item -Recurse HKCU:\Software\ElectronicToolsUpdateTest -ErrorAction Ignore
}
