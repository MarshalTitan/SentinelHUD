param(
    [Parameter(Mandatory = $true)]
    [string]$PackagePath,

    [Parameter(Mandatory = $true)]
    [string]$ExpectedVersion,

    [string]$ExpectedSentinelCoreUiVersion = '0.4.1.0'
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $PackagePath -PathType Leaf)) {
    throw "Package not found: $PackagePath"
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $PackagePath))
try {
    $entries = @($archive.Entries)
    $names = @($entries | ForEach-Object { $_.FullName.Replace('\', '/') })
    $required = @(
        'SentinelHUD.dll',
        'SentinelHUD.json',
        'SentinelHUD.deps.json',
        'SentinelHUD.Core.dll',
        'SentinelCore.dll',
        'SentinelCore.Dalamud.dll',
        'SentinelCore.UI.dll',
        'assets/icon.png'
    )

    foreach ($name in $required) {
        if ($names -notcontains $name) {
            throw "Package is missing required entry '$name'."
        }
    }

    $coreUiEntry = $entries | Where-Object FullName -eq 'SentinelCore.UI.dll' | Select-Object -First 1
    $temporaryCoreUi = Join-Path ([System.IO.Path]::GetTempPath()) ("SentinelCore.UI-{0}.dll" -f [Guid]::NewGuid())
    try {
        [System.IO.Compression.ZipFileExtensions]::ExtractToFile($coreUiEntry, $temporaryCoreUi, $true)
        $coreUiVersion = [System.Reflection.AssemblyName]::GetAssemblyName($temporaryCoreUi).Version.ToString()
        if ($coreUiVersion -ne $ExpectedSentinelCoreUiVersion) {
            throw "SentinelCore.UI assembly version '$coreUiVersion' does not match '$ExpectedSentinelCoreUiVersion'."
        }
    }
    finally {
        Remove-Item -LiteralPath $temporaryCoreUi -Force -ErrorAction SilentlyContinue
    }

    if ($names | Where-Object { $_ -match '(^|/)(obj|bin|tests|external)/' }) {
        throw 'Package contains a source, test, external, or build-directory entry.'
    }

    $manifestEntry = $entries | Where-Object FullName -eq 'SentinelHUD.json' | Select-Object -First 1
    $reader = [System.IO.StreamReader]::new($manifestEntry.Open())
    try {
        $manifest = $reader.ReadToEnd() | ConvertFrom-Json
    }
    finally {
        $reader.Dispose()
    }

    if ($manifest.InternalName -ne 'SentinelHUD') {
        throw "Unexpected InternalName '$($manifest.InternalName)'."
    }
    if ($manifest.AssemblyVersion -ne $ExpectedVersion) {
        throw "Manifest version '$($manifest.AssemblyVersion)' does not match '$ExpectedVersion'."
    }
    if ([int]$manifest.DalamudApiLevel -ne 15) {
        throw "Unexpected Dalamud API level '$($manifest.DalamudApiLevel)'."
    }
    if ($manifest.RepoUrl -ne 'https://github.com/MarshalTitan/SentinelHUD') {
        throw "Unexpected RepoUrl '$($manifest.RepoUrl)'."
    }

    # Keep project, installed template, catalog and public ZIP wording consistent.
    $repositoryRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
    [xml]$project = Get-Content -LiteralPath (Join-Path $repositoryRoot 'src/SentinelHUD/SentinelHUD.csproj') -Raw
    $expectedDescription = [string]$project.Project.PropertyGroup.Description
    $template = Get-Content -LiteralPath (Join-Path $repositoryRoot 'src/SentinelHUD/SentinelHUD.json') -Raw | ConvertFrom-Json
    $catalog = @(Get-Content -LiteralPath (Join-Path $repositoryRoot 'repo.json') -Raw | ConvertFrom-Json)[0]
    if ([string]::IsNullOrWhiteSpace($expectedDescription) -or $manifest.Description -cne $expectedDescription -or $template.Description -cne $expectedDescription -or $catalog.Description -cne $expectedDescription) {
        throw 'Project, installed template, catalog and packaged descriptions must agree.'
    }

    $icon = $entries | Where-Object { $_.FullName.Replace('\', '/') -eq 'assets/icon.png' } | Select-Object -First 1
    $iconStream = $icon.Open()
    try {
        $signature = [byte[]]::new(8)
        if ($iconStream.Read($signature, 0, $signature.Length) -ne $signature.Length `
            -or $signature[0] -ne 0x89 `
            -or $signature[1] -ne 0x50 `
            -or $signature[2] -ne 0x4E `
            -or $signature[3] -ne 0x47) {
            throw 'Packaged icon does not have a valid PNG signature.'
        }
    }
    finally {
        $iconStream.Dispose()
    }

    # Core keeps stable assembly versions. Verify every DLL against the actual pinned release bytes.
    function Get-EntryHash([System.IO.Compression.ZipArchiveEntry]$Entry) {
        $stream = $Entry.Open()
        try { return (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash }
        finally { $stream.Dispose() }
    }
    $root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
    $pin = Get-Content -LiteralPath (Join-Path $root 'sentinelcore-packages.json') -Raw | ConvertFrom-Json
    $bundled = @($archive.Entries | Where-Object { $_.Name -like 'SentinelCore*.dll' })
    if ($bundled.Count -ne $pin.packages.Count) { throw 'Unexpected number of SentinelCore libraries.' }
    foreach ($package in $pin.packages) {
        $path = Join-Path $root ".packages/SentinelCore/$($pin.release)/$($package.file)"
        if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $package.sha256) {
            throw "Unexpected package hash for $($package.file)"
        }
        $source = [System.IO.Compression.ZipFile]::OpenRead($path)
        try {
            $original = @($source.Entries | Where-Object { $_.FullName -like 'lib/*' -and $_.Name -ceq $package.assembly })
            $copy = @($bundled | Where-Object FullName -CEQ $package.assembly)
            if ($original.Count -ne 1 -or $copy.Count -ne 1 -or
                (Get-EntryHash $original[0]) -ne (Get-EntryHash $copy[0])) {
                throw "Bundled $($package.assembly) does not match $($package.file)"
            }
        }
        finally { $source.Dispose() }
    }

    $icons = @($archive.Entries | Where-Object { $_.FullName.Replace('\', '/') -ceq 'assets/icon.png' })
    $iconHash = (Get-FileHash -LiteralPath (Join-Path $root 'assets/icon.png') -Algorithm SHA256).Hash
    if ($icons.Count -ne 1 -or (Get-EntryHash $icons[0]) -ne $iconHash -or $manifest.Author -cne 'MTitan' -or
        $manifest.IconUrl -cne "https://raw.githubusercontent.com/MarshalTitan/$($manifest.InternalName)/main/assets/icon.png") {
        throw 'The packaged shield, installer icon URL or public author changed.'
    }
}
finally {
    $archive.Dispose()
}

Write-Host "Validated Sentinel HUD package $ExpectedVersion at $PackagePath"
