$ErrorActionPreference = 'Stop'

$archives = @(
    @{
        Name = 'Assets.zip'
        Pattern = 'Assets.zip.part-*'
        Sha256 = '7A01FE089EBD73BAF9B9FFF137A95CEAD62352A5F351D774692815C3F8F18C9E'
    },
    @{
        Name = 'DuckiDemo.zip'
        Pattern = 'DuckiDemo.zip.part-*'
        Sha256 = '903F882022E143EC667971F4FDC9D6C0A95208C0D9632811080A9BB10DC94FFB'
    }
)

foreach ($archive in $archives) {
    $parts = @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter $archive.Pattern | Sort-Object Name)
    if ($parts.Count -eq 0) {
        throw "No parts found for $($archive.Name)."
    }

    $outputPath = Join-Path $PSScriptRoot $archive.Name
    $output = [System.IO.File]::Create($outputPath)
    try {
        foreach ($part in $parts) {
            $input = [System.IO.File]::OpenRead($part.FullName)
            try {
                $input.CopyTo($output)
            }
            finally {
                $input.Dispose()
            }
        }
    }
    finally {
        $output.Dispose()
    }

    $actualHash = (Get-FileHash -LiteralPath $outputPath -Algorithm SHA256).Hash
    if ($actualHash -ne $archive.Sha256) {
        throw "Checksum mismatch for $($archive.Name): $actualHash"
    }

    Write-Host "Restored $($archive.Name) ($($parts.Count) parts)."
}
