using GothicRoleplay.Accounts;
using GothicRoleplay.Persistence;
using GothicRoleplay.Persistence.Accounts;
using GothicRoleplay.Players;
using GothicRoleplay.Players.Looks;

/// <summary>Accounts, characters and what a character carries.</summary>
static class AccountChecks
{
    private static readonly CharacterLook Look = new(false, 1, "HUM_HEAD_PONY", 58, 104, 20);

    public static void Rules(Action<string, bool> check)
    {
        string stored = Secrets.Hash("proof");
        check("Secrets: the right one matches", Secrets.Matches("proof", stored));
        check("Secrets: a wrong one does not", !Secrets.Matches("Proof", stored) && !Secrets.Matches("proof", "rubbish"));
        check("Secrets: every hash has its own salt", stored != Secrets.Hash("proof") && !stored.Contains("proof"));
        string code = Secrets.NewCode();
        check("Secrets: a code", code.Length == 19 && code != Secrets.NewCode());
        check("Secrets: a code written carelessly", Secrets.PlainCode($" {code.ToLowerInvariant().Replace('-', ' ')}") == Secrets.PlainCode(code));

        string token = Secrets.NewToken();
        check("Secrets: a token", Secrets.IsToken(token) && token != Secrets.NewToken() && !Secrets.IsToken("") && AccountRules.ProblemWith("jan", token) is null);
        check("Secrets: the hash of a token", Secrets.HashToken(token) == Secrets.HashToken(token) && Secrets.HashToken(token) != token);

        string proof = new('a', 64);
        check("Account: a good login", AccountRules.ProblemWith("Jan_1.x-y", proof) is null);
        foreach (string login in new[] { "", "ab", "ab cd", "żółw", new string('a', 21), "a\nb" })
        {
            check($"Account: the login '{login}' is refused", AccountRules.ProblemWith(login, proof) is not null);
        }

        check("Account: a plain password is refused", AccountRules.ProblemWith("jan", "haslo") is not null);

        foreach (string name in new[] { "Jan", "Żółw Ścibor", "Anna-Maria", "O'Neil", new string('a', 18) })
        {
            check($"Name: '{name}' is fine", CharacterName.ProblemWith(name) is null);
        }

        foreach (string name in new[] { "", "Ab", "Jan  Kos", " Jan", "Jan ", "Jan7", "Jan\n", "Przybysz-3", new string('a', 19), "Иван" })
        {
            check($"Name: '{name.Trim()}' is refused", CharacterName.ProblemWith(name) is not null);
        }

        var limit = new AttemptLimit(2, TimeSpan.FromSeconds(60));
        limit.Add("a", TimeSpan.Zero);
        check("Attempts: one is free", limit.WaitFor("a", TimeSpan.Zero) == TimeSpan.Zero);
        limit.Add("a", TimeSpan.FromSeconds(10));
        check("Attempts: then a wait", limit.WaitFor("a", TimeSpan.FromSeconds(20)).TotalSeconds == 50 && limit.WaitFor("b", TimeSpan.Zero) == TimeSpan.Zero);
        check("Attempts: the wait ends", limit.WaitFor("a", TimeSpan.FromSeconds(71)) == TimeSpan.Zero);
        limit.Add("a", TimeSpan.FromSeconds(80));
        check("Attempts: old ones do not count", limit.WaitFor("a", TimeSpan.FromSeconds(80)) == TimeSpan.Zero);

        check("Look: allowed", LookCatalog.Allows(Look));
        check("Look: a face of another skin", !LookCatalog.Allows(Look with { Skin = 3 }));
        check("Look: a head of the other sex", !LookCatalog.Allows(Look with { Head = "HUM_HEAD_BABE" }) && !LookCatalog.Allows(Look with { IsFemale = true }));
        check("Look: a giant", !LookCatalog.Allows(Look with { Height = 200 }) && !LookCatalog.Allows(Look with { Build = 900 }));
        check("Look: every skin has faces, none twice", LookCatalog.Tones.All(tone => tone.Faces.Count > 0 && tone.Faces.Distinct().Count() == tone.Faces.Count));
    }

