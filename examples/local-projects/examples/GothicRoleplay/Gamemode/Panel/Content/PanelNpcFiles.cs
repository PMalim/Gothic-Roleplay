using System.Text.Json;
using System.Text.Json.Nodes;
using GothicOnline.Api;
using GothicRoleplay.Dialogues;
using GothicRoleplay.Npcs;
using GothicRoleplay.Npcs.Authoring;
using GothicRoleplay.Panel.Content;
using GothicRoleplay.Panel.Http;
using GothicRoleplay.Storage;
using GothicRoleplay.WorldData;

namespace GothicRoleplay;

/// <summary>Panel: saving characters, conversations and changes of residents.</summary>
public sealed partial class Gamemode
{
    private static readonly PlayerVisual NewcomerLook = new("HUM_BODY_NAKED0", 1, "HUM_HEAD_PONY", 18, 0, 0);

    private void AddNpcFileRoutes(PanelRoutes routes)
    {
        routes.Post("/api/npc/file", SaveNpcFile);
        routes.Post("/api/npc/resident", SaveResident);
        routes.Post("/api/npc/create", CreateNpcFile);
        routes.Post("/api/npc/delete", DeleteNpcFile);
    }

    private static JsonObject ObjectIn(PanelRequest request, string name) =>
        request.Demand(name) is { ValueKind: JsonValueKind.Object } value
            ? JsonNode.Parse(value.GetRawText())!.AsObject()
            : throw new PanelException(Tr($"'{name}' must be an object."));

    /// <summary>Saving in the background tells the journal from the game thread.</summary>
    private async Task<object?> Saved(PanelRequest request, string what, SavedFile file)
    {
        await game.Do(() => Report(request, what));
        return file;
    }

    private async Task<object?> SaveNpcFile(PanelRequest request)
    {
        string id = request.DemandText("id");
        JsonObject wanted = ObjectIn(request, "json");
        SavedFile file = await contentStore.Save(PathOf(id), request.Text("version"), text => text is null
            ? JsonLayout.Write(wanted, "") + "\n"
            : JsonMerge.Apply(text, wanted));
        return await Saved(request, Tr($"saved {PathOf(id)}"), file);
    }

    private async Task<object?> SaveResident(PanelRequest request)
    {
        string key = request.DemandText("key");
        JsonObject wanted = ObjectIn(request, "json");
        Resident original = KhorinisMap.Load(contentStore.Current).Find(key) ?? throw new PanelException(Tr("This character is not in khorinis.json."), 404);
        JsonObject changes = ResidentSheet.Difference(ResidentSheet.Write(original), wanted);
        SavedFile file = await contentStore.Save(ResidentEdits.FileName, request.Text("version"), text =>
        {
            string current = text ?? "{}\n";
            JsonObject all = JsonNode.Parse(current, documentOptions: Json.DocumentOptions)!.AsObject();
            all.Remove(key);
            if (changes.Count > 0)
            {
                all[key] = changes;
            }

            return JsonMerge.Apply(current, all);
        });
        return await Saved(request, changes.Count > 0 ? Tr($"change of the resident {original.Name} ({key})") : Tr($"{original.Name} ({key}) is again as in the game"), file);
    }

    private async Task<object?> CreateNpcFile(PanelRequest request)
    {
        string id = request.DemandText("id").Trim().ToLowerInvariant();
        string name = PlainText.Clean(request.DemandText("name"), NameLength);
        var place = new Position(request.Real("x"), request.Real("y"), request.Real("z"));
        string faction = await game.Ask(() => FactionNear(place));
        var draft = new NpcDraft(name, faction, NewcomerLook, "", "ITAR_VLK_L", place, 0);
        string path = PathOf(id);
        if (contentStore.Find(path) is not null)
        {
            throw new PanelException(Tr($"The character {id} already exists."));
        }

        SavedFile file = await contentStore.Save(path, "", _ => NpcTemplate.Write(id, draft));
        return await Saved(request, Tr($"new character {name} ({id})"), file);
    }

    private async Task<object?> DeleteNpcFile(PanelRequest request)
    {
        string id = request.DemandText("id");
        ContentFile file = contentStore.Find(PathOf(id)) ?? throw new PanelException(Tr("This character no longer exists."), 404);
        if (file.Version != request.Text("version"))
        {
            throw new PanelException(Tr("Somebody changed this character in the meantime. Load it again."), 409);
        }

        // First, because a dialogue of nobody would not load.
        await RemoveDialoguesOf(NpcBook.KeyOf(id));
        return await Saved(request, Tr($"removal of {PathOf(id)} and its dialogues"), await contentStore.Save(PathOf(id), file.Version, _ => null));
    }

    /// <summary>Dialogues only this character has disappear with it. In shared ones it disappears from the list "who".</summary>
    private async Task RemoveDialoguesOf(string key)
    {
        DialogueBook book = BehaviorContent.Load(contentStore.Current).Dialogues;
        bool IsHer(string who) => who.Equals(key, StringComparison.OrdinalIgnoreCase);
        string[] shared = [.. book.Dialogues.Where(entry => entry.Value.Who.Exists(IsHer)).Select(entry => entry.Key)];
        HashSet<string> lost = [.. book.Dialogues.Keys.Where(id => book.OwnersOf(id) is { Count: > 0 } owners && owners.All(IsHer))];
        if (shared.Length + lost.Count == 0)
        {
            return;
        }

        await contentStore.Save(DialogueBook.FileName, null, text =>
        {
            JsonObject all = JsonNode.Parse(text!, documentOptions: Json.DocumentOptions)!.AsObject();
            JsonObject dialogues = all["dialogues"]!.AsObject();
            foreach (string id in lost)
            {
                dialogues.Remove(id);
            }

            foreach (string id in shared.Where(id => !lost.Contains(id)))
            {
                dialogues[id]!["who"] = new JsonArray([.. book.Find(id)!.Who.Where(who => !IsHer(who)).Select(who => (JsonNode)who)]);
            }

            return JsonMerge.Apply(text!, all);
        });
    }
}
