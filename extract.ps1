$diff = cm diff sh:4
foreach ($line in $diff) {
    if ($line -match '^A "?(.*?)"?$') {
        $fullPath = $matches[1]
        
        if ($fullPath -match 'codeandweb\.com') { continue }
        if ($fullPath -match 'Sky') { continue }
        
        $realPath = $fullPath
        if ($fullPath -match '^\(name_conflict\)_(.+)$') {
            $realPath = $matches[1]
        }
        
        if ($realPath -match '\.(prefab|meta|mat|png|asset|cs|anim|controller|tpsheet)$') {
            $dir = Split-Path -Parent $realPath
            if ($dir -ne "") {
                if (Test-Path $dir -PathType Leaf) {
                    Write-Host "Removing file blocking directory: $dir"
                    Remove-Item $dir -Force
                }
                if (!(Test-Path $dir)) {
                    New-Item -ItemType Directory -Force -Path $dir | Out-Null
                }
            }
            Write-Host "Extracting $realPath"
            
            if ($fullPath -match '\(') {
                cm cat "rev:$fullPath#sh:4" --file="$realPath" 2>$null
            } else {
                cm cat "`"$fullPath`"@sh:4" --file="$realPath" 2>$null
            }
        }
    }
}
Write-Host "PS extraction done"
