# Zachowania i rutyny postaci

Każda postać ma w swojej karcie własną listę zachowań i własną rutynę. Archetypów nie ma. To, co wspólne, np. styl walki albo reakcja na broń
w ręku, jest w gotowych blokach, które dołącza się do postaci.

W panelu ([panel.md](panel.md)):

- **Postacie → postać → Zachowania**: lista tej postaci. „Dołącz gotowy blok”, „Własne zachowanie”, „Skopiuj od innej postaci”.
- **Postacie → postać → Rutyna**: gdzie jest o jakiej godzinie i czego tam używa, krok po kroku. Gotową rutynę można tu wczytać i zapisać.
- **Zachowania**: gotowe bloki, zawody z ich kwestiami i rutyny.

## Kolejność

Lista idzie od najważniejszego. Gdy zachowanie wyżej ma powód się zacząć, przerywa to, co niżej. Walka jest więc na górze, a dzień na dole.
Zachowanie pod blokiem „Plan dnia” nigdy się nie zacznie, dlatego panel wstawia nowe nad nim.

## Dołączony blok

```json
{ "block": "NPC_AI_TALK", "with": { "talkLines": ["Rzepa sama się nie wygrabi, {player}."] } }
```

Kwestia pochodzi z pierwszego miejsca, które ją ma: `with` postaci, `with` bloku, zawód postaci. Reszta zostaje wspólna. Zmiana bloku w `blocks.json` działa u wszystkich, którzy go mają.
„Zamień na własne” robi z bloku kopię tylko tej postaci.

| rodzaj (`kind`) | bloki |
|---|---|
| `Fight` | `NPC_AI_DEFEND`, `NPC_AI_FIGHT_BACK`, `NPC_AI_FLEE_WOUNDED`, `NPC_AI_COWARD` |
| `Weapon` | `NPC_AI_WARN`, `NPC_AI_SHEATHE_WEAPON` |
| `Talk` | `NPC_AI_CONVERSE` (potrzebny, żeby postać stała podczas dialogu), `NPC_AI_TALK`, `NPC_AI_SHUN` |
| `Greeting` | `NPC_AI_GREET` |
| `Day` | `NPC_AI_DAY`, bez niego postać nie wykonuje swojej rutyny |
| `Mob` | `mob-…`: całe życie zwierzęcia, wybiera je narzędzie F4 |
| `Other` | `NPC_AI_RESCUE` (stawia na nogi nieprzytomnego gracza, którego lubi), `NPC_AI_WATCH_STRANGERS` |

Zwykły zestaw to dziewięć bloków: `NPC_AI_DEFEND`, `NPC_AI_SHEATHE_WEAPON`, `NPC_AI_CONVERSE`, `NPC_AI_RESCUE`, `NPC_AI_TALK`, `NPC_AI_SHUN`, `NPC_AI_WARN`, `NPC_AI_GREET`, `NPC_AI_DAY`. Mieszkaniec z gry, który nie ma
własnej listy, robi dokładnie to (`BlockBook.Everyday`), więc `khorinis.json` jej nie powtarza.

### Powitania

Postać wita tylko gracza, którego lubi (`friend`: relacja z nią, z jej grupą albo gildią). Obraca się do niego, mówi i wykonuje gest z listy
`greetGesture` swojego zawodu, np. `BAU` ma `T_GREETLEFT` albo `T_GREETRIGHT`, a `MIL` `T_GREETGRD`. Potem wraca do pracy. Kto siedzi, leży albo klęczy, tylko się odzywa. Śpiący, walczący i zajęty rozmową nie wita,
tak samo jak nikt nie wita gracza z bronią w ręku.

`settings.json → greetings` (w panelu: Zasady → Powitania): `minutes` to przerwa dla tej samej postaci i gracza (rozmowa też się liczy),
`radius` odległość w cm, `pauseSeconds` przerwa, zanim tego samego gracza przywita ktoś następny. Po restarcie serwera wszyscy witają od nowa.

## Własne zachowanie

