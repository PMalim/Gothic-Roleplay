# Gothic Roleplay — generator zachowań NPC na drzewach zachowań

Przykładowy tryb gry dla **G2O 0.4.2** (C# SDK 0.3.2), w którym na farmie Lobarta pracują trzy NPC:
Vino grabi pole, Maleth zamiata obejście, a Hilda gotuje. Ich dzień zależy tylko od godziny, a zachowanie wobec gracza od
jego czynów i gildii (niżej: „Farma”). Drzewa i ich bieżący stan pokazuje edytor (F4).

- `examples/GothicRoleplay/` — tryb gry (C#), `GothicRoleplay.slnx` otwiera go z testami;
- `examples/GothicRoleplay/behaviors/` — **treść początkowa w JSON**; serwer wczytuje ją z bazy ([panel.md](panel.md#treść-w-bazie));
- `server/gothic-roleplay/` — skrypty serwera i klienta (akcje ruchu, podgląd 3D, config);
- `scripts/deploy-gothic-roleplay.ps1` — tworzy serwer `runtime/gothic-roleplay-server` z paczki G2O i wdraża tryb;
- `tests/GothicRoleplay.Checks/` — testy bez serwera (semantyka silnika, cała zawartość JSON, generator).

```powershell
.\scripts\deploy-gothic-roleplay.ps1 -DataFile ..\..\..\gothic-cpp\data.xml
```

```powershell
.\runtime\gothic-roleplay-server\start-server.cmd
```

```powershell
dotnet run --project tests/GothicRoleplay.Checks -c Release
# CHECKS=database, panel albo story uruchamia jedną część; wszystkie trzy mogą iść naraz
```

`-DataFile` jest potrzebny raz: paczka G2O nie ma `data.xml` (instancje NPC i przedmiotów z klienta Gothic), a bez niego
G2O nie utworzy żadnego NPC z nazwy instancji. Skrypt bierze całe SDK z checkoutu `plugin/`: moduł natywny z `plugin/dist/windows-x64/modules`
(buduje go `plugin/tools/Scripts/build.ps1 -Architecture x64`), a host, most CEF i ProtocolGen ze źródeł. Inny folder: `-PluginDirectory`.

## Farma

- **Dzień** (rutyny z krokami w `resident-edits.json`): praca, wspólne posiłki 7:00, 12:30 i 18:30, wieczór na podwórzu
  albo przy ognisku, sen we własnym łóżku. Potrzeb (głód, zmęczenie) ta trójka nie ma. Zmiana godziny od razu przerywa krok.
- **Narzędzia i meble**: `UseItem` (grabie `ITMI_RAKE`, miotła `ITMI_BROOM`) oraz `UseMob` z `seconds` (`STOVE`, `CHAIR`, `THRONE`,
  `BEDHIGH`). Gdy mebla nie da się zająć, postać przyjmuje pozę z `otherwise`.
  Gothic zapomina, że NPC używa narzędzia, gdy postać zmieni hosta albo wróci w zasięg gracza: narzędzie zostaje w ręku, a NPC stoi.
  `npc/movement/body/work.nut` na kliencie-hoście zauważa to po niecałej sekundzie i wznawia pracę (grabie, miotła, lutnia).
- **Rozmowa**: lewy Ctrl przy postaci zapisuje klucz `talk`; odpowiedź wybiera `TREE_WORLD_TALK` według `player.attitude`.
- **Stosunek** (`player.attitude`): `friend`, `neutral`, `cold` wynikają z gildii (`settings.json → guilds`, w grze `/guild`);
  `attack` i `hostile` z czynów gracza i mają pierwszeństwo.
- **Atak**: uderzenie jednego NPC wszczyna bójkę z całą społecznością (`TREE_WORLD_DEFEND`): pierwszy podnosi alarm, najbliżsi biegną z promienia
  `alarmRadius` (niżej: „Pomoc”). Bójka gaśnie `fightSeconds` po ostatnim ciosie; broń w ręku w pobliżu ją podtrzymuje, śmierć gracza kończy.
- **Uraza**: potem przez `grudgeHours` (zabójstwo: `murderHours`) godzin gry nie rozmawiają i przeganiają (`TREE_WORLD_SHUN`); broń
  wyciągnięta bliżej niż `provokeRadius` zaczyna bójkę od nowa. Społeczność wroga graczowi (`hostile`) też czeka na wyciągniętą broń i atakuje bez ostrzeżenia ([players-and-relations.md](players-and-relations.md)).
  Pamięć: `Agents/Social/SocialMemory.cs` i baza. Test: `/attitude`, `/forgive`.

Vino, Maleth i Hilda to zwykli mieszkańcy z własną listą zachowań i rutyną: [zachowania.md](zachowania.md).

## Układ projektu C#

Każdy katalog to jeden temat, a plik jedna klasa albo jedna część trybu (ok. 200 linii i mniej).

| katalog | co w nim jest |
|---|---|
| `Gamemode/` | tryb gry, czyli łączenie zasad z graczami: `Commands`, `Dialogue`, `Story`, `Missions`, `Items`, `Players`, `World` |
| `Rules/` | wymogi (`Requirements`) i akcje (`Actions`) dialogów i misji |
| `Npcs/`, `Dialogues/`, `Missions/` | własne postacie, dialogi, misje ([dialogi-i-npc.md](dialogi-i-npc.md), [missions.md](missions.md)) |
| `Agents/`, `BehaviorTree/`, `Nodes/`, `Generation/`, `Definitions/` | NPC, silnik drzew zachowań, węzły, generator |
| `Items/`, `Trading/`, `Relations/`, `Players/` | zasady przedmiotów, handlu, relacji i graczy, bez zależności od sieci |
| `WorldData/`, `Nav/` | dane z plików gry i siatka przejść |
| `Persistence/`, `Messages/`, `Editor/` | baza, protokół klienta, edytor drzew |
| `Panel/`, `Gamemode/Panel/` | panel WWW: mapa na żywo, gracze, bany, edycja NPC ([panel.md](panel.md)) |

## Architektura

```
behaviors/*.json ──► BehaviorContent ──► CharacterTree (zachowania postaci → drzewo)
                                              │
                                              ▼
                     TreeBuilder (JSON → węzły, "Use" poddrzew, $parametry)
                                              │
                                              ▼
AgentDirector: zmysły (frakcje) → potrzeby → harmonogram → tick drzewa ─► NpcCommands ─► akcje G2O / server/npc-actions
       ▲                                                                                        │
       └──────────── onNpcActionFinished (wynik od klienta-hosta) ◄─────────────────────────────┘
```

### Silnik drzewa (`BehaviorTree/`)

Niezależny od G2O, wzorowany na drzewach z Unity (Behavior Designer / NodeCanvas):

| element | znaczenie |
|---|---|
| `Node` | cykl życia `OnEnter → Execute → OnExit`, `OnAbort` przy przerwaniu; wyjątek w węźle = Failure i wpis w logu |
| `Sequence` / `Selector` | AND / OR; przerwania warunkowe **Self** (sekwencja sprawdza swoje warunki co tick) i **LowerPriority** (selektor sprawdza gałęzie o wyższym priorytecie i przerywa niższą) |
| `Parallel`, `RandomSelector`, `RandomSequence`, `WeightedRandom` | pozostałe kompozyty |
| dekoratory | `Inverter`, `Succeeder`, `Failer`, `Repeat`, `Retry`, `Cooldown`, `TimeLimit`, `Chance`, `Once`, `Guard` |
| **utility AI** | `UtilitySelector` + `Option`: ocena = waga · Π krzywa(źródło); ponowna ocena co `interval`, zmiana tylko o więcej niż `margin` (histereza) |
| tablice | `Blackboard` agenta i tablica świata (`global.` w kluczach, `global:` w celach) |

Korzeń postaci to `Selector` z przerwaniem `LowerPriority`, którego dziećmi są jej zachowania od najważniejszego
(np. *broni się → chowa broń → rozmawia → ostrzega → wita → dzień*). Gdy wyższe zaczyna być spełnione,
przejmuje sterowanie natychmiast, a przerwana gałąź sprząta po sobie (czyści kolejkę akcji NPC, zwalnia miejsce,
gra animację wyjścia z pozy siedzącej / śpiącej).

### Postać (`Characters/`, `WorldData/`)

Każda postać ma własną listę zachowań: dołączone bloki z `blocks.json` i te tylko jej. Opis: [zachowania.md](zachowania.md).
Kwestie z bloków trafiają do drzew jako `$parametry` (`$talkLines`, `$lines`, `$territory`), a do tego `$name`, `$label`, `$faction` i `$reach`.

Kwestie nad głową rysuje klient (`npc/overlay/speech.nut`): czcionka interfejsu z cieniem, jasnoszara, mniejsza od imienia, łamana na wiersze. Rośnie z ekranem i z ustawieniem „Imiona postaci" (Esc), a z odległością maleje.

### Agent i świat (`Agents/`)

- **Zmysły** co tick myślenia (domyślnie 0,3 s): z relacji frakcji (`settings.json → factions`: `hostile`, `fear`, `hunt`,
  `friend`) w tablicy lądują klucze `enemy`, `danger`, `threat`, `prey`, `friend`, `player`, `attacker` (+ `.distance`),
  `player.armed`, `player.attitude`, `player.guild`. Ciosy między zaprzyjaźnionymi NPC są anulowane.
- **Wydajność** (`AgentDirector.Loop.cs`): zmysły pytają tylko o postacie z sąsiednich kwadratów mapy (`Neighbours`), NPC daleko od graczy są
  odczytywani co 1 s, a nie co 0,2 s, i myślą `farSlowdown` razy rzadziej. Myślenie dostaje najwyżej 5 ms na krok serwera; kto się nie zmieścił,
  zaczyna w następnym, a walczący myślą zawsze. Koszt pokazuje wpis w logu co 2 minuty („ms pracy na sekundę, najdłuższy krok”).
- **Walka wręcz** (`TREE_COMBAT_MELEE`): cios, czasem poprawka, potem `HoldGuard`, czyli krążenie przodem do przeciwnika przez 0,5–1,3 s. Na zamach celu postać
  odskakuje albo zasłania się bronią (zasłona tylko miecz na miecz). Szansa rośnie z umiejętnością walki: 15% przy 0, 80% przy 100, z opóźnieniem 80–240 ms.
  Nie odskakuje w ścianę ani w przepaść. Unik robi host (`npc/movement/actions/guard-steps.nut`), bo tylko on widzi zamach na czas.
- Klient, który prowadzi NPC, pilnuje jego stroju i broni (`npc/movement/body/outfit.nut`). Zgubioną rzecz zakłada z powrotem po 1,5 s, broń tylko przy pustych rękach, najwyżej 5 razy, i pisze w logu gry „has lost”.
  Gdy broni i tak nie ma, gra wyciąga pięści, a NPC walczy pięściami.
- **Walka w grupie**: jeden cel bije naraz najwyżej `attackersAtOnce` NPC (2, Zasady świata). Reszta krąży i wchodzi, gdy ktoś odda kolej (`StrikeTurn`, `Agents/Fighting/StrikeTurns.cs`).
- **Pościg** (`Agents/Fighting/Pursuit.cs`): NPC nie oddala się w walce dalej niż `chaseRadius` cm (2000) od miejsca, w którym powinien być według planu dnia (`Agents/Fighting/FightPost.cs`;
  zaskoczony daleko od niego liczy od miejsca zaskoczenia). Kto nie dogania celu, odpuszcza też po `chaseSeconds` (15). Potem chowa broń i wraca trasą po siatce
  przejść do swojego planu dnia. Wroga poza tym zasięgiem nie zaczepia, chyba że wezwano go na pomoc. Przez `chaseRestSeconds` (30) nie goni tej samej osoby, chyba że ta go uderzy albo podejdzie na 3 m. Każde trafienie
  liczy czas pościgu od nowa. Bity broni się wszędzie: przez 10 s po ciosie nie odwraca się od nikogo bliżej niż 6 m, ale za granicą nie goni. Dotyczy też zwierząt i bójek między NPC.
- **Pomoc** (`Agents/Fighting/FightGround.cs`): każdy cios gracza wzywa `helpersAtOnce` (8) najbliższych z grupy, z odległości do `alarmRadius` (8000), także tych, których
  własne miejsce jest daleko. Pilnują gracza do 1500 cm od miejsca ostatniego ciosu, a 60 s po nim wezwanie wygasa. Kto stoi blisko, przyłącza się poza tym limitem.
- **Duże ciała** (`Agents/Fighting/BodyContact.cs`): odległość liczy się do środka postaci, więc do długiego stwora nie da się podejść na zwykły zasięg ciosu. Kto przez sekundę
  napiera i się nie zbliża (najdalej 550 cm), uznaje, że dotyka ciała, i bije stamtąd. Pamięta to 6 s. Dotyczy tylko celów, które nie są ludźmi, także graczy po `/instance`.
- **Nikt nie wraca do pracy w środku walki**: kto nie może dojść do celu, staje przodem do niego i próbuje znowu (ostatnia gałąź `TREE_COMBAT_MELEE`).
- **Obrót**: `Face` poza walką obraca postać krokiem (`npcbTurn`, `npc/movement/actions/turn.nut`), w walce od razu.
  Krok obrotu (`T_RUNTURNL/R`) leży w grze na osobnej warstwie (20) i powtarza się bez końca, a `getPlayerAni` go nie pokazuje. Dlatego zawsze zatrzymujemy go po nazwie:
  po obrocie i dodatkowo co sekundę w `posture.nut`.
- **Odkładanie narzędzi**: z ręki zabiera je dopiero koniec animacji `t_BROOM_S0_2_Stand` (`DEF_REMOVE_ITEM`). Marsz czeka na nią do 2,2 s, a potem `work.nut` zabiera narzędzie sam.
- **Strój**: założenie rzeczy działa w grze jak przełącznik, więc powtórzony rozkaz rozbiera NPC i też zgłasza sukces. Po ubraniu serwer wysyła hostowi `NpcOutfitMessage`,
  a `npc/movement/body/outfit.nut` ubiera na nowo każdego, kto stoi bez zbroi dłużej niż 1,5 s. W konsoli gry widać wtedy `NPC ... has lost ...`.
- **Alarm w grupie**: swoi zauważają napaść po 0,1–0,8 s, każdy w innej chwili.
- **Potrzeby** rosną zwierząt na godzinę gry (`needs` w ich karcie, np. `hunger`); węzeł `Satisfy` je obniża.
- **Rutyna** daje klucze `activity` (czego postać używa, np. `STOVE`), `asleep`, `trains`, `post` i `task` (numer wpisu).
  Węzeł `Routine` wstawia kroki z karty postaci, a źródło ocen `activity:STOVE` działa w utility.
- **Smart objects**: miejsca z `places.json` mają sloty; `UsePlace` rezerwuje slot na czas gałęzi (ognisko na 4 osoby
  jest pełne → utility wybiera co innego).
- **Alarm**: `RaiseAlarm` zapisuje `global.alarm`; ci, którzy bronią swoich, biegną na miejsce.
- **Zabójstwo**: zabójca dostaje klucz `kill` (pozycja ofiary) na 30 s — wilk żre zdobycz, myśliwy ją skóruje.
- **Symulacja bez hosta**: NPC daleko od graczy nie mają hosta, który wykonałby akcje. Wtedy każdy liść akcji ma
  wersję symulowaną (marsz przesuwa NPC krok po kroku po drodze; walka zadaje obrażenia według
  `strength`), więc wioska żyje także bez obserwatora; gdy gracz podejdzie, ten sam liść przełącza się na prawdziwą akcję.

### Ruch (`server/gothic-roleplay/client/npc/movement`)

Własne akcje G2O `BtGotoAction`, `BtChaseAction`, `BtFleeAction` (serwer: `server/npc-actions`, klient: `npc/movement`, ta sama
kolejność deklaracji). Klient-host steruje NPC co klatkę, liczy trasę po waypointach świata (`getNearestWaypoint` + `Way`),
pomija widoczne już punkty i odsyła wynik (`onNpcActionFinished`), który budzi drzewo.
Pętla biegu dobiera przedrostek animacji do modelu (owce i wilki mają tylko `S_FISTRUNL`).

Przy zmianach w tych plikach:

- G2O nadaje id klasom `NpcAction` w kolejności deklaracji. `BtGotoAction`, `BtChaseAction`, `BtFleeAction`, `BtFollowAction` i `BtTurnAction` muszą stać w tej
  samej kolejności na serwerze i kliencie, bez innych klas `NpcAction` przed nimi.
- Pościg i ucieczka nigdy nie używają `hop.nut` ani `setPlayerPosition`.
- Flagi ruchu: 1 = idzie zamiast biec, 2 = trasa po waypointach, 4 = wolno przeskoczyć przeszkodę.
- `npcbFollow` dostaje punkty jako tekst `x,y,z,zasięg skrętu,x,y,z,zasięg skrętu,...`.
- Etykiety z `npc/overlay` rysują się nad stroną CEF, dlatego `npcbCamSees` chowa je na panelach edytora.

### Siatka przejść ze skanu promieniami (`Nav/`, `npc/navigation`)

`/navscan test` skanuje 10 × 10 m wokół gracza, `/navscan farm` całą farmę (miejsca `farm-*` z zapasem 15 m). Skan robi klient gracza,
do 10 ms na klatkę: co 25 cm promienie w dół (kolejne powierzchnie: dach, piętro, podłoga), w górę (175 cm wolnego miejsca) i w bok do
sąsiednich pól na 7 wysokościach od 35 do 125 cm. Promienie trafiają w prawdziwy kształt obiektów z kolizją. Serwer składa wiersze w
`NavMap`, zapisuje `gamemodes/GothicRoleplay/nav/<nazwa>.nav` i podaje, które miejsca są odcięte. `/navscan view` rysuje pola wokół bohatera
(w F4 wokół środka widoku), `/navscan stop` przerywa, samo `/navscan` pokazuje raport.
Skan nie rozpoznaje wody (przezroczystych powierzchni), więc dno stawu wygląda jak podłoga. 
**Chodzenie po siatce** (`Nav/NavRouter.cs`, `Nodes/RouteNode.cs`, akcja `BtFollowAction`): `MoveTo`, `Patrol`, `Wander` i `Chase` pytają serwer o trasę
po `nav/farm.nav`. To A* w ośmiu kierunkach, blisko przeszkód drożej, potem prostowanie do samych zakrętów. Klient-host dostaje gotowe punkty
i skręca łagodnie: na otwartym terenie szerokim łukiem, przy ścianie prawie w samym zakręcie. Gdy NPC utknie, to miejsce jest przez 20 s drogie
i liść szuka objazdu; dopiero po dwóch nieudanych próbach z tego samego miejsca, i nigdy w walce, może przeskoczyć przeszkodę. `Chase` biegnie prosto, gdy droga jest wolna, a zza przeszkody trasą
odświeżaną najwyżej co 0,7 s. Szukanie tras ma limit 4 ms na krok serwera, reszta czeka na następny. Poza siatką działa jak dawniej
(waypointy świata), `Flee` ucieka na wprost. Trasę (niebieska) i miejsce utknięcia (czerwony krzyż) widać w F4 dla wybranego NPC, w `/bt view`
i dla wszystkich przy `/navscan view`. Kopia skanu w projekcie: `examples/GothicRoleplay/Nav/farm.nav`.
Sprawdzone: 650 tras między wszystkimi miejscami farmy (średnio ok. 1 ms), chód po trasie w Squirrel serwera z atrapami, skan prawdziwej farmy, testy `NavMap` i skan sztucznego świata (ściana, płot z żerdzi, stół, schody, piętro) w Squirrel serwera. Chodzenie po trasach niesprawdzone w grze.

### Kiedy NPC wolno przestawić

| Sytuacja | Co się dzieje |
|---|---|
| Walka, pościg, ucieczka, zagrożenie w pobliżu (`NpcAgent.InCombat`) | Nic go nie przestawia. Zablokowany w pościgu obchodzi przeszkodę: 0,7 s w bok, na zmianę z lewej i z prawej, a potem trasą po siatce. |
| Bez hosta (daleko od graczy) | Serwer przesuwa go po drodze o tyle, ile przeszedłby od ostatniej myśli (`Nodes/UnseenWalk.cs`). Na farmie po siatce, dalej po waypointach. Nie ma drogi: zostaje na miejscu. |
| Z hostem, poza walką, zablokowany | Szuka objazdu, od trzeciej próby może przeskoczyć przeszkodę. Gdy po `unstickSeconds` (15 s, Zasady → NPC w panelu) nadal stoi w tym samym miejscu, staje kawałek dalej na swojej drodze (`RouteNode.Rescue`). |

Serwer G2O nie zna waypointów bez pliku `wayfile`, dlatego sieć Khorinis jest w DLL (`Nav/newworld.ways`, 2959 punktów). Nową robi:
`dotnet run --project tests/GothicRoleplay.Checks -- ways "<folder Gothic II>" examples/GothicRoleplay/Nav/newworld.ways`.
Sprawdzone na serwerze testowym bez graczy: w ciągu kilku pór dnia żaden z 349 NPC nie skoczył. Walka z graczem niesprawdzona w grze.

## Format JSON

Wszystkie pliki dopuszczają komentarze `//` i przecinki na końcu list. Zapis pliku przeładowuje treść w działającym
serwerze; błąd (zły typ węzła, nieznany parametr, brak `$parametru`, rekurencja `Use`) jest zgłaszany z dokładną ścieżką
węzła i podpowiedzią, a wioska działa dalej na poprzedniej wersji.

### Drzewo (`behaviors/trees/*.json`)

```jsonc
{ "trees": {
  "survive.flee": {
    "type": "Sequence", "abort": "Self",
    "children": [
      { "type": "Compare", "key": "danger", "op": "exists" },
      { "type": "Compare", "key": "danger.distance", "op": "<=", "value": 1800 },
      { "type": "Succeeder", "child": { "type": "Cooldown", "seconds": 12,
          "child": { "type": "Say", "lines": ["Pomocy! Straż!"] } } },
      { "type": "Flee", "from": "danger", "distance": 2600 }
    ]
  }
} }
```

Węzeł: `type`, opcjonalnie `name` (widoczna w podglądzie), `children` albo `child`, reszta to parametry. Poddrzewo
wstawia `{ "type": "Use", "tree": "TREE_COMBAT_MELEE", "with": { "target": "attacker" } }`. Pełną paletę węzłów z parametrami
zapisuje komenda `/nodes` do `behaviors/NODES.md`. Węzły NPC:

| grupa | węzły |
|---|---|
| ruch | `MoveTo`, `Wander`, `Chase`, `Flee`, `Patrol`, `Face`, `InRange` |
| czynności | `Animate` (wejście / pętla / wyjście), `Gesture`, `Say`, `UsePlace`, `Satisfy`, `UseMob` |
| walka | `DrawWeapon`, `Sheathe`, `Attack`, `HoldGuard`, `StrikeTurn` |
| świat | `RaiseAlarm`, `Hosted` |
| dane | `Compare`, `SetValue`, `Wait`, `Log`, `Succeed`, `Fail` |

Cele (`target`, `from`, `around`): klucz tablicy (`enemy`, `bb:kill`), `global:alarm`, `home`, `here`,
`place:work` (miejsce przydzielone w roli), `at:pasture` (miejsce po id), `point:x,y,z`.

Źródła ocen utility: `need:hunger`, `activity:STOVE`, `has:klucz`, `health`, `night`, `day`,
`bb:klucz`, `global:klucz`, `random`, `const:0.5`. Krzywe: `linear` (`slope`, `offset`), `quadratic` (`exponent`),
`inverse`, `logistic` (`threshold`, `slope`), `step` (`threshold`).

### Miejsca (`behaviors/places.json`) i ustawienia (`behaviors/settings.json`)

Miejsce: `id`, `kind` (rodzaj, do którego odwołują się węzły), pozycja, `radius`, `slots`. W grze
`/place add campfire 4 200` dopisuje miejsce w pozycji gracza (i zapisuje plik), `/place list`, `/tp <id>`.
Ustawienia: świat, punkt gracza, czas startu i noc, promienie zmysłów / podglądu / kwestii, odradzanie,
relacje i kolory frakcji. Społeczność z jedną frakcją o tym samym kluczu nie podaje `factions`.

## Edytor drzew w grze (CEF)

**F4** albo `/editor` otwiera edytor nad grą: strona CEF `cef://bt-editor.html` jest przezroczysta, a kamera odpina się od
bohatera i lata nad światem. Kliknięcie postaci (w świecie albo na liście) prowadzi do niej kamerę i otwiera obok jej schemat.

- **Kamera**: W S A D lot, E / Q góra / dół, Shift szybciej, przeciąganie myszą obrót, kółko bliżej / dalej. Po wybraniu
  postaci kamera krąży wokół niej i trzyma ją pośrodku odsłoniętej części ekranu; klawisz lotu albo „Odepnij kamerę”
  ją uwalnia. Do postaci, której klient nie ma wczytanej (gra podaje wtedy 0,0,0), kamera leci na pozycję z serwera. Bohater leci ukryty pod kamerą (żeby serwer streamował okolicę), NPC go wtedy nie widzą, a po zamknięciu
  wraca tam, gdzie stał („Zamknij edytor i stań obok” zostawia go przy postaci). Czat, paski HP i napisy 3D są na ten czas
  ukryte; imię postaci pokazuje się przy kursorze.
- **Lewy panel** (zwijany): *Postacie* (lista, „Dodaj postać…” stawia kopię postaci na środku widoku, z jej zachowaniami albo
  pustym drzewem), *Moby* (stawianie zwierząt i potworów: [moby.md](moby.md)), *Świat* (obiekty, moby do używania i efekty: [budowanie.md](budowanie.md)), *Drzewa* (nazwane drzewa z plików), *Pomoc* (pora dnia i skróty).
- **Prawy panel** (przeciągnij lewą krawędź, „Maksymalizuj” = cały ekran): *Schemat*, *Właściwości NPC* (zachowanie, potrzeby,
  przenieś / zabij / usuń), *Blackboard* (pamięć). Węzeł pokazuje nazwę, typ techniczny i linię opisu; po kliknięciu jego
  pola są w siatce właściwości pod schematem. Wygląd: układ Visual Studio (ciemny), rozmiary w `BT-EDITOR.CSS` od `html { font-size }`. Nazwy polskie są w `Editor/web/BT-LABELS.JS`; w JSON zostają techniczne (nowy węzeł bez wpisu ma
  nazwę techniczną).
- **Przegląd / Edycja węzłów** (Tab): schemat otwiera się w przeglądzie. Każda gałąź to karta: pod GDY warunki, pod ROBI kroki po kolei,
  a gotowe drzewa są rozwinięte na miejscu z wartościami tej postaci. Warunek ma zielony kwadrat, gdy jest teraz spełniony, a pusty z dopiskiem
  „teraz: …”, gdy nie. Żółta ramka: co postać robi („Teraz” albo A przesuwa tam widok). Kliknięcie wiersza pokazuje jego pola; części gotowego drzewa
  zmienia się po „Otwórz drzewo”. Dodawanie i łączenie węzłów jest w edycji. Model kart: `Editor/web/BT-FLOW.JS`, zdania: `BT-LABELS.JS`.
- **Zastosuj** (Ctrl+Enter) buduje drzewo na serwerze i od razu podmienia je postaci (błąd = komunikat i czerwona ramka
  na węźle, NPC działa dalej po staremu). Działający węzeł świeci na żółto, sukces ma zieloną ramkę, porażka czerwoną.
- „Otwórz drzewo” na poddrzewie otwiera nazwane drzewo; **Testuj** daje je wybranej postaci (tryb `test: nazwa`),
  **Zapisz** (Ctrl+S) nadpisuje tylko to drzewo w jego pliku (komentarze innych drzew zostają), nowe drzewa trafiają do
  `trees/editor.json`. Zapis idzie do serwera **i** do źródeł w repozytorium (`editor-source.txt` z
  deploy-gothic-roleplay.ps1), więc następny deploy go nie skasuje. Pozycje węzłów: `behaviors/editor.layout`.
- Obsługa schematu: PPM / spacja / dwuklik: paleta węzłów i drzew; przeciągnij z wyjścia na węzeł albo w puste
  miejsce (nowy węzeł od razu podpięty); przeciągnięcie wejścia odpina; kolejność dzieci = kolejność z góry na dół
  (numerki). Shift = przesuwanie z poddrzewem, Ctrl = zaznaczanie ramką, Ctrl+C/V/D, Ctrl+Z/Y, Del, L (ułóż), F (całość).
  Esc cofa po kroku (paleta, zaznaczenie, schemat, edytor), F4 zamyka od razu.
- Zmiany z edytora są „na żywo”: przeładowanie JSON (`/reload`, zapis pliku) zachowuje własne drzewa NPC,
  a „zwykłe dla tej postaci” w zakładce *Właściwości NPC* wraca do drzewa z generatora.

Pliki: `examples/GothicRoleplay/Editor/*.cs` (serwer: katalog węzłów, konwersja drzew, sesje graczy, zapis plików),
`Editor/web/BT-EDITOR.*` (strona), `server/gothic-roleplay/client/npc/editor` (przeglądarka, kursor, F4), `npc/camera` (kamera, klikanie NPC w świecie).
Stronę można oglądać bez gry: `dotnet run --project tests/GothicRoleplay.Checks …` generuje
`Editor/web/dev/mock-data.js` z prawdziwych drzew, potem `node examples/GothicRoleplay/Editor/web/dev/serve.js examples/GothicRoleplay/Editor/web 5181`
i otwórz http://127.0.0.1:5181 — NPC i podgląd na żywo są wtedy symulowane.

## Komendy

| komenda | co robi |
|---|---|
| `/bt view` | włącza / wyłącza podgląd nad głową NPC, na którego patrzy kamera (domyślnie wyłączony) |
| `/bt`, `/bt full`, `/bt <id>` | aktywna gałąź / całe drzewo NPC w focusie albo najbliższego (pełne także do logu) |
| `/bb`, `/npc` | tablica i karta postaci |
| `/village`, `/spawn <postać> [ile]` | wszyscy stają od nowa / kopia postaci obok ciebie, np. `/spawn werewolf` |
| `/need <potrzeba> <0..1> [*]`, `/time HH:MM` | wymuś potrzebę, zmień porę dnia |
| `/guild [id]`, `/attitude`, `/forgive` | gildia gracza, stosunek frakcji do ciebie, wybaczenie win |
| `/kill`, `/ghost`, `/tp`, `/place …` | zabij NPC, niewidzialność dla NPC, teleport, edycja miejsc |
| `/instance <nazwa> [nick \| id]`, `/instance reset` | zmienia ciało gracza na instancję z `data.xml` serwera (np. `WOLF`), cechy i zdrowie zostają; `reset` przywraca postać |
| `/create <id> <imię>`, `/create here <id>` | nowa własna postać w miejscu gracza, przeniesienie jej ([dialogi-i-npc.md](dialogi-i-npc.md)) |
| `/memory`, `/memory set \| remove <fakt>` | co NPC pamiętają o graczu, zmiana do testów |
| `/navscan test`, `farm`, `view`, `stop` | siatka przejść ze skanu promieniami (wyżej) |
| `/editor`, klawisz F4 | edytor drzew w CEF (wyżej) |
| `/nodes`, `/stats`, `/reload`, `/help` | paleta węzłów, statystyki, przeładowanie, lista komend |

## Sprawdzone i niesprawdzone

- Sprawdzone (2026-12-19): `tests/GothicRoleplay.Checks` — 2639 sprawdzeń: przerwania Self / LowerPriority, utility
  z histerezą, dekoratory, parsery, błędy JSON, zbudowanie drzew wszystkich postaci.
  Serwer G2O 0.4.2.0 z modułem z bieżących źródeł (bez graczy): tryb się ładuje, 25 NPC powstaje, symulacja bez hosta
  działa (~80 myśli/s, myśliwi polują na wilki, wilki się odradzają), brak błędów węzłów w kilkuminutowych przebiegach.
  Co 2 minuty log pokazuje, czym zajmuje się wioska, np.
  `07:45: żywych 25/25, z hostem 0, 80 myśli/s; dzień/pracuje 10, pasie się/trzyma się stada 6, służba/patroluje 3, obóz/warta 3`.
- Edytor (2026-12-20): sprawdzenia offline (schemat pól = parametry rejestru dla każdego węzła, edytor → JSON → drzewo
  bez zmian dla wszystkich drzew, zapis do pliku z zachowaniem komentarzy, mapowanie zbudowanych węzłów na węzły
  edytora, błąd wskazuje węzeł); strona w przeglądarce z danymi podglądu: otwieranie drzew i NPC, paleta, łączenie,
  edycja pól, zastosowanie, podświetlanie na żywo; serwer ładuje BT_EDITOR.ZIP, CEF.dll i skrypty bez błędów.
- Edytor nad grą (2026-12-24): strona sprawdzona w przeglądarce (1366×768, 1080p, 1440p), `npc/camera` wykonany w Squirrel
  serwera z atrapami funkcji klienta (lot, orbita, wybór kliknięciem, powrót bohatera). **Kamera w kliencie niesprawdzona.**
- **Niesprawdzone w grze** (edytor, lista NPC i podgląd na żywo działały u użytkownika 2026-12-24): ruch akcjami klienta, animacje póz (siedzenie, sen,
  modlitwa, warta), dymki i podgląd 3D, walka z hostem, kolejność klas akcji po stronie klienta. Pozycje miejsc pochodzą
  z punktów przykładu `mission` z G2O 0.4.2 (owce, wilki, goblin) i z interpolacji między nimi — mogą wymagać
  poprawienia w grze (`/place add`, `/place del`).
