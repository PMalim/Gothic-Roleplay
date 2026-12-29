param(
    # Folder of the G2O 0.4.2 server (made from -ServerZip when missing).
    [string]$ServerDirectory = '',
    # The server-windows-x64 package from gothic-online.com (used only while there is no server folder).
    [string]$ServerZip = '',
    # data.xml of the Gothic client (NPC and item instances, animation lists of models); optional.
    [string]$DataFile = '',
    # Checkout of the SDK (plugin/), built to dist/windows-x64.
    [string]$PluginDirectory = '',
    # Leaves LAB_WEREWOLF.VDF, data.xml and mds.xml of the server as they are. Use it when creature-lab installed a newer pack there.
    [switch]$KeepCreatures
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $projectRoot
if (!$ServerDirectory) { $ServerDirectory = Join-Path $projectRoot 'runtime/gothic-roleplay-server' }
if (!$PluginDirectory) { $PluginDirectory = Join-Path $projectRoot '../../plugin' }
if (!$ServerZip) { $ServerZip = Join-Path $projectRoot 'build/g2o-server-windows-x64-0.4.2.0.zip' }
$serverRoot = [System.IO.Path]::GetFullPath($ServerDirectory)

if (!(Test-Path -LiteralPath (Join-Path $serverRoot 'G2O_Server.x64.exe'))) {
    if (!(Test-Path -LiteralPath $ServerZip)) { throw "There is no server in $serverRoot and no package $ServerZip (download server-windows-x64 from gothic-online.com)." }
    $unpack = Join-Path ([System.IO.Path]::GetTempPath()) ('g2o-npcb-' + [guid]::NewGuid().ToString('N'))
    Expand-Archive -LiteralPath $ServerZip -DestinationPath $unpack
    # The zip has the server either at its root or in a server-windows-x64 folder.
    $inner = Get-ChildItem -LiteralPath $unpack -Recurse -Filter 'G2O_Server.x64.exe' | Select-Object -First 1
    if (!$inner) { throw "There is no G2O_Server.x64.exe in $ServerZip." }
    New-Item -ItemType Directory -Force -Path $serverRoot | Out-Null
    Copy-Item -Path (Join-Path $inner.DirectoryName '*') -Destination $serverRoot -Recurse -Force
    Remove-Item -LiteralPath $unpack -Recurse -Force
    Write-Host "G2O server unpacked: $serverRoot"
}

# SDK 0.3: the .NET host, the native module, the CEF bridge and ProtocolGen come from one source, the plugin (the ABI has to match).
$pluginRoot = (Resolve-Path -LiteralPath $PluginDirectory).Path
$nativeRoot = Join-Path $pluginRoot 'dist/windows-x64/modules'
$native = Join-Path $nativeRoot 'g2o-csharp.x64.dll'
if (!(Test-Path -LiteralPath $native)) { throw "There is no $native. Build the plugin first: $pluginRoot\tools\Scripts\build.ps1 -Architecture x64" }
$newestSource = Get-ChildItem -LiteralPath (Join-Path $pluginRoot 'src/Native') -File | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($newestSource.LastWriteTime -gt (Get-Item -LiteralPath $native).LastWriteTime) {
    Write-Warning "The native module is older than native/$($newestSource.Name), rebuild the plugin (tools\Scripts\build.ps1)."
}
# Keep G2O's NPC and item indices aligned with the single DAT in the farm addon.
$installCreatures = Join-Path $projectRoot 'creature-lab/horse/horse2/install.ps1'
$serverData = Join-Path $serverRoot 'data.xml'
if (!$KeepCreatures) {
    if (Test-Path -LiteralPath $installCreatures) {
        & $installCreatures -ServerRoot $serverRoot -DataFile $DataFile
    } elseif ($DataFile) {
        Copy-Item -LiteralPath $DataFile -Destination $serverData
    }
}
if (!(Test-Path -LiteralPath $serverData)) { throw "There is no $serverData. Give -DataFile <data.xml made by the Gothic client>." }

# G2O accepts only the overlays listed in mds.xml.
$overlayList = Join-Path $serverRoot 'mds.xml'
$overlays = New-Object System.Xml.XmlDocument
$overlays.Load($overlayList)
foreach ($name in 'Humans_Ride_Bow.mds', 'Humans_Ride_Left.mds', 'Humans_Ride_Right.mds') {
    if (@($overlays.mds.name) -contains $name) { continue }
    $overlay = $overlays.CreateElement('name')
    $overlay.InnerText = $name
    $null = $overlays.DocumentElement.AppendChild($overlay)
}
$overlays.Save($overlayList)

$gamemode = Join-Path $serverRoot 'gamemodes/GothicRoleplay'
New-Item -ItemType Directory -Force -Path (Join-Path $serverRoot 'modules/csharp'), $gamemode | Out-Null
& dotnet publish (Join-Path $pluginRoot 'src/GothicOnline.Hosting') -c Release -o (Join-Path $serverRoot 'modules/csharp') -p:UseSharedCompilation=false -m:1 -nr:false
if ($LASTEXITCODE -ne 0) { throw 'Publishing the .NET host failed. Stop the server before updating the host.' }
# Content the project no longer has or has under another name; the publish below only adds files.
foreach ($old in 'npcs/hilda-rozmowa.json', 'npcs/owca.json', 'npcs/wilk.json', 'archetypes.json', 'trees/village.json', 'trees/bandits.json', 'trees/farm.json',
    'npcs/mirka.json', 'npcs/zbir.json', 'npcs/stary-wilk.json', 'npcs/black-wolf.json', 'npcs/giant-bug.json', 'npcs/giant-rat.json', 'npcs/goblin-black.json', 'npcs/goblin.json', 'npcs/harpy.json', 'npcs/ice-wolf.json', 'npcs/stone-golem.json', 'npcs/zombie.json') {
    Remove-Item -LiteralPath (Join-Path $gamemode "behaviors/$old") -Force -ErrorAction SilentlyContinue
}
# With hotReload = true in server/bootstrap.nut a running server picks this publish up without a restart.
& dotnet publish examples/GothicRoleplay/GothicRoleplay.csproj -c Release -o $gamemode "-p:G2OSdkDirectory=$(Join-Path $serverRoot 'modules/csharp')" -p:UseSharedCompilation=false -m:1 -nr:false
if ($LASTEXITCODE -ne 0) { throw 'Publishing GothicRoleplay failed.' }
Copy-Item -LiteralPath $native, (Join-Path $nativeRoot 'nethost.dll') -Destination (Join-Path $serverRoot 'modules')

if (!(Test-Path -LiteralPath (Join-Path $serverRoot 'config.original.xml'))) {
    Copy-Item -LiteralPath (Join-Path $serverRoot 'config.xml') -Destination (Join-Path $serverRoot 'config.original.xml')
}
Copy-Item -LiteralPath 'server/gothic-roleplay/config.xml' -Destination (Join-Path $serverRoot 'config.xml')
# The creature pack (horses, werewolf) is not in the public repository. The game works without it.
if (!(Test-Path -LiteralPath (Join-Path $serverRoot 'resources/LAB_WEREWOLF.VDF'))) {
    $serverConfig = Join-Path $serverRoot 'config.xml'
    $configText = [IO.File]::ReadAllText($serverConfig) -replace '(?m)^.*resources/LAB_WEREWOLF\.VDF.*\r?\n', ''
    [IO.File]::WriteAllText($serverConfig, $configText)
    Write-Warning 'There is no creature pack: horses and werewolves are not available.'
}
Copy-Item -LiteralPath 'server/gothic-roleplay/scripts.xml', 'server/gothic-roleplay/description.html' -Destination $gamemode
# Scripts from before the npc/ folder existed.
foreach ($old in 'actions', 'ai', 'view', 'camera', 'editor', 'navscan') {
    Remove-Item -LiteralPath (Join-Path $gamemode "npc-$old.nut") -Force -ErrorAction SilentlyContinue
}
# Folders and files from before the scripts were divided into client/ and server/.
foreach ($old in 'ui', 'npc', 'player', 'chat', 'menu', 'dialogue', 'lobby', 'prologue', 'bootstrap.nut', 'protocol.g.nut', 'cef-bridge.nut') {
    Remove-Item -LiteralPath (Join-Path $gamemode $old) -Recurse -Force -ErrorAction SilentlyContinue
}
# Scripts (docs/client-scripts.md, docs/native-ui.md): a mirror of the source folders, so renamed scripts do not linger.
& (Join-Path $PSScriptRoot 'build-lang.ps1')
foreach ($folder in 'client', 'server', 'lang') {
    $target = Join-Path $gamemode $folder
    if (Test-Path -LiteralPath $target) { Remove-Item -LiteralPath $target -Recurse -Force }
    Copy-Item -LiteralPath "server/gothic-roleplay/$folder" -Destination $target -Recurse
}
New-Item -ItemType Directory -Force -Path (Join-Path $gamemode 'resources'), (Join-Path $gamemode 'client/generated') | Out-Null
Copy-Item -LiteralPath 'server/gothic-roleplay/resources/NPCB_UI.VDF', 'server/gothic-roleplay/resources/NPCB_HEADS.VDF', 'server/gothic-roleplay/resources/RIDE_BOW.VDF' -Destination (Join-Path $gamemode 'resources')
# The C# CEF bridge (client half) for the tree editor.
Copy-Item -LiteralPath (Join-Path $pluginRoot 'src/Client/cef/bridge.nut') -Destination (Join-Path $gamemode 'client/generated/cef-bridge.nut')

# Tree editor page (CEF): a resource zip with the VDFS layout _WORK/DATA/WEB/<NAME> (upper-case names, like the CEF samples).
$webFiles = @(Get-ChildItem -LiteralPath 'examples/GothicRoleplay/Editor/web' -File) + @(Get-Item -LiteralPath (Join-Path $pluginRoot 'src/Client/cef/CSHARP-CEF.JS'))
$zipPath = Join-Path $gamemode 'resources/BT_EDITOR.ZIP'
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $zipPath) | Out-Null
Add-Type -AssemblyName System.IO.Compression
if (Test-Path -LiteralPath $zipPath) { Remove-Item -LiteralPath $zipPath -Force }
$stream = [IO.File]::Open($zipPath, [IO.FileMode]::CreateNew)
$archive = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($directory in '_WORK/', '_WORK/DATA/', '_WORK/DATA/WEB/') { [void]$archive.CreateEntry($directory) }
    foreach ($file in $webFiles) {
        $entry = $archive.CreateEntry('_WORK/DATA/WEB/' + $file.Name.ToUpperInvariant(), [IO.Compression.CompressionLevel]::Optimal)
        $output = $entry.Open()
        try { $bytes = [IO.File]::ReadAllBytes($file.FullName); $output.Write($bytes, 0, $bytes.Length) } finally { $output.Dispose() }
    }
    # The same script the web panel makes in Translation.PageScript.
    $utf8 = New-Object Text.UTF8Encoding($false)
    Add-Type -AssemblyName System.Web.Extensions
    $json = New-Object System.Web.Script.Serialization.JavaScriptSerializer
    $json.MaxJsonLength = [int]::MaxValue
    $texts = $json.DeserializeObject([IO.File]::ReadAllText((Join-Path $projectRoot 'server/gothic-roleplay/lang/pl.json'), $utf8))['panel']
    $bytes = $utf8.GetBytes('window.TRANSLATION = { "language": "pl", "texts": ' + $json.Serialize($texts) + ' };')
    $output = $archive.CreateEntry('_WORK/DATA/WEB/TEXTS.JS', [IO.Compression.CompressionLevel]::Optimal).Open()
    try { $output.Write($bytes, 0, $bytes.Length) } finally { $output.Dispose() }
} finally { $archive.Dispose(); $stream.Dispose() }
Write-Host "CEF editor: $zipPath ($($webFiles.Count) files)"
# Trees saved in the in-game editor also go to the project sources (not lost on the next deploy).
[IO.File]::WriteAllText((Join-Path $gamemode 'editor-source.txt'), (Resolve-Path 'examples/GothicRoleplay/behaviors').Path)
# Client half of the typed protocol, from the [Message] types of the published gamemode.
& dotnet run --project (Join-Path $pluginRoot 'tools/ProtocolGen') -c Release -- (Join-Path $gamemode 'GothicRoleplay.dll') (Join-Path $gamemode 'client/generated/protocol.g.nut') --cef
if ($LASTEXITCODE -ne 0) { throw 'Making the client protocol failed (tools/ProtocolGen).' }
# G2O rebuilds its resource / script cache on start; a stale one would serve the old client scripts.
Remove-Item -LiteralPath (Join-Path $serverRoot 'cache') -Recurse -Force -ErrorAction SilentlyContinue
Copy-Item -LiteralPath 'server/gothic-roleplay/start-server.cmd', 'server/gothic-roleplay/README-GOTHIC-ROLEPLAY.md' -Destination $serverRoot
# Only the scripts: database/data and config/postgres.env belong to the server and are never touched here.
New-Item -ItemType Directory -Force -Path (Join-Path $serverRoot 'database') | Out-Null
Copy-Item -LiteralPath 'server/gothic-roleplay/database/start-database.ps1', 'server/gothic-roleplay/database/docker-compose.yml' -Destination (Join-Path $serverRoot 'database')
Write-Host "Ready: $serverRoot\start-server.cmd"
