# Skrzynie i magazyny

Każda skrzynia świata otwiera okno serwera. Zawartość jest wspólna dla wszystkich i zapisuje się w bazie.

## W grze

| kto | co może |
|---|---|
| **Przyjaciel gildii** (nastawienie „przyjazne”, od 40 punktów, albo gildia gracza jest przyjazna) | otwiera bez wytrycha, bierze i wkłada |
| **Każdy inny** | zamkniętą otwiera wytrychem (w lewo, w prawo), otwartą od razu. Może tylko brać, i to jest kradzież |
| **Skrzynia niczyja** (poza ziemią farm, miast i obozów) | bierze i wkłada każdy, zamek też trzeba otworzyć wytrychem |

**Przyłapanie.** Liczy się zły ruch wytrychem, otwarcie zamka i każda wzięta rzecz. Samo zajrzenie do otwartej skrzyni nie jest kradzieżą.
Jeśli ktoś z gildii nie śpi i jest do 6 m, krzyczy, a cała jego gildia atakuje. Do tego dochodzi grzywna (tam, gdzie jest prawo), −25 u świadka i −12 reputacji.
Złodziej rzeczy wtedy nie dostaje. Nocą, gdy domownicy śpią, nikt nie zauważy.

Otwarty zamek zostaje otwarty dla wszystkich do następnego napełnienia (6 godzin, skrzynie miasta 2 godziny). Wtedy skrzynia dostaje to, czego brakuje, a rzeczy graczy zostają.
Po restarcie serwera skrzynia napełnia się przy pierwszym otwarciu.

## Skąd są dane

`behaviors/gothic-chests.json` powstaje z plików gry (`/khorinis map`): 159 skrzyń z miejscem, zamkiem i zawartością. Długość zamka jest taka jak w grze, kolejność ruchów losowa.
Bez kluczy, pism, run, pierścieni, amuletów, rzeczy z misji i mikstur na stałe, bo skrzynia napełnia się w kółko.
Właścicielem jest gildia, na której ziemi stoi skrzynia: [tereny](panel.md).

Własną zawartość i nazwę daje miejsce rodzaju `Treasure` w `life.json` w tym samym punkcie. Ma pierwszeństwo przed skrzynią z gry.
Skrzynia postawiona w F4 jest od razu pustym, otwartym magazynem tej gildii, na której ziemi stoi.
Czas napełniania i odległość: `rules.theft`, `storeMinutes` i `hearing`.

## Kod

`Life/Stores` (`StoreBook` zna wszystkie skrzynie, `StoreKeeper` napełnia i pamięta zamki), `Gamemode/Life/Places/Stores.cs` (zaufanie i przyłapanie), okna `LockWindow.cs` i `StoreWindow.cs`.
Klient: `client/player/life/chests`. Skrzynię wskazuje jej położenie (`chest:x,y,z`), a serwer sprawdza odległość. Bohater klęka i rusza wytrychem animacjami gry.
Rzeczy leżą w tabeli `chest_item` pod kluczem `store/…`. Testy: `Life/WorldChestChecks.cs` i `tests/life.nut`.
