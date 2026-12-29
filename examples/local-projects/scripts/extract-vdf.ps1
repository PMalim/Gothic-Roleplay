<#
.SYNOPSIS
    Rozpakowuje plaski plik VDF (jak te z make-vdf.ps1) do katalogu i wypisuje liste plikow w kolejnosci z archiwum.

.DESCRIPTION
    Uzywane do przebudowy addonu: rozpakuj, podmien pliki (np. VISUALFX.DAT / PARTICLEFX.DAT), zloz z powrotem make-vdf.ps1
    z ta sama lista. Format VDFS 2.00: naglowek 296 B, wpisy po 80 B (nazwa 64 B, offset, rozmiar, typ, atrybuty).

.EXAMPLE
    .\scripts\extract-vdf.ps1 -Vdf server\bot-arena\resources\BOTARENA_TOWER.VDF -To $env:TEMP\tower
#>
param(
    [Parameter(Mandatory)] [string]$Vdf,
    [Parameter(Mandatory)] [string]$To,
    # Tylko te pliki (nazwy, bez wielkosci liter); puste = wszystkie.
    [string[]]$Only = @()
)
$ErrorActionPreference = 'Stop'
$path = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Vdf)
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($To)
New-Item -ItemType Directory -Force -Path $out | Out-Null
$bytes = [IO.File]::ReadAllBytes($path)
$count = [BitConverter]::ToUInt32($bytes, 272)
$root = [BitConverter]::ToUInt32($bytes, 288)
$files = @()
for ($i = 0; $i -lt $count; $i++) {
    $at = $root + $i * 80
    $name = [Text.Encoding]::ASCII.GetString($bytes, $at, 64).TrimEnd([char]0, [char]32)
    $offset = [BitConverter]::ToUInt32($bytes, $at + 64)
    $size = [BitConverter]::ToUInt32($bytes, $at + 68)
    $type = [BitConverter]::ToUInt32($bytes, $at + 72)
    if ($type -band 0x80000000 -and $size -eq 0 -and $offset -lt $count) { continue }   # directory entry (not in flat archives)
    if ($Only.Count -gt 0 -and -not ($Only | Where-Object { $_ -ieq $name })) { continue }
    $file = Join-Path $out $name
    $data = New-Object byte[] $size
    [Array]::Copy($bytes, $offset, $data, 0, $size)
    [IO.File]::WriteAllBytes($file, $data)
    $files += [pscustomobject]@{ Name = $name; Size = $size }
}
$files
