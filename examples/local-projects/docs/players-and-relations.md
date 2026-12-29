# Gracze, relacje i baza

Gracz jest częścią świata: ma zapisany stan, sympatię każdego poznanego NPC i reputację na farmach, w miastach i w obozach.

## Baza (PostgreSQL)

- `start-server.cmd` najpierw uruchamia `database/start-database.ps1`. Pierwsze uruchomienie tworzy osobny klaster w `<serwer>/database/data`
  (port 5434, tylko 127.0.0.1), użytkownika i losowe hasło w `<serwer>/config/postgres.env`. Inne instalacje PostgreSQL zostają nietknięte.
- Potrzebny jest zainstalowany PostgreSQL (wystarczą programy, usługa może stać). Na Linuksie: `database/docker-compose.yml`.
- Zatrzymanie bazy: `database/start-database.ps1 -Stop`. Kopia zapasowa: `pg_dump` albo folder `data` po zatrzymaniu.
- Schemat to pliki `examples/GothicRoleplay/Persistence/migrations/*.sql`, wykonywane przy starcie, każdy raz. Zmiana schematu to nowy plik.
- Bez bazy tryb działa, ale nic nie zapisuje. Gdy baza wróci, gracze online wczytają się w ciągu minuty.
  Niewczytany gracz nie jest zapisywany, żeby pusty stan nie nadpisał prawdziwego.

| tabela | co trzyma |
|---|---|
| `account` | login oraz skróty hasła i kodu odzyskiwania |
| `player` | klucz tożsamości, konto, imię, wygląd, opis, gildia, świat i pozycja, zdrowie, czas gry |
| `player_item`, `player_gear` | ekwipunek i rzeczy założone |
| `player_person` | imię, relacja i notatka nadane innemu graczowi |
| `npc` | poznani NPC: klucz, np. `bau_950_lobart`, społeczność |
| `player_npc_relation` | sympatia -100..100, liczba rozmów, ciosów i zabójstw |
| `player_community_relation` | reputacja -100..100 w społeczności |
| `player_mission` | misje w toku i ukończone |
| `player_grudge` | trwające urazy społeczności, w godzinach gry |

Zapis następuje co minutę, przy wyjściu, przy zatrzymaniu trybu i po zmianie imienia innego gracza. Zapisuje się też ekwipunek i to, co założone.
Konta, wybór postaci i wygląd: [konta-i-postacie.md](konta-i-postacie.md). Pochodzenie i perki: [prolog.md](prolog.md).

## Okno postaci (B) i opisy

B otwiera nasze okno zamiast statystyk gry (`GAME_SCREEN_STATUS` jest wyłączony). To samo okno jest w menu Esc jako „Twoja postać”.

| zakładka | co pokazuje |
|---|---|
| Statystyki | paski zdrowia, many i kondycji, kafelki cech, obrażeń i pancerza, paski władania bronią, pochodzenie, czas w świecie i perki |
| Opis | własny opis, do 600 znaków i 20 wierszy, zapisywany przyciskiem albo Ctrl+Enter |
| Relacje | po cztery najsilniejsze relacje z miejscami i postaciami, przycisk otwiera całą listę |
| Przepisy | znane przepisy ze składnikami, według stanowiska, i liczba nieznanych |

Niezapisany tekst zostaje do wyjścia do ekranu logowania, także po zamknięciu okna.

Lewy Ctrl na innym graczu daje wybór: zobaczyć opis albo nadać (zmienić) imię i relację. Opis wysyła serwer, jeśli obaj stoją w tym samym
świecie, najwyżej 20 m od siebie. Nieznajomy pozostaje „Nieznajomym” także w oknie opisu.

Kod: `Gamemode/Players/CharacterWindow.cs`, `Messages/CharacterMessages.cs`, klient `player/character/` i `player/people/window/{meet,description}.nut`.
Testy: `tests/native-ui/tests/{character,people}.nut`.

## Utrata przytomności zamiast śmierci

Gracz bez zdrowia nie odradza się sam. Leży tam, gdzie upadł, dopóki ktoś go nie uzdrowi.

- **Pomoc:** inny gracz podchodzi (do 2,5 m) i naciska lewy Ctrl. Okno pokazuje jego mikstury i zioła lecznicze. Leczenie trwa 3 s i zużywa jeden przedmiot.
  Ruch powyżej 1 m, wyjęcie broni albo upadek ratującego przerywa pomoc, a przedmiot zostaje.
- **Zdrowie po wstaniu** zależy od przedmiotu, najmniej 10% maksimum. Mana i kondycja zostają takie, jakie były. Czasowe bonusy przepadają.
- **Jedzenie nie działa** (przedmioty `ITFO…`). Liczy się każdy inny przedmiot z efektem `health` w `items.json`.
- **Wyjście z gry nie pomaga:** zdrowie 0 zapisuje się w bazie i po powrocie postać po 5 s znowu leży w tym samym miejscu. Nie można się wylogować do lobby.
- Nieprzytomny nie mówi, nie szepcze i nie krzyczy. Czat globalny i OOC działa. Nikt nie przeszuka jego ekwipunku.
- **Przyjazny NPC pomaga sam** (zachowanie `NPC_AI_RESCUE`): po 8 s podbiega najbliższa postać z promienia 20 m, która lubi gracza (`friend`), klęka na 3 s i gracz wstaje z 25% zdrowia.
  Idzie jedna; gdy nie dojdzie albo wda się w walkę, próbuje następna. Nie pomaga śpiący, walczący ani zajęty rozmową. Mikstury nie zużywa.
  Liczby są w `settings.json → rescue` (w panelu: Zasady → Pomoc nieprzytomnym). `"attitude": "neutral"` sprawi, że pomoże też ktoś obojętny.
