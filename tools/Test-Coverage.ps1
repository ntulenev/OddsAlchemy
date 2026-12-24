# Collect a fresh run or summarize an existing directory of OpenCover reports.
param([string]$ResultsDirectory)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (!$ResultsDirectory) {
    $ResultsDirectory = Join-Path $root "artifacts/coverage/$([guid]::NewGuid())"
    dotnet test (Join-Path $root 'OddsAlchemy.slnx') -c Release `
        --settings (Join-Path $PSScriptRoot 'coverage.runsettings') `
        --results-directory $ResultsDirectory
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
}

# The same production method can run in multiple test assemblies.
# Merge hits by source line and IL branch path before computing percentages.
$reports = @(Get-ChildItem -LiteralPath $ResultsDirectory -Filter coverage.opencover.xml -Recurse)
if (!$reports.Count) { throw "No OpenCover reports under $ResultsDirectory." }
$modules = @{}
foreach ($report in $reports) {
    [xml]$coverage = Get-Content -LiteralPath $report.FullName -Raw
    foreach ($module in $coverage.SelectNodes('//Module')) {
        $name = $module.ModuleName
        if (!$modules.ContainsKey($name)) {
            $modules[$name] = @{ Lines = @{}; Branches = @{} }
        }
        $hits = $modules[$name]
        $files = @{}
        foreach ($file in $module.SelectNodes('Files/File')) {
            $files[$file.uid] = $file.fullPath
        }
        foreach ($method in $module.SelectNodes('Classes/Class/Methods/Method')) {
            foreach ($point in $method.SelectNodes('SequencePoints/SequencePoint')) {
                $key = "$($files[$point.fileid])|$($point.sl)"
                $hits.Lines[$key] = $hits.Lines[$key] -or [long]$point.vc -gt 0
            }
            foreach ($point in $method.SelectNodes('BranchPoints/BranchPoint')) {
                $key = $files[$point.fileid], $method.Name, $point.offset,
                    $point.path, $point.offsetend -join '|'
                $hits.Branches[$key] = $hits.Branches[$key] -or [long]$point.vc -gt 0
            }
        }
    }
}

function Format-CoverageMetric([int]$Hit, [int]$Total) {
    if (!$Total) { return 'n/a' }
    return '{0}/{1} ({2:P2})' -f $Hit, $Total, ($Hit / $Total)
}

if (!$modules.Count) { throw 'No production modules found.' }
$lines = $coveredLines = $branches = $coveredBranches = 0
foreach ($name in $modules.Keys | Sort-Object) {
    $hits = $modules[$name]
    $lineCount = @($hits.Lines.Values -eq $true).Count
    $branchCount = @($hits.Branches.Values -eq $true).Count
    $coveredLines += $lineCount
    $coveredBranches += $branchCount
    $lines += $hits.Lines.Count
    $branches += $hits.Branches.Count
    [pscustomobject]@{
        Assembly = $name
        Lines = Format-CoverageMetric $lineCount $hits.Lines.Count
        Branches = Format-CoverageMetric $branchCount $hits.Branches.Count
    }
}
[pscustomobject]@{
    Assembly = 'Total'
    Lines = Format-CoverageMetric $coveredLines $lines
    Branches = Format-CoverageMetric $coveredBranches $branches
}
