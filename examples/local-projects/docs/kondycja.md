# Życie, mana i kondycja

Na dole ekranu, pośrodku, są paski z oryginalnych tekstur Gothica: życie, obok mana, a pod nimi cienki pasek kondycji. Życie i mana mają liczby.
Utracona część przez chwilę świeci jaśniej. Poniżej 25% życia ramka paska pulsuje na czerwono. Wskaźnik chowa się pod otwartym oknem, zostaje przy pisaniu na czacie.

## Kondycja

| co | domyślnie | pole w `settings.json` → `stamina` |
|---|---|---|
| maksimum | 100 | `max` |
| zebranie sztuki z pola | 3 | `gather` |
| sekunda pracy przy stanowisku | 1,5 | `workPerSecond` |
| odpoczynek | 0,5 na sekundę | `perSecond` |
| zaczyna wracać po wysiłku | 3 s | `restAfterSeconds` |

- Bez sił nie podniesiesz rzeczy z pola ani nie zaczniesz pracy. Zwykłe przedmioty z ziemi, bieg i walka nic nie kosztują.
- Jedzenie oddaje ją od razu (efekt `stamina`, opis: [items.md](items.md)), najwięcej gulasz i zupa rybna.
- Stan zapisuje się w bazie (`player.stamina`). Utrata przytomności jej nie zmienia.
- W panelu: „Zasady świata → Kondycja”, a stan gracza na jego karcie.

## Odpoczynek w łóżku

Łóżka używa się jak w Gothicu. Po 12 sekundach leżenia gracz dostaje bonus „Wypoczynek”: +0,5 kondycji na sekundę przez 10 minut, także podczas pracy.
Kolejny odpoczynek odnawia czas, ale nie zwiększa bonusu. Wstanie przed końcem przerywa odpoczynek.

- Łóżko należy do miejsca, na którego terenie stoi. Odpocznie w nim przyjaciel tego miejsca albo ktoś z reputacją co najmniej 20 i bez wrogości czy chłodu.
  Inni mogą się położyć, ale bez bonusu. Łóżko na niczyjej ziemi jest dla każdego.
- `settings.json` → `bed` (`seconds`, `bonus`, `reputation`), w panelu „Zasady świata → Łóżka”. Siła i czas bonusu: `rested` w `items.json` (pole `staminaPerSecond` działa w każdym bonusie).
- Pytanie gry „jak długo chcesz spać” jest wyciszone (`player/bed/bed.nut`), bo przestawiałoby czas tylko u jednego gracza.
- Kod: `Players/BedRules.cs`, `Gamemode/Players/BedResting.cs`, wiadomość `BedMessage` (66). Testy: `BedChecks.cs`, `tests/native-ui/tests/bed.nut`.

## Kod

`Players/Stamina.cs` liczy, `Gamemode/Players/PlayerStamina.cs` podpina pod serwer i wysyła `StaminaMessage` (48), `Gamemode/Items/Pickups.cs` to jedyne miejsce,
które decyduje o podniesieniu rzeczy. Klient: `player/hud` (`bars.nut` rysuje pasek, `vitals.nut` układa i odświeża, rozmiary i kolory w `VitalKinds`).
