using System.Text.Json.Nodes;
using GothicRoleplay.Npcs;
using GothicRoleplay.Npcs.Authoring;
using GothicRoleplay.Panel.Content;
using GothicRoleplay.Panel.Http;
using GothicRoleplay.Storage;
using GothicRoleplay.Rules;
using GothicRoleplay.WorldData;

namespace GothicRoleplay;

/// <summary>Panel: the sheet of an NPC, dictionaries for forms and orders for characters.</summary>
public sealed partial class Gamemode
{
    private void AddNpcRoutes(PanelRoutes routes)
    {
        routes.Get("/api/catalog", async _ => await game.Ask(DescribeCatalog));
        routes.Get("/api/npc", async request =>
        {
            string key = request.Query("key");
            BehaviorContent content = await game.Ask(() => director.Content);
            return DescribeNpc(key, content, await game.Ask(() => DescribeState(key)));
        });
        routes.Post("/api/npc/act", async request => new { text = await game.Ask(() => ActOnNpc(request)) });
        AddNpcFileRoutes(routes);
    }

    private object? DescribeState(string key)
    {
        if (AgentWith(key) is not { } agent)
        {
            return null;
        }

        return new
        {
            map = DescribeOnMap(agent),
            instance = agent.Spec.Instance.Value,
            community = director.CommunityOf(agent.Faction),
            path = agent.Tree?.ActivePathText() ?? "",
            needs = agent.Spec.Resident.Needs.Keys.ToDictionary(need => need, need => Math.Round(agent.Need(need), 2)),
        };
    }

    private object DescribeNpc(string key, BehaviorContent content, object? state)
    {
        string id = key.StartsWith(NpcBook.KeyPrefix, StringComparison.Ordinal) ? key[NpcBook.KeyPrefix.Length..] : "";
        ContentFile? file = content.Npcs.Files.ContainsKey(id) ? contentStore.Find(PathOf(id)) : null;
        Resident? resident = content.Khorinis.Find(key);
        bool isOwn = resident?.IsCustom ?? key.StartsWith(NpcBook.KeyPrefix, StringComparison.Ordinal);
        if (state is null && resident is null && file is null)
        {
            throw new PanelException(Tr("There is no such character."), 404);
        }

        return new
        {
            key,
            isOwn,
            state,
            file = file is null ? null : new { id, json = JsonNode.Parse(file.Text, documentOptions: Json.DocumentOptions), file.Version },
            // Residents of the game world: what the page edits goes to resident-edits.json.
            resident = isOwn || resident is null ? null : ResidentSheet.Write(resident),
            original = isOwn || KhorinisMap.Load(content.Source).Find(key) is not { } original ? null : ResidentSheet.Write(original),
            residentVersion = contentStore.Find(ResidentEdits.FileName)?.Version ?? "",
        };
    }

    private static string PathOf(string npc) => $"{NpcBook.DirectoryName}/{npc}.json";

    private string ActOnNpc(PanelRequest request)
    {
        string key = request.DemandText("key");
        NpcAgent agent = AgentWith(key) ?? throw new PanelException(Tr("There is no such character."), 404);
        string done;
        switch (request.DemandText("act"))
        {
            case "move" when agent.Npc is { IsValid: true } npc && agent.IsAlive:
                var place = new Position(request.Real("x"), request.Real("y"), request.Real("z"));
                director.Commands.Prepare(agent);
                npc.Position = place;
                agent.Position = place;
                agent.Wake = true;
                done = Tr($"moved to {place.X:0}, {place.Y:0}, {place.Z:0}");
                break;

            case "kill" when agent.Npc is { IsValid: true } npc && agent.IsAlive:
                npc.Health = 0;
                director.Kill(agent, null, null);
                done = Tr("kill");
                break;

            case "revive" when director.Fallen.Contains(key):
                store?.DeleteDeaths(director.Revive(fallen => fallen.Key == key));
                done = Tr("back to life");
                break;

            default:
                throw new PanelException(Tr("This cannot be done now: the character is dead or just coming back."));
        }

        Report(request, $"{agent.Name}: {done}");
        return done;
    }
}
