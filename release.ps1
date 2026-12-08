#requires -Version 7.4
# Publishes a version (contracts C11 and C12, decision DEC-006). Run it in your own terminal, because it asks for the password of the release key.
#   pwsh -File release.ps1 -NewKeys    once: makes the two keys and puts their public halves into src\Updater.cs
#   pwsh -File release.ps1 -DryRun     everything except publishing
#   pwsh -File release.ps1             tests, builds, signs and publishes the version on top of CHANGELOG.md
param([switch]$NewKeys, [switch]$DryRun)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Set-Location $PSScriptRoot
$keys = Join-Path $HOME '.electronictools'
$updater = "$PSScriptRoot\src\Updater.cs"
$sha = [Security.Cryptography.HashAlgorithmName]::SHA256

function Read-Password($name, [switch]$New) {
    while ($true) {
        $first = Read-Host "Password of the $name key" -AsSecureString | ConvertFrom-SecureString -AsPlainText
        if (-not $New) { return $first }
        if ($first.Length -lt 12) { Write-Host 'Use at least 12 characters, for example four random words.'; continue }
        if ($first -ceq (Read-Host 'The same password again' -AsSecureString | ConvertFrom-SecureString -AsPlainText)) { return $first }
        Write-Host "The two passwords aren't the same. Try again."
    }
}

if ($NewKeys) {
    $code = [IO.File]::ReadAllText($updater)
    foreach ($name in 'release', 'recovery') {
        if (-not $code.Contains("@@$($name.ToUpper()) KEY@@")) { throw 'This project already has its keys. How to change them: llm-corner/docs/operations/releases.md' }
        if (Test-Path "$keys\$name-key.pem") { throw "$keys\$name-key.pem already exists." }
    }
    New-Item -ItemType Directory -Force $keys | Out-Null
    foreach ($name in 'release', 'recovery') {
        $rsa = [Security.Cryptography.RSA]::Create(3072)
        $how = [Security.Cryptography.PbeParameters]::new([Security.Cryptography.PbeEncryptionAlgorithm]::Aes256Cbc, $sha, 600000)
        $text = $rsa.ExportEncryptedPkcs8PrivateKeyPem([char[]](Read-Password $name -New), $how)
        [IO.File]::WriteAllText("$keys\$name-key.pem", $text)
        $code = $code.Replace("@@$($name.ToUpper()) KEY@@", $rsa.ToXmlString($false))
    }
    [IO.File]::WriteAllText($updater, $code)
    Write-Host "`nDone. The keys are in $keys" -ForegroundColor Green
    Write-Host '1. Keep both passwords in your password manager.'
    Write-Host '2. Copy both files to a USB stick or another safe place that is not this PC.'
    Write-Host '3. Then delete recovery-key.pem from this PC.'
    return
}

