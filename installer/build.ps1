# Builds artifacts/TypeWithVoice-Setup.exe. Needs the .NET 10 SDK and Inno Setup 6.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$files = Join-Path $root 'artifacts/app'
if (Test-Path $files) { Remove-Item $files -Recurse -Force }

# The text model is not in Git. tools/training makes it.
$chosen = Get-Content "$root/src/TypeWithVoice.Core/Models/default-model.json" | ConvertFrom-Json
$model = Join-Path $root 'models/text.gguf'
if (-not (Test-Path $model) -or (Get-FileHash $model).Hash -ne $chosen.sha256) { throw "Put $($chosen.name) in $model." }

dotnet publish "$root/src/TypeWithVoice.App" -c Release -r win-x64 --self-contained true -p:DebugType=none -o $files -v quiet
if ($LASTEXITCODE -ne 0) { throw 'The app was not published.' }

$compiler = @("$env:LOCALAPPDATA/Programs/Inno Setup 6/ISCC.exe", "${env:ProgramFiles(x86)}/Inno Setup 6/ISCC.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $compiler) { throw 'Install Inno Setup 6: winget install JRSoftware.InnoSetup' }

$version = (Get-Item "$files/TypeWithVoice.exe").VersionInfo.FileVersion
& $compiler /Q "/DAppVersion=$version" "/DAppFiles=$files" "$PSScriptRoot/TypeWithVoice.iss"
if ($LASTEXITCODE -ne 0) { throw 'The installer was not built.' }
Get-Item "$root/artifacts/TypeWithVoice-Setup.exe" | Select-Object FullName, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB) } }
