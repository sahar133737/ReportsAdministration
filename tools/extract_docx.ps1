param(
    [string]$DocxPath,
    [string]$OutPath
)

$temp = Join-Path $env:TEMP "pp_report_extract"
if (Test-Path $temp) { Remove-Item $temp -Recurse -Force }
New-Item -ItemType Directory -Path $temp | Out-Null
Copy-Item $DocxPath (Join-Path $temp "doc.zip")
Expand-Archive -Path (Join-Path $temp "doc.zip") -DestinationPath (Join-Path $temp "unzipped") -Force

[xml]$xml = Get-Content (Join-Path $temp "unzipped\word\document.xml") -Encoding UTF8
$ns = @{ w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main" }
$paras = Select-Xml -Xml $xml -XPath "//w:p" -Namespace $ns
$lines = New-Object System.Collections.Generic.List[string]
foreach ($p in $paras) {
    $texts = Select-Xml -Xml $p.Node -XPath ".//w:t" -Namespace $ns
    $line = ($texts | ForEach-Object { $_.Node.InnerText }) -join ""
    if ($line.Trim().Length -gt 0) { [void]$lines.Add($line) }
}
$lines | Out-File $OutPath -Encoding UTF8
Write-Output "Lines: $($lines.Count)"