# ---------- is everything ready? ----------
$version = [regex]::Match([IO.File]::ReadAllText("$PSScriptRoot\CHANGELOG.md"), '(?m)^## (\d+(?:\.\d+){1,2}) - ').Groups[1].Value
$full = $version + '.0' * (3 - $version.Split('.').Count) + '.0'
$code = [IO.File]::ReadAllText("$PSScriptRoot\src\MainWindow.cs")
if (-not ($code.Contains("AssemblyVersion(`"$full`")") -and $code.Contains("AssemblyFileVersion(`"$full`")") -and [IO.File]::ReadAllText("$PSScriptRoot\src\app.manifest").Contains("version=`"$full`" name=`"ElectronicTools`""))) { throw "CHANGELOG.md says $version, but src\MainWindow.cs or src\app.manifest doesn't." }
$code = [IO.File]::ReadAllText($updater)
if ($code.Contains(' KEY@@')) { throw 'There are no keys yet: pwsh -File release.ps1 -NewKeys' }
$file = [regex]::Match($code, 'latest/download/(update\d*\.txt)').Groups[1].Value
# After a change of keys, every release also carries the old update.txt that leads older copies over the bridge.
$bridge = @(Get-ChildItem "$PSScriptRoot\llm-corner\docs\operations\bridge\update*.txt" -ErrorAction Ignore)
if (-not $file -or ($file -ne 'update.txt' -and 'update.txt' -notin $bridge.Name) -or $file -in $bridge.Name) { throw 'The bridge files do not fit to src\Updater.cs. See llm-corner/docs/operations/releases.md' }
if (-not $DryRun) {
    if (git status --porcelain) { throw 'There are changes that are not committed.' }
    git fetch --quiet --tags origin
    if ((git branch --show-current) -ne 'main' -or (git rev-parse HEAD) -ne (git rev-parse origin/main)) { throw 'Publish from main, after pushing it.' }
    if (git tag --list "v$version") { throw "Version $version was already published. Never reuse a number." }
    $newest = (gh release list --limit 100 --json tagName --jq '.[].tagName') | ForEach-Object { [version]$_.TrimStart('v') } | Sort-Object | Select-Object -Last 1
    if ($newest -and [version]$version -le $newest) { throw "Version $version is not higher than $newest." }
}

# ---------- test and build ----------
pwsh -NoProfile -File "$PSScriptRoot\build.ps1" -Test
pwsh -NoProfile -File "$PSScriptRoot\build.ps1"
$exe = "$PSScriptRoot\dist\ElectronicTools.exe"
$env:__COMPAT_LAYER = 'RunAsInvoker'
$trial = Start-Process $exe '--check' -PassThru
$env:__COMPAT_LAYER = $null
if (-not $trial.WaitForExit(60000) -or $trial.ExitCode) { throw 'The new exe does not open.' }
$PSNativeCommandUseErrorActionPreference = $false
& "$env:ProgramFiles\Windows Defender\MpCmdRun.exe" -Scan -ScanType 3 -File $exe -DisableRemediation | Out-Host
if ($LASTEXITCODE) { throw 'Microsoft Defender found something, or could not scan the exe.' }
$PSNativeCommandUseErrorActionPreference = $true

# ---------- sign ----------
$hash = (Get-FileHash $exe -Algorithm SHA256).Hash
$text = "ElectronicTools update`nversion $version`nsize $((Get-Item $exe).Length)`nsha256 $hash`n"
$rsa = [Security.Cryptography.RSA]::Create()
$rsa.ImportFromEncryptedPem([IO.File]::ReadAllText("$keys\release-key.pem").ToCharArray(), [char[]](Read-Password 'release'))
$signature = $rsa.SignData([Text.Encoding]::ASCII.GetBytes($text), $sha, [Security.Cryptography.RSASignaturePadding]::Pkcs1)
$rsa.Dispose()
[IO.File]::WriteAllBytes("$PSScriptRoot\dist\$file", [Text.Encoding]::ASCII.GetBytes($text + "signature $([Convert]::ToBase64String($signature))`n"))
# The app's own code, on the app's own .NET, has to accept it.
$read = powershell -NoProfile -Command "[void][Reflection.Assembly]::LoadFile('$exe'); `$u = [ElectronicTools.Updater]::Read([IO.File]::ReadAllText('$PSScriptRoot\dist\$file', [Text.Encoding]::ASCII), [ElectronicTools.Updater]::PublicKeys); `$u.Version + ' ' + `$u.Sha256"
if ($read -cne "$version $hash") { throw 'The app would not accept this signature.' }
Write-Host "Signed. Version $version, SHA256 $hash" -ForegroundColor Green
if ($DryRun) { return }

# ---------- publish ----------
$changes = [regex]::Match([IO.File]::ReadAllText("$PSScriptRoot\CHANGELOG.md"), '(?ms)^## ' + [regex]::Escape($version) + ' - [^\n]*\n(.*?)(?=^## |\z)').Groups[1].Value.Trim()
$notes = [IO.File]::ReadAllText("$PSScriptRoot\.github\release-notes.md").Replace('{version}', $version).Replace('{changes}', $changes)
$files = @($exe, "$PSScriptRoot\dist\SHA256.txt", "$PSScriptRoot\dist\$file") + @($bridge | ForEach-Object FullName)
$there = Join-Path ([IO.Path]::GetTempPath()) "electronictools-release-$PID"
function Compare-Files($where) { foreach ($f in $files) { if ((Get-FileHash $f).Hash -ne (Get-FileHash (Join-Path $there (Split-Path $f -Leaf))).Hash) { throw "$(Split-Path $f -Leaf) is different $where." } } }
New-Item -ItemType Directory -Force $there | Out-Null
$draft = $true
try {
    # A draft first, so that "latest" never points at a release with a missing or damaged file.
    $notes | gh release create "v$version" $files --draft --target (git rev-parse HEAD) --title "ElectronicTools $version" --notes-file -
    gh release download "v$version" --dir $there --clobber
    Compare-Files 'in the draft'
    $draft = $false   # from here on it may be public, even if the answer gets lost
    gh release edit "v$version" --draft=false --latest
    # GitHub may need a moment until everybody gets the new files.
    for ($i = 1; ; $i++) {
        Start-Sleep 10
        try {
            foreach ($f in $files) { $name = Split-Path $f -Leaf; Invoke-WebRequest "https://github.com/tarasenkofedor/electronictools/releases/latest/download/$name" -OutFile "$there\$name" }
            Compare-Files 'on GitHub'
            break
        } catch { if ($i -eq 12) { throw } }
    }
} finally {
    $PSNativeCommandUseErrorActionPreference = $false
    # After an error, remove the draft: it would block the next try. Never a release that is already public.
    if ($draft -and (gh release view "v$version" --json isDraft --jq .isDraft 2>$null) -eq 'true') { gh release delete "v$version" --yes }
    Remove-Item -Recurse -Force $there
}
git fetch --quiet --tags origin
Write-Host "ElectronicTools $version is out: https://github.com/tarasenkofedor/electronictools/releases/latest" -ForegroundColor Green