    public static async Task Database(PlayerStore store, PlayerRecord sample, Action<string, bool> check)
    {
        Account? jan = await store.Ask(accounts => accounts.CreateAsync("Jan", "p1", "r1"));
        check("Account: created", jan is { Login: "Jan", PasswordHash: "p1", RecoveryHash: "r1" });
        check("Account: the login is taken", await store.Ask(accounts => accounts.CreateAsync("jAN", "x", "x")) is null);
        check("Account: found in any case", (await store.Ask(accounts => accounts.FindAsync("JAN")))?.Id == jan!.Id && await store.Ask(accounts => accounts.FindAsync("ola")) is null);
        check("Token: added", await store.Ask(accounts => accounts.AddTokenAsync(jan.Id, "t1")) && await store.Ask(accounts => accounts.AddTokenAsync(jan.Id, "t2")));
        check("Token: opens its account", await store.Ask(accounts => accounts.FindByTokenAsync("JAN", "t1")) is { Login: "Jan" } known && known.Id == jan.Id);
        check("Token: only its account", await store.Ask(accounts => accounts.FindByTokenAsync("ola", "t1")) is null);
        check("Token: gone after logging out", await store.Ask(accounts => accounts.RemoveTokenAsync("t1")) && await store.Ask(accounts => accounts.FindByTokenAsync("jan", "t1")) is null);
        check("Account: a new password", await store.Ask(accounts => accounts.RecoverAsync(jan, "p2", "r2")));
        check("Token: a new password ends them", await store.Ask(accounts => accounts.FindByTokenAsync("jan", "t2")) is null);
        check("Account: a code works once", !await store.Ask(accounts => accounts.RecoverAsync(jan, "p3", "r3")));
        check("Account: the new password stays", (await store.Ask(accounts => accounts.FindAsync("jan")))?.PasswordHash == "p2");
        Account ola = (await store.Ask(accounts => accounts.CreateAsync("Ola", "p", "r")))!;

        var created = new NewCharacter("key1", "Żuraw", "W", Look);
        check("Character: created", await store.Ask(accounts => accounts.CreateCharacterAsync(jan.Id, created, 2)));
        check("Character: the name is taken", await store.Ask(accounts => accounts.IsNameTakenAsync("żURAW")));
        check("Character: nobody gets the same name", !await store.Ask(accounts => accounts.CreateCharacterAsync(ola.Id, created with { Key = "key2", Name = "żuraw" }, 2)));
        check("Character: a second one", await store.Ask(accounts => accounts.CreateCharacterAsync(jan.Id, created with { Key = "key3", Name = "Kos" }, 2)));
        check("Character: over the limit", !await store.Ask(accounts => accounts.CreateCharacterAsync(jan.Id, created with { Key = "key4", Name = "Gil" }, 2)));
        IReadOnlyList<OwnedCharacter> owned = await store.Ask(accounts => accounts.CharactersAsync(jan.Id));
        check("Character: the list", owned.Count == 2 && owned.Single(character => character.Key == "key1") is { Name: "Żuraw", PlaySeconds: 0 } first && first.Look == Look);
        check("Character: only their own", (await store.Ask(accounts => accounts.CharactersAsync(ola.Id))).Count == 0);
        check("Character: found by name", await store.Ask(accounts => accounts.KeyOfAsync("żuraw")) == "key1");

        PlayerRecord fresh = (await store.Load("key1"))!;
        check("Character: nothing carried yet", fresh.Inventory is null && fresh.AccountId == jan.Id && fresh.Look == Look);
        check("Character: a new one has not seen the prologue", fresh.Home is null);
        var carried = new PlayerInventory(
            new Dictionary<string, int> { ["ITMW_1H_VLK_DAGGER"] = 1, ["ITRW_ARROW"] = 27, ["ITSC_LIGHT"] = 2 },
            new Dictionary<string, string> { ["melee"] = "ITMW_1H_VLK_DAGGER", ["spell3"] = "ITSC_LIGHT" });
        store.Save(sample with { Key = "key1", Nickname = "Żuraw", Inventory = carried });
        PlayerRecord loaded = (await store.Load("key1"))!;
        check("Inventory: items come back", loaded.Inventory!.Items.Count == 3 && loaded.Inventory.Items["itrw_arrow"] == 27);
        check("Inventory: worn things come back", loaded.Inventory!.Gear.Count == 2 && loaded.Inventory.Gear["spell3"] == "ITSC_LIGHT");
        check("Inventory: saving keeps the account and the look", loaded.AccountId == jan.Id && loaded.Look == Look);
        store.Save(sample with { Key = "key1", Nickname = "Żuraw", Inventory = null });
        check("Inventory: an unknown one changes nothing", (await store.Load("key1"))!.Inventory!.Items.Count == 3);
        store.Save(sample with { Key = "key1", Nickname = "Żuraw", Inventory = new PlayerInventory(new Dictionary<string, int>(), new Dictionary<string, string>()) });
        check("Inventory: an empty one is empty", (await store.Load("key1"))!.Inventory is { Items.Count: 0, Gear.Count: 0 });

        store.Save(sample with { Key = "old", Nickname = "Dawny" });
        check("Old character: claimed", await store.Ask(accounts => accounts.ClaimAsync(ola.Id, "old")));
        check("Old character: claimed once", !await store.Ask(accounts => accounts.ClaimAsync(jan.Id, "old")));
        check("Old character: has no look", (await store.Ask(accounts => accounts.CharactersAsync(ola.Id))).Single().Look is null);
        check("Old character: gets one", await store.Ask(accounts => accounts.GiveLookAsync(ola.Id, "old", Look)));
        check("Old character: and keeps it", !await store.Ask(accounts => accounts.GiveLookAsync(ola.Id, "old", Look with { Face = 60 })));
        check("Old character: not somebody else's", !await store.Ask(accounts => accounts.GiveLookAsync(jan.Id, "old", Look)));
        store.Save(sample with { Key = "old2", Nickname = "Żuraw" });
        check("Old character: a used name is not claimed", !await store.Ask(accounts => accounts.ClaimAsync(ola.Id, "old2")));
        check("Account: a code from the administrator", await store.Ask(accounts => accounts.ReplaceCodeAsync("old", "r9")) == "Ola" && await store.Ask(accounts => accounts.ReplaceCodeAsync("old2", "r9")) is null);
    }
}
