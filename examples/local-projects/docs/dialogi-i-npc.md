# Dialogi i własne postacie

> Najwygodniej zmieniać to w panelu ([panel.md](panel.md)), w widokach „Dialogi”, „Misje” i „Postacie”. Źródłem jest baza, a pliki JSON to treść początkowa: nie nadpiszą wpisu zmienionego w panelu.

## Dialog

Jeden dialog to jedna kwestia gracza i odpowiedź postaci. Wszystkie są na jednej liście w `behaviors/dialogues.json`, pod swoim id:

```json
"DIA_LOBART_WORK": {
  "who": ["bau_950_lobart"],
  "player": "Szukam roboty.",
  "text": "Rzepa zaraz zacznie gnić. Zbierzesz ją?",
  "when": { "missionAvailable": "MIS_LOBART_TURNIPS" }
},
"DIA_LOBART_WORK_YES": {
  "after": ["DIA_LOBART_WORK"],
  "player": "Dobra, zbiorę tę rzepę.",
  "text": "No to schylaj się, póki jasno.",
  "do": { "startMission": "MIS_LOBART_TURNIPS" }
}
```

| pole | znaczenie |
|---|---|
| id | indeks dialogu. Po nim wskazują go wymagania, akcje i misje |
| `who` | z kim: klucze postaci albo grupy (zawód, frakcja, społeczność). Puste: każda postać |
| `player` | co mówi gracz |
| `text` | co odpowiada postać; z listy pada losowy tekst |
| `when` | wymagania przed: bez nich dialogu nie widać |
| `do` | akcje po: misja, przedmioty, relacje i inne |
| `once` | `true`: tylko raz, u każdej postaci osobno |
| `repeat` | zamiast `once`: `{ "times": 3, "minutes": 60 }`, czyli najwyżej 3 razy, co godzinę prawdziwego czasu |
| `after` | odpowiedź gracza: pojawia się zaraz po tych dialogach zamiast na głównej liście |
| `kind` | `Greeting`: postać odzywa się pierwsza, `Farewell`: żegna się. Bez `player` i `after` |
| `order` | miejsce na liście, mniejsza liczba wyżej |

Jak to działa:

- Po dialogu widać odpowiedzi, które mają go w `after`. Bez nich wraca główna lista i KONIEC.
- Kilka dialogów z tymi samymi słowami gracza to warianty: pada pierwszy pasujący. Dialog konkretnej postaci wygrywa z dialogiem grupy, a potem liczy się `order`. Gdy ten był jednorazowy i już padł, pytanie znika.
- Tak samo wybierane jest powitanie i pożegnanie.
- Gdy gracza nie stać na `take` albo `gold`, dialog jest wyszarzony i pisze, czego brakuje.
- Dialog, którego akcja nie ma teraz sensu, np. daje misję w toku, sam się chowa.
- W tekstach działają `{player}`, `{name}`, `{label}`, `{place}`, `{leader}` (przywódca społeczności) i `{left:id-misji}`, czyli czego brakuje do jej oddania.
- Wymaganie `dialogue` z dialogiem jednej postaci pyta, czy gracz go z nią odbył. Wspólny dialog liczy się u rozmówcy, a `postać/id` wskazuje kogoś innego.

Klucz postaci z gry to jej instancja małymi literami (`bau_950_lobart`), a własnej `npc:<id>` (`npc:bau_5001_mirka`).

Pełny przykład to farma Lobarta: dialogi `DIA_LOBART_…`, `DIA_HILDA_…`, `DIA_VINO_…`, `DIA_MALETH_…` i `DIA_MIRKA_…`.

## Nowa postać z gry

1. Stań tam, gdzie ma stać, i wpisz `/create jan Jan`. Powstanie `npcs/jan.json` z twoim wyglądem i ekwipunkiem, a Jan od razu się pojawi.
2. Dodaj dialogi w panelu, w widoku „Dialogi”.
3. Inne miejsce: stań tam i wpisz `/create here jan`. Zmieni się wpis planu dnia, który trwa o tej godzinie.

Postać usunięta w panelu znika razem ze swoimi dialogami. Visual Studio i VS Code podpowiadają nazwy pól, bo plik wskazuje `npc.schema.json`.

## Pola postaci

Jedna postać to jeden plik w `behaviors/npcs/`, np. `bau_5001_mirka.json`: gildia, numer i imię, jak w grze (`BAU_950_Lobart`). Nazwa pliku to jej id.

