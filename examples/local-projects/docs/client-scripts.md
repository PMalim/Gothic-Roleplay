# Skrypty klienta: układ folderów i gracze

Źródła są w `server/gothic-roleplay`. Folder `runtime/gothic-roleplay-server` to kopia, którą nadpisuje `scripts/deploy-gothic-roleplay.ps1`.

| folder | gdzie działa | co zawiera |
|---|---|---|
| `client/` | w grze każdego gracza | interfejs, kamera, ruch NPC. Listę startową ma `client/client.xml` |
| `server/` | na serwerze | `bootstrap.nut` (start C#) i `npc-actions/` (rozkazy ruchu dla NPC). Listę ma `server/server.xml` |
| `lang/` | obie strony | `pl.json` z tłumaczeniami. Część dla klienta trafia do `client/lang/lang.g.nut` |
| `resources/` | pobierane przez graczy | tekstury i animacje w VDF |

Reszta logiki serwera jest w C#: `examples/GothicRoleplay`. W `client/generated` na serwerze leżą pliki robione przy wdrożeniu (`protocol.g.nut`, `cef-bridge.nut`), nie ma ich w źródłach.

Każdy większy folder ma plik XML z listą skryptów. Nowy plik `.nut` trzeba tam dopisać w kolejności ładowania.
Duża klasa jest podzielona na pliki według zadań, np. `ui/lists/log/` ma `log.nut` (pola i konstruktor), `rows.nut`, `selection.nut`, `painting.nut` i `mouse.nut`. Metody dopisuje się tam jako `function UiLog::nazwa()`.
Te pliki muszą stać w XML zaraz po klasie, przed klasami, które po niej dziedziczą. Klas akcji NPC (`NpcAction`) nie dzielimy w ten sposób.

Ścieżki w tabeli niżej i w innych opisach liczą się od `client/`.

| folder | co zawiera |
|---|---|
| `ui/` | natywne UI, opis: [native-ui.md](native-ui.md) |
| `npc/movement` | ruch NPC: `actions` (akcje), `motion` (chód i omijanie), `terrain` (grunt i przeszkody), `body` (narzędzia, strój). Serwerowa połowa akcji to `server/npc-actions`, kolejność klas musi być w obu taka sama |
| `npc/overlay` | napisy nad głowami NPC, rozmowa (lewy Ctrl) |
| `npc/camera`, `npc/editor` | kamera i okno edytora (F4), lądowanie bohatera po zamknięciu |
| `npc/placing` | podgląd, koło obrotu i wybieranie przy stawianiu pod F4 ([budowanie.md](budowanie.md)) |
| `building` | postawione obiekty w świecie |
| `npc/navigation` | skan terenu i podgląd siatki |
| `player/people` | gracze, imiona, relacje |
| `chat/` | czat, opis: [chat.md](chat.md) |
| `menu/` | menu Esc, opis: [menu.md](menu.md) |
| `dialogue/` | rozmowa z NPC i handel, opis: [khorinis.md](khorinis.md) |
| `lobby/` | logowanie, wybór postaci i kreator, opis: [konta-i-postacie.md](konta-i-postacie.md) |
| `prologue/` | scena i rozmowa po utworzeniu postaci, opis: [prolog.md](prolog.md) |
| `player/hud` | paski życia, kondycji i many w złotych ramkach na dole ekranu, opis: [kondycja.md](kondycja.md); ukrywa paski Gothica |
| `player/daytime` | widnokrąg pory dnia w lewym dolnym rogu |
| `player/items` | używanie przedmiotów, bonusy na ekranie, efekty i dźwięki, opis: [items.md](items.md) |
| `player/exchange` | handel między graczami: zaproszenie i okno, opis: [handel.md](handel.md) |
| `player/crafting` | stanowiska i okno rzemiosła, opis: [crafting.md](crafting.md) |
| `lang/` | tłumaczenia tekstów, opis: [translation.md](translation.md) |
| `player/territory` | duży napis po wejściu na teren farmy, miasta albo obozu |
| `player/people/list` | F5: lista graczy z portretami głów (`NPCB_HEADS.VDF`), zamiast `default/client/playerlist.nut`. Obcy nie mają imion, NPC nie ma na liście. Głowa i twarz przychodzą z serwera w `PlayerIdentityMessage`, bo gra zna wygląd tylko graczy w pobliżu |
| `player/life` | miejsca używane lewym Ctrl, okna tablicy, skrzyń i bractwa, stan życia postaci, opis: [zycie.md](zycie.md) |
| `player/work` | stan gleby podczas pracy na polu, opis: [prace.md](prace.md) |
| `player/missions` | dziennik misji (L) i licznik zebranych rzeczy, opis: [missions.md](missions.md) |
| `player/inventory` | ekwipunek: `items` (dane), `actions` (użycie), `window` (części okna) |

W głównym folderze zostają pliki, które czyta sam serwer: `config.xml` i `scripts.xml`.

## Gracze

`playersGet(id)` zwraca `PlayerPerson` albo `null` (NPC nie są w tej strukturze). `playersHero()` zwraca własną postać (`PlayerHero`).

| funkcja | wynik |
|---|---|
| `playersOthers()`, `playersNear()` | inni gracze: wszyscy, tylko w pobliżu |
| `playersByKey(klucz)` | gracz o danym kluczu |
| `playerFocused()` | gracz, na którego patrzysz |

| `PlayerPerson` | znaczenie |
|---|---|
| `id`, `key`, `nick` | numer na serwerze, stały klucz, prawdziwy nick (nie pokazuj go graczowi) |
| `name()`, `known()` | imię nadane przez gracza albo „Nieznajomy” |
| `relation()`, `note()` | relacja z `PlayerRelations` (`id`, `title`, `color`), notatka |
| `remember(imię, relacja, notatka)`, `forget()` | zapis i usunięcie |
| `exists()`, `isNear()`, `isHero()`, `identified()` | stan |
| `position()`, `distanceTo(osoba)`, `health()`, `maxHealth()`, `dead()`, `armor()`, `weaponMode()` | dane czytane z gry w chwili pytania |

`PlayerHero` ma też `strength()`, `dexterity()`, `mana()`, `maxMana()`, `level()` i `guild()`.

Nową relację dopisz w `player/people/relations.nut`.

### Sloty 1–9

Klawisze 1–9 obsługuje sam Gothic: 1 to założona broń biała, 2 dystansowa, 3–9 założone runy i zwoje. `player/inventory/items/slots.nut`
tylko odczytuje te miejsca (`getPlayerMeleeWeapon`, `getPlayerRangedWeapon`, `getPlayerSpell`), a ekwipunek pokazuje je w górnym rzędzie i jako
cyfrę na przedmiocie. Żeby przedmiot trafił pod klawisz, wystarczy go założyć.

### Napis nad postacią

`player/daytime` rysuje medalion z niebem: `sky.nut` liczy z godziny gry położenie słońca (6:00–20:00) i księżyca oraz kolory, `dial.nut` składa
warstwy, `window.nut` pokazuje go w lewym dolnym rogu i chowa pod otwartym oknem i edytorem. Godziny nie podaje. Kolory pór dnia: `DaytimeColors`.

`player/people/focus` zastępuje napis i pasek życia Gothica dla wszystkiego, na co patrzysz: `target.nut` zbiera dane, `plate.nut` rysuje,
`anchor.nut` trzyma punkt w świecie nad głową, `show.nut` podpina się pod `onRenderFocus`.

- Położenie liczy `Projector3d` z tego punktu, a nie `x` i `y` ze zdarzenia. Dzięki temu napis trzyma się postaci przy szybkim ruchu kamery, także
  przez chwilę po utracie fokusa.
- Pasek życia widać tylko, gdy twoja postać ma wyjętą broń. Jasny odcinek to życie stracone przed chwilą.
- Napis skaluje się z ekranem i lekko maleje z odległością. Gracz zmienia wielkość w Esc → Ustawienia → „Imiona postaci”.
- Kolory i wymiary to stałe na początku `plate.nut` i `target.nut`.

### Imiona

- Patrząc na gracza, naciśnij lewy Ctrl. Okno `player.person` pozwala nadać imię, relację i notatkę.
- Imię trafia do gry przez `setPlayerName`, które działa tylko u tego klienta. Widać je więc w napisie nad postacią, na liście graczy i na czacie,
  a kolor napisu pokazuje relację. Jej nazwa stoi małym drukiem pod imieniem, u nieznajomego nie ma nic (życzenie autora: bez podpowiedzi o Ctrl).
- Zapis leży w `LocalStorage` klienta (`player.known.<klucz>`), osobno dla każdego serwera. Serwer nie zna nadanych imion.
  Usunięcie folderu `Multiplayer/Store` albo zmiana adresu serwera je kasuje.
- Klient trzyma `LocalStorage` w JSON, dlatego tekst jest zapisywany w ASCII (`playerTextEncode`).

### Klucz gracza

Serwer wysyła `PlayerIdentityMessage(Player, Key)`. Klucz to skrót konta G2O (UID) i nicku, więc:

- ten sam gracz z tym samym nickiem jest rozpoznawany po powrocie, także pod innym `id`;
- inny nick to dla innych nowa, nieznajoma osoba;
- z klucza nie da się odczytać UID.

Sekret do skrótu powstaje przy pierwszym starcie w `gamemodes/GothicRoleplay/player-data/identity.key`. Zachowaj ten plik przy przenoszeniu serwera:
bez niego wszystkie zapisane imiona przestaną pasować.

Prawdziwy nick nadal dociera do klienta (wysyła go sam G2O), więc zmodyfikowany klient może go odczytać.

Testy: `node tests/native-ui/run.js <folder serwera G2O> [folder Gothica]` (`people.nut`, `inventory.nut`).
