using GothicRoleplay;
using GothicRoleplay.Definitions;
using GothicRoleplay.Generation;

// Offline checks of the GothicRoleplay gamemode: the engine of behaviour trees, the shipped content and the rules of the game.
if (Commands.TryRun(args))
{
    return 0;
}

// CHECKS=database, panel or story runs one part, so all three can run at the same time. Without it everything runs.
string? part = Environment.GetEnvironmentVariable("CHECKS");
var run = new CheckRun();
CheckThat check = run.Check;
Action<string, bool> named = (name, isMet) => run.Check(name, isMet);
Action<bool, string> plain = (isMet, name) => run.Check(name, isMet);

RidingChecks.Run(check);
IdentityChecks.Run(check);
RelationChecks.Run(check);
SpeechChecks.Run(check);
PlayerChecks.Run(check);

// Only with GOTHIC_ROLEPLAY_TEST_DB set to an env file.
if (part is null or "database" && Environment.GetEnvironmentVariable("GOTHIC_ROLEPLAY_TEST_DB") is { Length: > 0 } databaseFile)
{
    await DatabaseChecks.Run(databaseFile, check);
}

if (part == "database")
{
    return run.Summary();
}

string directory = args.Length > 0 ? Path.GetFullPath(args[0]) : CheckPaths.Content;
BehaviorContent content = BehaviorContent.Load(directory);
NodeRegistry registry = Gamemode.CreateRegistry(_ => { });

ItemBookChecks.Run(content, check);
CraftingChecks.Run(content, check);
ItemUseChecks.Run(check);
BonusChecks.Run(check);

CompositeChecks.Run(check);
DecoratorChecks.Run(check);
UtilityChecks.Run(check);
DefinitionChecks.Run(registry, check);

if (part is null or "panel")
{
    await PanelChecks.Run(directory, content, named);
}

if (part == "panel")
{
    return run.Summary();
}

if (Environment.GetEnvironmentVariable("FINGERPRINTS") is { Length: > 0 } fingerprints)
{
    Fingerprints.Write(fingerprints, content, registry);
    return 0;
}

ContentChecks.Run(content, registry, check);
NpcGearChecks.Run(check);
SocialMemoryChecks.Run(content, check);
KhorinisChecks.Run(content, registry, check);
MarketChecks.Run(content, named);
LifeChecks.Run(content, plain);
WorldChestChecks.Run(content, plain);
LivestockChecks.Run(content, plain);
AdminChecks.Run(plain);
AreaChecks.Run(content, directory, plain);
BuildingChecks.Run(directory, plain);
PrologueChecks.Run(content, named);
GearChecks.Run(content, named);
PursuitChecks.Run(named);
HelpChecks.Run(named);
BehaviorChecks.Run(content, registry, named);

EditorDocumentChecks.Run(content, registry, check);
EditorLiveChecks.Run(content, registry, check, directory);

NavMapChecks.Run(check);
RouteChecks.Run(content, directory, check);
WalkChecks.Run(named, Path.GetFullPath(Path.Combine(directory, "../Nav/farm.nav")), content);

Console.WriteLine($"Content: {content.Khorinis.Residents.Count} characters, {content.Blocks.Blocks.Count} blocks, {content.Trees.Names.Count()} trees, {content.Places.All.Count} places.");
InstanceChecks.Run(content, directory, check);
RuleChecks.Run(content, named);
DialogueChecks.Run(content, named);
MissionChecks.Run(content, named);
FieldChecks.Run(content, named);
BedChecks.Run(content, named);
TerritoryChecks.Run(content, named);
RescueChecks.Run(content, named);
NpcRescueChecks.Run(content, registry, named);
CompanyChecks.Run(content, registry, named);
FightChecks.Run(content, registry, named);
DayChecks.Run(content, registry, named);
PersonChecks.Run(content, named);
FarmChecks.Run(content, named);
AkilChecks.Run(content, named);

return run.Summary();
