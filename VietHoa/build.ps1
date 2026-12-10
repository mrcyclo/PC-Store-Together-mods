param(
    [string]$GameRoot = (Resolve-Path "$PSScriptRoot\..\..").Path
)

$ErrorActionPreference = "Stop"
$pluginDir = Join-Path $GameRoot "BepInEx\plugins\PCStoreVietHoa"

dotnet build "$PSScriptRoot\PCStoreVietHoa.csproj" -c Release
if ($LASTEXITCODE -ne 0) { throw "Build failed" }

New-Item -ItemType Directory -Force $pluginDir | Out-Null
Copy-Item "$PSScriptRoot\bin\Release\PCStoreVietHoa.dll" (Join-Path $pluginDir "PCStoreVietHoa.dll") -Force
Copy-Item "$PSScriptRoot\vi.tsv" (Join-Path $pluginDir "vi.tsv") -Force

Write-Host "Da cai mod vao: $pluginDir"
