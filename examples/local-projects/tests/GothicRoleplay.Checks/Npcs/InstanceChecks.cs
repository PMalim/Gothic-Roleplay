using GothicOnline;
using GothicRoleplay.Agents;
using GothicRoleplay.BehaviorTree;
using GothicRoleplay.Characters;
using GothicRoleplay.Definitions;
using GothicRoleplay.Dialogues;
using GothicRoleplay.Editor;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Missions;
using GothicRoleplay.Nav;
using GothicRoleplay.Persistence;
using GothicRoleplay.Players;
using GothicRoleplay.Prologue;
using GothicRoleplay.Relations;
using GothicRoleplay.Trading;
using GothicRoleplay.WorldData;
using GothicRoleplay;
using System.Text.Json.Nodes;
using System.Text.Json;

/// <summary>Instances of the game and looks taken from them.</summary>
internal static class InstanceChecks
{
    public static void Run(BehaviorContent content, string contentDirectory, CheckThat Check)
    {
        CheckNames(Check);
        CheckLooks(content, contentDirectory, Check);
    }

    private static void CheckNames(CheckThat Check)
    {
        InstanceCatalog known = InstanceCatalog.Read(System.Xml.Linq.XDocument.Parse(
            "<data><npcs><npc><instance>YWOLF</instance></npc><npc><instance>WOLF</instance></npc><npc><instance>DRAGON_FIRE</instance></npc></npcs>"
            + "<items><item><instance>ITFO_WOLF</instance></item></items></data>"));
        Check("Instances: only characters", known.Count == 3);
        Check("Instances: any case", known.Find(" wolf ") == "WOLF");
        Check("Instances: dash is underscore", known.Find("dragon-fire") == "DRAGON_FIRE");
        Check("Instances: unknown", known.Find("wol") is null && known.Find("ITFO_WOLF") is null);
        Check("Instances: shortest hint first", known.Search("wol", 5).SequenceEqual(["WOLF", "YWOLF"]));
        Check("Instances: hint limit", known.Search("wol", 1).Count == 1 && known.Search(" ", 5).Count == 0);
    }

    private static void CheckLooks(BehaviorContent content, string contentDirectory, CheckThat Check)
    {
        InstanceCatalog people = InstanceCatalog.Read(System.Xml.Linq.XDocument.Parse(
            "<data><npcs>"
            + "<npc><instance>BAU_1</instance><mds>HUMANS.MDS</mds><visual><body_model>HUM_BODY_NAKED0</body_model><head_model>HUM_HEAD_BALD</head_model><body_tex>1</body_tex><head_tex>92</head_tex></visual></npc>"
            + "<npc><instance>WOLF</instance><mds>WOLF.MDS</mds><visual><body_model>WOL_BODY</body_model><head_model></head_model><body_tex>0</body_tex><head_tex>0</head_tex></visual></npc>"
            + "<npc><instance>SKELETON</instance><mds>HUMANS.MDS</mds><visual><body_model>SKE_BODY</body_model><head_model>X</head_model></visual></npc>"
            + "</npcs></data>"));
        Check("Looks: a human", people.HumanLook("bau_1") is { BodyModel: "HUM_BODY_NAKED0", BodyTxt: 1, HeadModel: "HUM_HEAD_BALD", HeadTxt: 92 });
        Check("Looks: beasts and skeletons stay themselves", people.HumanLook("WOLF") is null && people.HumanLook("SKELETON") is null && people.Count == 3);
        Check("Looks: khorinis.json knows the walk", content.Khorinis.OfInstance("bau_950_lobart") is { Overlay.Length: > 0 }
            && content.Khorinis.Residents.All(r => r.Fatness is >= -3 and <= 5 && (r.Overlay.Length == 0 || r.Overlay.EndsWith(".MDS"))));

        string serverData = Path.GetFullPath(Path.Combine(contentDirectory, "../../../runtime/gothic-roleplay-server/data.xml"));
        if (File.Exists(serverData))
        {
            InstanceCatalog real = InstanceCatalog.Load(serverData);
            string[] unknown = [.. content.Khorinis.Residents.Where(r => !r.IsBeast && r.Instance != "PC_HERO" && real.HumanLook(r.Instance) is null).Select(r => r.Instance)];
            Check("Looks: every resident has one", unknown.Length == 0, string.Join(", ", unknown));
        }
    }
}