Zapis ten sam w bloku i u postaci. Albo kroki:

```json
{
  "name": "Zaczepia wieczorem",
  "when": { "playerWithin": 5, "hours": ["20:00", "02:00"] },
  "do": [{ "lookAtPlayer": true }, { "say": ["Zimno dziś."] }, { "wait": 2 }],
  "every": 90
}
```

albo drzewo z `behaviors/trees`: `{ "name": "…", "tree": "TREE_WORLD_GREET", "with": { "greetLines": ["Witaj."] } }`.

| warunek (`when`) | kiedy |
|---|---|
| `playerWithin` | gracz bliżej niż tyle metrów |
| `playerArmed` | gracz ma broń w ręku (`false`: nie ma) |
| `attitude` | stosunek do gracza: `Friend`, `Neutral`, `Cold`, `Hostile` |
| `uses`, `hours` | czego używa według rutyny (`CHAIR`, `ITMI_RAKE`, `S_SIT`), godziny gry |
| `enemy`, `attacked`, `healthBelow` | widzi wroga, ktoś go uderzył, zostało mniej niż tyle % zdrowia |
| `chance` | szansa w % przy każdej okazji |

Kroki (`do`): `say`, `lookAtPlayer`, `animation`, `useItem`, `goTo` (miejsce z `places.json`), `wander` (metry), `wait` (sekundy), `callHelp`,
`fight`, `flee`, `sheathe`, `tree`. W jednym kroku jest jedna rzecz.

Zachowania obronne walczą wspólnym drzewem `TREE_COMBAT_MELEE`: ciosy, krążenie, odskoki, zasłony i czekanie na swoją kolej w grupie. Refleks zależy od umiejętności walki postaci.

`every` to przerwa w sekundach. Bez niej jest minuta, a dla walki i ucieczki żadna. Zero: przez cały czas, gdy warunki są spełnione.

## Rutyny

Oderwany od pracy (powitaniem, rozmową, walką) wraca do tego samego kroku, jeśli minęło najwyżej 5 minut. Gdy odszedł daleko, najpierw wraca na miejsce.

Wpis rutyny to godziny, miejsce i lista kroków. Postać robi je po kolei i zaczyna od nowa, aż wpis się skończy. Nazwanych czynności nie ma: krok
mówi wprost, jakiego obiektu z gry (MDS), przedmiotu albo animacji używa.

```json
{ "from": "05:00", "to": "07:00", "x": 14678, "y": 1642, "z": -13418, "angle": 0, "do": [
  { "mob": "STOVE", "seconds": [40, 70], "otherwise": "S_WASH" },
  { "say": ["Jeszcze trochę soli..."], "chance": 35 },
  { "animation": ["T_PLUNDER"], "seconds": [4], "at": { "x": 14121, "y": 1642, "z": -13403, "angle": 333 } }
] }
```

| krok (w każdym jedna z tych rzeczy) | co robi |
|---|---|
| `mob` | używa najbliższego obiektu: początek nazwy jego modelu, np. `STOVE` z `STOVE_NW_CITY_01.ASC` ([lista](dialogi-i-npc.md)) |
| `item` | trzyma przedmiot i nim pracuje, np. `ITMI_RAKE`; dostaje go sama |
| `pose` | animacja w pętli `S_…`, np. `S_SIT`; wejście i wyjście gra dobiera po nazwie (`T_STAND_2_SIT`, `T_SIT_2_STAND`) |
| `animation` | ruch zagrany raz, z kilku losowy |
| `wander`, `wait` | przechadza się (metry), czeka (sekundy, od i do) |
| `say` | mówi podaną kwestię |
| `chat` | odwraca się do kogoś swojego w pobliżu (4,5 m), mówi coś z listy `chat` zawodu i gestykuluje, a tamten odpowiada (`settings.json → smallTalk`). Gdy nikogo nie ma, czasem mruczy do siebie |
| `drawWeapon` | wyciąga broń, np. do ćwiczeń |