- Obojętny i wrogi NPC zostawia nieprzytomnego w spokoju.
- Administrator podnosi gracza w panelu przyciskiem leczenia.
- Turniej: kto padł na ringu, wstaje od razu. Śmierć przed wejściem do świata (lobby, prolog) też kończy się od razu.

Dla G2O to zwykła śmierć z wyłączonym odradzaniem. `Respawn()` oddaje gołego bohatera: 40 zdrowia, siła 10, domyślny wygląd i stan „nie zespawnowany”,
w którym gracz nie widzi żadnych NPC. `Rising.cs` przywraca więc miejsce, atrybuty, wygląd, przedmioty i założone rzeczy, a potem wywołuje `Spawn()`.
Nowa postać też ma w bazie zdrowie 0, ale zero czasu gry (`PlayerRecord.IsUntouched`), więc nie jest nieprzytomna.

Kod: `Gamemode/Players/Unconscious/`, `Gamemode/Life/Windows/RescueWindow.cs`, liczby w `Life/Rescue/FirstAid.cs`, klient `player/rescue/`,
pomoc NPC: `Agents/Social/Rescues.cs`, `Agents/Director/AgentDirector.Rescue.cs`, `Nodes/Actions/Rescue.cs`.
Testy: `RescueChecks.cs`, `NpcRescueChecks.cs`, `tests/native-ui/tests/rescue.nut`.

## Relacje

Wynik NPC = gildia + reputacja w jego społeczności + jego własna sympatia. Trwająca bójka i uraza mają pierwszeństwo.
Od wyniku zależy `player.attitude` w drzewach NPC: 40 przyjaźń, -20 chłód, -60 wrogość.

| stosunek | co robi grupa |
|---|---|
| `friend`, `neutral` | rozmawia i handluje, broń w ręku budzi ostrzeżenie |
| `cold` | rozmawia nieufnie |
| `hostile` | nie rozmawia, ale nie atakuje. Broń wyciągnięta bliżej niż `provokeRadius` oznacza atak całej grupy od razu, bez ostrzeżenia |
| `attack` | bójka trwa |

Bójki i urazy należą do całej społeczności. Grupa z `"attackOnSight": true` atakuje wroga, gdy tylko go zobaczy; tak samo zwierzęta i potwory. Zasada jest w `Agents/Social/Hostility.cs`.
Nazwy w kodzie: `CommunityDef` to społeczność (farma, miasto, obóz), `faction` jej część (np. straż), `Standing` punkty i stosunek, `Territory` teren.

Zwierzęta drapieżne to `FAC_PREDATORS`, a przyzwane potwory (skolopendromorf, Rozdzieracz, kamienny wilk) `FAC_MONSTERS`. Każda frakcja atakuje jedne i drugie od razu, gdy je zobaczy
(`sightRadius`, 20 m), a one atakują każdego. Owce uciekają. Nowa frakcja musi mieć obie na `hostile`; pilnuje tego `BehaviorChecks.cs`.
Relacja `hunt` działa tylko u zwierząt: zapisuje cel w kluczu `prey`, którego zachowania ludzi nie czytają.

| czyn | sympatia NPC | społeczność |
|---|---|---|
| rozmowa (lewy Ctrl), raz na 10 minut | +2, najwyżej do 30 | połowa zmiany |
| cios | -8 | połowa |
| zabójstwo | -60 | połowa |
| ukończona misja | według nagrody w `missions.json` | według nagrody |
| porzucona misja | -5 | połowa |
| zabicie wroga społeczności, np. wilka | | +5 |

Sojusznicy (`allies`) dostają część zmiany reputacji. Ujemne wartości wracają do zera o 12 punktów na dobę gry. `/forgive` czyści winy.

Liczby są w `behaviors/settings.json` → `relations`. Nowa farma lub miasto: frakcja w `factions` i wpis w `communities`:

```json
"onar": { "label": "Farma Onara", "kind": "farm", "factions": ["onar"], "allies": { "khorinis": 0.1 },
  "territory": [{ "x": 71000, "z": -11500, "radius": 6200 }] }
```

## Kod

| plik | rola |
|---|---|
| `Gamemode/Players/` | wejście, wczytanie, zapis, wyjście, imiona innych |
| `Gamemode/Players/RelationsWindow.cs` | upływ czasu i dane okna relacji |
| `Players/Character/PlayerCharacter.cs` | gracz w pamięci |
| `Relations/PlayerRelations.cs` | zasady zmian, bez serwera i bazy |
| `Persistence/Players/PlayerStore.cs` | kolejka operacji poza wątkiem gry |
| `Persistence/Players/PlayerRepository.cs` | SQL |

Testy: `dotnet run --project tests/GothicRoleplay.Checks`. Z `GOTHIC_ROLEPLAY_TEST_DB=<ścieżka postgres.env>` sprawdzają też prawdziwą bazę
we własnym, usuwanym potem schemacie. Testy nie kopiują DLL na serwer; build Debug samego trybu nadal to robi i wywołuje hot reload,
po którym serwer G2O czasem pada (błąd w `G2O_Server.exe`), więc po większych zmianach lepiej go zrestartować.