| pole | znaczenie |
|---|---|
| `name`, `label` | imię i zawód |
| `faction` | grupa, np. `FAC_LOBART`, `FAC_VILLAGERS`, `FAC_TAVERN` (lista: `communities` w `settings.json`). Decyduje o relacjach i o tym, kto broni postaci |
| `profession` | zawód z `blocks.json`, np. `BAU`, `MIL`: dialog może być dla wszystkich z jednego zawodu |
| `behaviors` | co robi: gotowe bloki i własne zachowania ([zachowania.md](zachowania.md)) |
| `look` | `like`: wygląd postaci z gry, np. `BAU_950_LOBART`. Własny: `body`, `skin`, `head`, `face`. Do tego `walk` (styl chodzenia) i `fatness` |
| `melee`, `armor` | broń i strój. Bez nich: jak u postaci z `like`. `""` oznacza brak |
| `health`, `strength`, `skill`, `fight` | siła w walce |
| `day` | plan dnia: `from`, `to`, `x`, `y`, `z`, `angle` i kroki `do` ([zachowania.md](zachowania.md#rutyny)) |
| `beast`, `placed`, `attackRange`, `sightRadius`, `needs` | dla zwierząt i potworów ([zachowania.md](zachowania.md)) |

## Wymagania

`when` to obiekt. Wszystkie wpisy muszą być spełnione: `{ "item": "ITFO_BEER", "affinity": 20 }`.
`affinity`, `reputation`, `score` i `talks`: liczba dotyczy rozmówcy albo jego grupy, `{ "khorinis": 30 }` innych, a pusta nazwa łączy oba: `{ "": 10, "khorinis": 30 }`.
Liczba oznacza „co najmniej tyle”. Granice podaje `{ "min": 5, "max": 10 }`.

<!-- requirements -->
| wymóg | znaczenie | przykład |
|---|---|---|
| `item` | ma te przedmioty (co najmniej tyle) | `"item": { "ITFO_BREAD": 2 }` |
| `noItem` | nie ma żadnego z tych przedmiotów | `"noItem": "ITKE_LOCKPICK"` |
| `gold` | ma tyle złota | `"gold": 50` |
| `wears` | ma na sobie albo w pochwie jeden z tych przedmiotów | `"wears": "ITAR_MIL_L"` |
| `attitude` | stosunek rozmówcy to jeden z: friend, neutral, cold | `"attitude": ["friend", "neutral"]` |
| `score` | wynik relacji z rozmówcą (liczba) albo z innymi postaciami: gildia + reputacja + sympatia | `"score": 15` |
| `affinity` | sympatia rozmówcy (liczba) albo innych postaci | `"affinity": { "bau_950_lobart": 20 }` |
| `reputation` | reputacja w grupie rozmówcy (liczba) albo w innych | `"reputation": { "FAC_KHORINIS": 30 }` |
| `guild` | należy do jednej z tych gildii | `"guild": ["GIL_MIL", "GIL_PAL"]` |
| `leader` | the speaker leads their community (settings.json, communities); when the leader is dead, everybody there counts as one | `"leader": true` |
| `talks` | tyle rozmów z rozmówcą (liczba) albo z innymi postaciami (kolejna liczy się po 10 min; pierwsze spotkanie lepiej zapamiętać przez „remember”) | `"talks": { "max": 1 }` |
| `dead` | wszystkie te postacie nie żyją | `"dead": "bdt_1060_dexter"` |
| `alive` | wszystkie te postacie żyją | `"alive": "bau_950_lobart"` |
| `missionNew` | nie ma tej misji i jej nie ukończył | `"missionNew": "MIS_LOBART_TURNIPS"` |
| `missionActive` | ma tę misję w toku (także gotową do oddania) | `"missionActive": "MIS_LOBART_TURNIPS"` |
| `missionReady` | zrobił wszystko i może ją oddać | `"missionReady": "MIS_LOBART_TURNIPS"` |
| `missionDone` | ukończył tę misję | `"missionDone": "MIS_LOBART_TURNIPS"` |
| `missionAvailable` | może teraz wziąć tę misję: pierwszy raz albo ponownie, gdy się powtarza | `"missionAvailable": "MIS_LOBART_TURNIPS"` |
| `fact` | wszystkie te fakty zaszły (akcja „remember”) | `"fact": "FACT_KNOWS_PASSWORD"` |
| `noFact` | żaden z tych faktów nie zaszedł | `"noFact": "FACT_INSULTED_SMITH"` |
| `counter` | licznik (akcja „count”) ma taką wartość | `"counter": { "FACT_BEERS_FOR_VINO": 3 }` |
| `cooldown` | od zmiany faktu minęło tyle prawdziwych minut (albo nigdy nie zaszedł) | `"cooldown": { "fact": "FACT_PRESENT", "minutes": 60 }` |
| `dialogue` | odbył wszystkie te dialogi | `"dialogue": "DIA_MIRKA_HELP"` |
| `noDialogue` | nie odbył żadnego z tych dialogów | `"noDialogue": "DIA_MIRKA_HELP"` |
| `dialogueCount` | tyle razy odbył ten dialog | `"dialogueCount": { "DIA_MIRKA_BANDAGE": 3 }` |
| `stats` | cechy: maxHealth, maxMana, strength, dexterity, oneHanded, twoHanded, bow, crossbow, magicLevel | `"stats": { "strength": 30 }` |
| `health` | zdrowie w procentach | `"health": { "max": 50 }` |
| `armed` | trzyma broń w ręku | `"armed": false` |
| `recipe` | zna te przepisy (crafting.json) | `"recipe": "RECIPE_DAGGER"` |
| `bonus` | działa na niego jeden z tych bonusów (items.json) | `"bonus": "BONUS_DRUNK"` |
| `playHours` | tyle godzin spędził na serwerze | `"playHours": 5` |
| `level` | the level of the player | `"level": 3` |
| `points` | learning points not used yet | `"points": 5` |
| `fine` | gold owed for crimes; a number alone: in the community of the speaker | `"fine": 1` |
| `wage` | gold earned with work and not paid yet; a number alone: in the community of the speaker | `"wage": 1` |
| `ill` | has a wound or a fever | `"ill": true` |
| `rents` | rents one of these rooms now (life.json, rooms) | `"rents": "ROOM_LOBART_BARN"` |
| `horse` | has a horse of their own | `"horse": false` |
| `onPatrol` | is on a round of the guard now (the action 'patrol') | `"onPatrol": false` |
| `pocket` | the speaker has something to steal, and the chance in percent is within this range (life.json, pockets) | `"pocket": { "min": 60 }` |
| `hours` | godzina w grze jest w tym przedziale (może przechodzić przez północ) | `"hours": ["20:00", "06:00"]` |
| `uses` | rozmówca używa teraz według rutyny jednej z tych rzeczy: obiektu, przedmiotu albo pozy | `"uses": ["STOVE", "ITMI_RAKE"]` |
| `area` | the player stands in one of these areas (areas.json) | `"area": "AREA_LOBART_FIELD_01"` |
| `beasts` | beasts of one of these visits have come and are still alive (areas.json, beasts) | `"beasts": "VISIT_LOBART_WOLVES"` |
| `bounty` | has killed beasts of one of these visits and has not been paid for them yet | `"bounty": "VISIT_LOBART_WOLVES"` |
| `chance` | los od 0 do 1; losuje przy każdym pokazaniu | `"chance": 0.3` |
| `any` | wystarczy jeden zestaw wymogów z listy | `"any": [{ "gold": 100 }, { "guild": "GIL_MIL" }]` |
| `not` | ten zestaw wymogów nie jest spełniony | `"not": { "guild": "GIL_BDT" }` |
<!-- /requirements -->

## Akcje

`do` to obiekt albo lista obiektów, gdy ta sama akcja ma być dwa razy. Wykonują się po kolei.

<!-- actions -->
| akcja | znaczenie | przykład |
|---|---|---|
| `give` | daje graczowi przedmioty | `"give": { "ITFO_BEER": 1 }` |
| `take` | zabiera przedmioty; gdy gracz ich nie ma, kwestia jest wyszarzona | `"take": { "ITPL_BEET": 5 }` |
| `gold` | dodaje złoto, a ujemna liczba je zabiera | `"gold": -20` |
| `affinity` | zmienia sympatię rozmówcy (liczba) albo innych postaci | `"affinity": { "bau_951_hilda": 10 }` |
| `reputation` | zmienia reputację w grupie rozmówcy (liczba) albo w innych | `"reputation": { "FAC_KHORINIS": -5 }` |
| `guild` | przyjmuje gracza do gildii (settings.json) | `"guild": "GIL_MIL"` |
| `attack` | rozmówca kończy rozmowę i atakuje razem ze swoją grupą | `"attack": true` |
| `startMission` | rozpoczyna misję | `"startMission": "MIS_LOBART_TURNIPS"` |
| `finishMission` | oddaje misję: zabiera, co trzeba, i daje nagrodę | `"finishMission": "MIS_LOBART_TURNIPS"` |
| `abandonMission` | przerywa misję bez kary | `"abandonMission": "MIS_LOBART_TURNIPS"` |
| `remember` | zapamiętuje fakt o graczu (na stałe, w bazie) | `"remember": "FACT_KNOWS_PASSWORD"` |
| `forget` | zapomina fakt albo licznik | `"forget": "FACT_KNOWS_PASSWORD"` |
| `forgetDialogue` | dialog, jakby go nie było: jednorazowy można odbyć znowu | `"forgetDialogue": "DIA_MIRKA_BANDAGE"` |
| `count` | zmienia licznik o tyle | `"count": { "FACT_BEERS_FOR_VINO": 1 }` |
| `heal` | leczy o tyle procent zdrowia | `"heal": 100` |
| `raise` | na stałe zmienia cechy (nazwy jak w wymogu „stats”) | `"raise": { "strength": 2 }` |
| `learn` | uczy przepisów (crafting.json) | `"learn": "RECIPE_DAGGER"` |
| `effects` | dowolne efekty z items.json: bonus, mana, dźwięk, obraz (docs/items.md) | `"effects": [{ "type": "bonus", "bonus": "BONUS_SPRINT" }]` |
| `teleport` | kończy rozmowę i przenosi gracza | `"teleport": { "x": 12750, "y": 1800, "z": -16600, "angle": 180 }` |
| `market` | otwiera targowisko o tym id (markets.json) | `"market": "MARKET_HILDA"` |
| `end` | po odpowiedzi postaci kończy rozmowę | `"end": true` |
| `notice` | krótka wiadomość na ekranie gracza | `"notice": "The door is open now."` |
| `shout` | kwestia nad głową rozmówcy, słyszą ją wszyscy obok | `"shout": "Guards!"` |
| `npcAnimation` | rozmówca gra animację | `"npcAnimation": "T_YES"` |
| `playerAnimation` | gracz gra animację | `"playerAnimation": "T_GREETNOV"` |
| `experience` | gives experience | `"experience": 50` |
| `points` | gives learning points, and a negative number takes them; without enough points the line is not shown | `"points": -5` |
| `payWage` | pays the player for the work done for the community of the speaker | `"payWage": true` |
| `payBounty` | pays the player for the killed beasts of these visits (areas.json, beasts); without them the line is not shown | `"payBounty": "VISIT_LOBART_WOLVES"` |
| `payFine` | the player pays the fine in the community of the speaker; without enough gold the line is not shown | `"payFine": true` |
| `jail` | takes the player to the cell for all fines | `"jail": true` |
| `cure` | heals wounds and fever | `"cure": true` |
| `rent` | rents this room (life.json, rooms); the price is a separate action 'gold' | `"rent": "ROOM_LOBART_BARN"` |
| `horse` | gives the player this horse (a character from npcs/); it waits in the stable | `"horse": "npc:horse"` |
| `patrol` | starts this round of a guard (life.json, patrols); not shown to somebody already on one | `"patrol": "PATROL_HARBOUR"` |
| `pickpocket` | the player tries to steal from the pocket of the speaker (life.json, pockets); a failure ends the conversation with a fine | `"pickpocket": true` |
<!-- /actions -->

`market`, `attack` i `teleport` same kończą rozmowę. Tekst dialogu postać mówi wtedy nad głową.

## Obiekty w rutynie

Tych obiektów postać umie używać w kroku `mob`. Obiekt musi stać obok miejsca z wpisu.

<!-- objects -->
| `mob` | obiekt z gry | co postać dostaje do ręki |
|---|---|---|
| `BARBQ` | Rożen |  |
| `BAUMSAEGE` | Piła do drewna | ITMI_SAW |
| `BEDHIGH` | Łóżko |  |
| `BENCH` | Ława |  |
| `BOOK` | Pulpit z księgą |  |
| `BSANVIL` | Kowadło | ITMISWORDRAWHOT |
| `BSCOOL` | Wiadro kowalskie | ITMISWORDBLADEHOT |
| `BSFIRE` | Palenisko kowalskie | ITMISWORDRAW |
| `BSSHARP` | Kamień szlifierski | ITMISWORDBLADE |
| `CAULDRON` | Kocioł | ITMI_SCOOP |
| `CHAIR` | Krzesło |  |
| `HERB` | Stół do ubijania ziół | ITMI_STOMPER |
| `INNOS` | Kapliczka Innosa |  |
| `LAB` | Stół alchemiczny | ITMI_FLASK |
| `ORE` | Bryła rudy |  |
| `PAN` | Patelnia | ITFOMUTTONRAW |
| `REPAIR` | Ściana do naprawy | ITMI_HAMMER |
| `RMAKER` | Stół runiczny |  |
| `SMOKE` | Fajka wodna |  |
| `STOVE` | Piec | ITFOMUTTONRAW |
| `THRONE` | Fotel |  |
<!-- /objects -->

## Sprawdzanie w grze

- `/memory`: fakty i liczniki o tobie. `/memory set <fakt> [liczba]` i `/memory remove <fakt|*>` zmieniają je do testów.
- `/missions reset` zaczyna misje i dialogi od nowa, `/time 22:00` zmienia godzinę.

Po dodaniu wymogu albo akcji w kodzie (`Rules/Requirements`, `Rules/Actions`) tabele i podpowiedzi odświeża:

```powershell
dotnet run --project tests/GothicRoleplay.Checks -- docs
```
