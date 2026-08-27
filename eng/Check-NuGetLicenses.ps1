[CmdletBinding()]
param(
    [string]$RepositoryRoot = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'

$allowedLicenseExpressions = [System.Collections.Generic.HashSet[string]]::new(
    [System.StringComparer]::OrdinalIgnoreCase)
[void]$allowedLicenseExpressions.Add('MIT')
[void]$allowedLicenseExpressions.Add('Apache-2.0')

$assetFiles = Get-ChildItem -Path (
    Join-Path $RepositoryRoot 'src'), (
    Join-Path $RepositoryRoot 'tests') -Filter project.assets.json -Recurse -File

if ($assetFiles.Count -eq 0) {
    throw 'project.assets.json не найден. Сначала выполните dotnet restore.'
}

$packagesByIdentity = @{}
foreach ($assetFile in $assetFiles) {
    $assets = Get-Content -Raw -LiteralPath $assetFile.FullName | ConvertFrom-Json -AsHashtable
    $packageRoot = @($assets.packageFolders.Keys)[0]

    foreach ($library in $assets.libraries.GetEnumerator()) {
        if ($library.Value.type -ne 'package') {
            continue
        }

        $separatorIndex = $library.Key.LastIndexOf('/')
        $packageId = $library.Key.Substring(0, $separatorIndex)
        $packageVersion = $library.Key.Substring($separatorIndex + 1)
        $identity = "$packageId/$packageVersion"

        if ($packagesByIdentity.ContainsKey($identity)) {
            continue
        }

        $packageDirectory = Join-Path $packageRoot $library.Value.path
        $nuspecFile = Get-ChildItem -LiteralPath $packageDirectory -Filter *.nuspec -File |
            Select-Object -First 1

        $licenseExpression = $null
        if ($null -ne $nuspecFile) {
            [xml]$nuspec = Get-Content -Raw -LiteralPath $nuspecFile.FullName
            $licenseNode = $nuspec.package.metadata.license
            if ($null -ne $licenseNode -and $licenseNode.type -eq 'expression') {
                $licenseExpression = $licenseNode.InnerText.Trim()
            }
        }

        $packagesByIdentity[$identity] = [pscustomobject]@{
            Package = $packageId
            Version = $packageVersion
            License = if ($licenseExpression) { $licenseExpression } else { 'REVIEW_REQUIRED' }
            Allowed = $licenseExpression -and $allowedLicenseExpressions.Contains($licenseExpression)
        }
    }
}

$results = @($packagesByIdentity.Values | Sort-Object Package, Version)
$results | Format-Table Package, Version, License -AutoSize

$rejectedPackages = @($results | Where-Object { -not $_.Allowed })
if ($rejectedPackages.Count -gt 0) {
    $rejectedIdentities = $rejectedPackages |
        ForEach-Object { "$($_.Package)/$($_.Version) [$($_.License)]" }
    throw "Найдены неразрешённые или неописанные лицензии: $($rejectedIdentities -join ', ')"
}

Write-Host "Проверено пакетов: $($results.Count). Разрешены только MIT и Apache-2.0."
