param([string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$output = Join-Path $root 'artifacts/packages'
$common = Get-Item -LiteralPath (Join-Path $root 'Common/Phiale.Design.Common/Phiale.Design.Common.csproj')
$platforms = Get-ChildItem (Join-Path $root 'Platforms') -Recurse -Filter *.csproj
foreach ($project in @($common) + @($platforms)) {
    dotnet pack $project.FullName -c $Configuration --nologo -o $output -p:GeneratePackageOnBuild=false
    if ($LASTEXITCODE -ne 0) { throw "Packing failed: $($project.Name)" }
}
Write-Output "Packages: $output"
