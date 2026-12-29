# lang/pl.json -> client/lang/lang.g.nut: G2O scripts cannot read files on the client, so the translation travels as a script.
param([string]$Language = 'pl')
$ErrorActionPreference = 'Stop'
$folder = Join-Path (Split-Path -Parent $PSScriptRoot) 'server/gothic-roleplay'
$utf8 = New-Object System.Text.UTF8Encoding($false)
# ConvertFrom-Json refuses keys that differ only in letter case, e.g. "Preview" and "preview".
Add-Type -AssemblyName System.Web.Extensions
$reader = New-Object System.Web.Script.Serialization.JavaScriptSerializer
$reader.MaxJsonLength = [int]::MaxValue
$texts = $reader.DeserializeObject([IO.File]::ReadAllText((Join-Path $folder "lang/$Language.json"), $utf8))['client']

function ConvertTo-Literal([string]$text) {
    return '"' + $text.Replace('\', '\\').Replace('"', '\"').Replace("`r", '').Replace("`n", '\n') + '"'
}

$lines = @($texts.GetEnumerator() | ForEach-Object { "    [$(ConvertTo-Literal $_.Key)] = $(ConvertTo-Literal $_.Value)," })
$script = "// Generated from $Language.json by scripts/build-lang.ps1. Do not edit.`nLangTexts <- {`n" + ($lines -join "`n") + "`n};`n"
[IO.File]::WriteAllText((Join-Path $folder 'client/lang/lang.g.nut'), $script, $utf8)
Write-Host "Client texts ($Language): $($lines.Count)."
