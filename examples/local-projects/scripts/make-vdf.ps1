<#
.SYNOPSIS
    Składa płaski plik VDF (archiwum Gothica) z podanych plików — addon dla serwera G2O (<resource vdf="..." />).

.DESCRIPTION
    Format VDFS 2.00 bez podkatalogów (G2O: pliki VDF mają płaską strukturę, gra znajduje plik po nazwie z dowolnego
    katalogu). Nazwy wpisów są zapisywane wielkimi literami.

.EXAMPLE
    .\scripts\make-vdf.ps1 -Out server\bot-arena\resources\BOTARENA_TOWER.VDF -Files assets\tower\dat\GOTHIC.DAT, assets\tower\mds\Tower.mds
#>
param(
    [Parameter(Mandatory)] [string]$Out,
    [Parameter(Mandatory)] [string[]]$Files,
    [string]$Comment = 'BotArena addon (made by scripts/make-vdf.ps1)'
)
$ErrorActionPreference = 'Stop'

Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

public static class VdfWriter
{
    private const int HeaderSize = 296, EntrySize = 80;

    public static void Write(string outPath, IList<string> files, string comment)
    {
        var names = new List<string>();
        var data = new List<byte[]>();
        foreach (string file in files)
        {
            string name = Path.GetFileName(file).ToUpperInvariant();
            if (name.Length > 64) throw new ArgumentException("Nazwa za dluga dla VDF: " + name);
            if (names.Contains(name)) throw new ArgumentException("Powtorzona nazwa w VDF: " + name);
            names.Add(name);
            data.Add(File.ReadAllBytes(file));
        }

        uint dataStart = (uint)(HeaderSize + names.Count * EntrySize);
        uint offset = dataStart;
        using (var stream = new FileStream(outPath, FileMode.Create, FileAccess.Write))
        using (var writer = new BinaryWriter(stream))
        {
            byte[] commentBytes = new byte[256];
            for (int i = 0; i < commentBytes.Length; i++) commentBytes[i] = 0x1A;
            byte[] text = Encoding.GetEncoding(28591).GetBytes(comment + "\r\n");
            Array.Copy(text, commentBytes, Math.Min(text.Length, 255));
            writer.Write(commentBytes);
            writer.Write(Encoding.ASCII.GetBytes("PSVDSC_V2.00\n\r\n\r"));
            writer.Write((uint)names.Count);          // entries
            writer.Write((uint)names.Count);          // files
            writer.Write(DosTime(DateTime.Now));      // timestamp
            uint total = 0;
            foreach (byte[] d in data) total += (uint)d.Length;
            writer.Write(total);                      // size of the data region (file length minus header and catalog)
            writer.Write((uint)HeaderSize);           // root catalog offset
            writer.Write((uint)0x50);                 // version

            for (int i = 0; i < names.Count; i++)
            {
                byte[] nameBytes = new byte[64];
                for (int k = 0; k < 64; k++) nameBytes[k] = 0x20;
                byte[] n = Encoding.GetEncoding(28591).GetBytes(names[i]);
                Array.Copy(n, nameBytes, n.Length);
                writer.Write(nameBytes);
                writer.Write(offset);
                writer.Write((uint)data[i].Length);
                // Type flags (checked against real VDFs): 0x40000000 = last entry of the list, 0x80000000 = DIRECTORY.
                // The last file must carry 0x40000000: with 0x80000000 the game takes it for a directory and never loads it.
                writer.Write(i == names.Count - 1 ? 0x40000000u : 0u);
                writer.Write((uint)0x20);                                // archive attribute
                offset += (uint)data[i].Length;
            }
            foreach (byte[] d in data) writer.Write(d);
        }
    }

    private static uint DosTime(DateTime t)
    {
        uint date = (uint)(((t.Year - 1980) << 9) | (t.Month << 5) | t.Day);
        uint time = (uint)((t.Hour << 11) | (t.Minute << 5) | (t.Second / 2));
        return (date << 16) | time;
    }
}
'@

$resolved = foreach ($f in $Files) { (Resolve-Path -LiteralPath $f).Path }
# Ścieżka względem katalogu PowerShella (nie bieżącego katalogu procesu .NET, który bywa inny).
$outPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $outPath) | Out-Null
[VdfWriter]::Write($outPath, [string[]]@($resolved), $Comment)
$item = Get-Item -LiteralPath $outPath
Write-Host ("VDF: {0} ({1:N1} MB, {2} plikow)" -f $item.FullName, ($item.Length / 1MB), $resolved.Count)