| ustawienie kroku | znaczenie |
|---|---|
| `seconds` | jak długo: jedna liczba albo od i do |
| `otherwise` | poza, gdy obiektu nie ma albo jest zajęty; brak: pomija krok |
| `state` | stan animacji obiektu albo przedmiotu (S0, S1, S2); brak: 1 |
| `chance` | szansa w %, że zrobi to w tej kolejce |
| `at` | inne miejsce niż miejsce wpisu |

Panel pokazuje przy obiekcie, który konkretnie stoi najbliżej i ile metrów dalej, a na liście najpierw to, co jest obok. Ostrzega, gdy najbliższy
jest dalej niż 10 m. Położenie obiektów jest w `gothic-stations.json` (tworzy go `/khorinis map`).

`routines.json` ma gotowe rutyny bez miejsc. Wczytanie kopiuje je do planu postaci: miejsce zostaje przy tym samym zajęciu, a nowe trzeba
ustawić na mapie. Późniejsza zmiana rutyny nie rusza postaci, które już ją mają.

## Zawód

Zawód (`profession`) to przedrostek instancji z gry: `BAU` chłop, `VLK` mieszczanin, `MIL` strażnik, `PAL` paladyn, `SLD` najemnik, `NOV` nowicjusz,
`KDF` mag ognia, `KDW` mag wody, `BDT` bandyta, `OUT` łowca. Decyduje, co postać mówi (`blocks.json → professions`), a nie co robi. Można nim też wskazać
wszystkich naraz: w dialogu (`who`), na polu (`workers`) i w celu misji (`target`).

Postać z mapowania Khorinis dostaje zawód ze swojej reguły w `groups.json`. Bywa inny niż przedrostek: `BAU_981_GROM` jest łowcą, więc ma `OUT`.

## Zwierzęta i potwory

`npcs/werewolf.json`, `stonewolf.json`, `wolf.json` i `sheep.json` to zwykłe postacie z `beast` (instancja z gry) i `"placed": false`: nie stoją
w świecie, przywołuje je `/spawn werewolf`. Plik nazywa się jak instancja z gry: `gobbo_green.json` to `GOBBO_GREEN`. Kopia pilnuje miejsca, w którym powstała, i znika po restarcie.

## Przejście ze starej wersji

- Baza: migracja `009_farm_keys.sql` przenosi relacje, zgony i pamięć z `raker:vino`, `sweeper:maleth` i `cook:hilda` na `bau_952_vino`, `bau_954_maleth`
  i `bau_951_hilda`.
- Rzeczy zmienione w panelu tłumaczy `Storage/Upgrades/ContentUpgrade.cs`: archetyp → zawód i bloki, dawne klucze → obecne, nazwa czynności
  (`activity`) → kroki (`Storage/Upgrades/OldActivities.cs`), dawne zawody (`farmer`) → kody z gry (`Storage/Upgrades/OldProfessions.cs`), bloki osobne dla każdego
  zawodu (`answer-farmer`) i podwójne drzewa (`farm.defend`, `social.greet`) → wspólne (`Storage/Upgrades/OldBlocks.cs`).
- Zniknęły: `archetypes.json`, `trees/village.json`, `trees/bandits.json`, losowanie postaci i komenda `/gen`.

## Kod

| plik | co robi |
|---|---|
| `Characters/BlockBook.cs`, `ProfessionDef.cs`, `RoutineBook.cs` | wczytanie bloków, zawodów i rutyn |
| `Characters/CharacterTree.cs` | lista zachowań → drzewo |
| `Characters/Own/` | warunki i kroki → węzły drzewa |
| `Characters/Day/` | kroki rutyny, lista obiektów, póz i ruchów, rutyna → drzewo |
| `Characters/BehaviorCheck.cs` | błędy, zanim gra przyjmie treść |
| `Panel/Web/js/behaviors/`, `js/npc/behaviors.js`, `js/npc/routine.js` | formularze |
| `tests/…/Npcs/BehaviorChecks.cs` | testy |

Jak nazywać bloki, rutyny i resztę: [nazwy-kodowe.md](nazwy-kodowe.md).
