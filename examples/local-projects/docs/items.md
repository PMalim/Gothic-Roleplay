# Przedmioty: użycie, animacje i czasowe bonusy

> Najwygodniej zmieniać to w panelu ([panel.md](panel.md)). Źródłem jest baza; plik JSON poniżej to treść początkowa i nie nadpisze wpisu zmienionego w panelu.

Nowy przedmiot używalny to wpis w `examples/GothicRoleplay/behaviors/items.json`. Kod nie jest potrzebny, a zapis pliku na serwerze działa bez restartu.
Po błędzie w pliku serwer zostaje przy poprzedniej treści i pisze w logu, co jest nie tak.

| plik | co zawiera |
|---|---|
| `behaviors/items.json` | nasze przedmioty, animacje i bonusy |
| `behaviors/gothic-items.json` | efekty oryginalnych przedmiotów, odczytane z `GOTHIC.DAT`. Nie edytuj: nadpisuje go `/items map` |

Wpis w `items.json` zastępuje wpis z gry w całości (efekty się nie sumują). Klucz to instancja przedmiotu, np. `ITFO_STEW`.
Listów, ksiąg, map i broni ten system nie obejmuje: obsługuje je sama gra. Wpis broni, zbroi albo runy może mieć tylko `name`; niczego nie zużywa.

Pełna lista (867 przedmiotów z nazwą, ceną, rodzajem i opisem) jest w `behaviors/khorinis.json` → `Items`. Robi ją `/khorinis map`, a same przedmioty,
bez ruszania mieszkańców: `dotnet run --project tests/GothicRoleplay.Checks -- items "C:/Gry/Gothic II"`. Rzeczami o cenie 0 (klucze, listy z zadań) nikt nie handluje.

## Przykład

```json
"ITFO_STEW": {
  "animation": "rice",
  "cooldown": 10,
  "requires": { "Strength": 20 },
  "effects": [
    { "type": "health", "amount": 20 },
    { "type": "bonus", "bonus": "BONUS_FULL" },
    { "type": "visual", "effect": "SPELLFX_HEAL", "seconds": 2 }
  ]
}
```

## Pola przedmiotu

| pole | znaczenie |
|---|---|
| `name` | nasza nazwa zamiast nazwy z gry |
| `animation` | nazwa z sekcji `animations`; brak: efekt od razu, bez ruchu |
| `seconds` | jak długo trwa czynność; brak: czas z animacji |
| `reusable` | `true`: przedmiot nie znika (lutnia, miotła). Drugie użycie kończy czynność przed czasem, bez efektów |
| `cooldown`, `cooldownGroup` | sekundy do następnego użycia; przedmioty z tą samą grupą mają wspólny czas |
| `whileFighting` | `true`: można użyć z wyjętą bronią |
| `requires` | najmniejsze wartości cech |
| `effects` | lista efektów, po kolei |
| `value` | wartość w złocie zamiast tej z gry; targowiska liczą od niej ceny, 0: nikt tym nie handluje |

## Broń, zbroje, runy i ozdoby

W panelu (Przedmioty) formularz ma już liczby z gry. Zapis robi z nich wpis w `items.json`, a „Usuń” wraca do gry.

| pole | znaczenie |
| --- | --- |
| `damage`, `damageType` | obrażenia i ich rodzaj: `Edge`, `Blunt`, `Point`, `Fire`, `Magic` |
| `protection` | ochrona: `edge`, `blunt`, `point`, `fire`, `magic` |
| `requires` | kto może założyć, np. `{ "Strength": 40 }`; krąg runy to `MagicLevel` |
| `mana` | koszt czaru z runy |

Gra liczy trafienie u klienta na swoich liczbach. Serwer liczy je tym samym wzorem na naszych i dodaje różnicę (`Items/Gear/Blow.cs`), więc
zmiana działa też u NPC i nikt nie musi się rozłączać. Przedmiot bez zmian nie przechodzi przez poprawkę. Wymagania i koszt czaru pilnuje klient
(`player/items/gear.nut`). Liczby z gry stoją w `khorinis.json` → `Items` → `Gear`; odświeża je `dotnet run -- items <Gothic II>` w testach.

Czary bez stałych obrażeń (ładowane, kontrolne) nie mają pola `damage` z gry. Wpisana tam liczba dodaje się do tego, co zadała gra.
Premie ozdób do siły, zdrowia i many dalej daje gra i tu się ich nie ustawia.

## Efekty

Każdy może mieć `chance` od 0 do 1.

| `type` | pola | działanie |
|---|---|---|
| `health`, `mana` | `amount`, `percent` | od razu; ujemne odbiera, ale nie zabija |
| `stamina` | `amount`, `percent` | oddaje albo zabiera kondycję, opis: [kondycja.md](kondycja.md) |
| `raise` | `attribute`, `amount` | stały wzrost cechy, zapisywany w bazie |
| `bonus` | `bonus`, `seconds` | czasowy bonus z sekcji `bonuses` |
| `cure` | `bonus` | kończy ten bonus; bez pola: wszystkie szkodliwe |
| `give` | `item`, `amount` | daje inny przedmiot |
| `recipe` | `recipes` | uczy przepisów, opis: [crafting.md](crafting.md) |
| `message` | `text` | napis tylko dla gracza |
| `visual` | `effect`, `seconds` | instancja VisualFX z gry, widzą ją wszyscy |
| `sound` | `sound` | dźwięk przy postaci |

Nowy rodzaj efektu: klasa w `Items/Effects/` z metodą `Apply` i wpis `[JsonDerivedType]` przy `ItemEffect`.

## Bonusy

| pole | znaczenie |
|---|---|
| `name`, `seconds` | napis na ekranie i czas |
| `icon` | znaczek bonusu, który nie jest od przedmiotu (np. z rozmowy; od przedmiotu widać jego model): `Speed`, `Food`, `Drink`, `Herb`, `Poison`, `Music`, `Health`, `Mana`, `Strength`, `Dexterity`, `Weapon`, `Bow`, `Magic`, `Shield`, `Spark`; bez pola gra dobiera go do działania |
| `attributes` | zmiany cech: `MaxHealth`, `MaxMana`, `Strength`, `Dexterity`, `OneHanded`, `TwoHanded`, `Bow`, `Crossbow`, `MagicLevel` |
| `healthPerSecond`, `manaPerSecond` | ujemne: trucizna, zostawia 1 punkt zdrowia |
| `staminaPerSecond` | kondycja na sekundę, działa też podczas pracy |
| `damageDealt`, `damageTaken` | zmiana obrażeń w procentach |
| `overlay` | nakładka animacji; musi być w `mds.xml` serwera |
| `visual` | efekt wizualny przez cały czas |
| `harmful` | czerwona nazwa, usuwa go `cure` |
| `stacking`, `maxStacks` | `Refresh`: czas od nowa, `Extend`: czas się dodaje, `Stack`: siła rośnie do `maxStacks` |

Bonus znika po czasie, po utracie przytomności i po wyjściu z gry.

## Animacje

`hand` to ręka, w której widać przedmiot (`None`, `Left`, `Right`). `start`, `loop` i `end` to kroki: `ani` z `HumanS.mds` i czas `ms`.
Krok bez `ani` zostawia poprzednią animację.

## Jak to działa

1. Klient wysyła prośbę. Serwer sprawdza, czy gracz ma przedmiot, czy ma schowaną broń, wymagania i czas odnowienia.
2. Serwer odtwarza animację krok po kroku.
3. Po ostatnim kroku zabiera sztukę i uruchamia efekty.

Cios, wyjęcie broni, utrata przytomności albo odejście dalej niż 1,2 m przerywa użycie. Przedmiot wtedy zostaje.

W grze: „Użyj” w ekwipunku albo klawisze szybkich mikstur z ustawień Gothica. Te klawisze wybierają najsłabszą miksturę, która uzupełni brak,
a gdy żadna nie wystarcza, najsilniejszą. Bonusy widać w prawym dolnym rogu, z modelem przedmiotu, odliczaniem i działaniami (serce: zdrowie, kropla: mana, ramię: siła, piórko: zręczność,
miecz: zadawane obrażenia, tarcza: otrzymywane). Niekorzystne są czerwone.

## Komendy

| komenda | działanie |
|---|---|
| `/przedmiot <instancja> [ile]` | daje przedmiot do testów |
| `/items` | ile jest przedmiotów i bonusów |
| `/items map [folder Gothica]` | czyta efekty z plików gry od nowa |

Efekty, które w skrypcie gry zależą od warunku (np. co 25. jabłko daje siłę), są pomijane.

## Kod

`Items/` to definicje i zasady bez zależności od serwera, `Gamemode/Items/` użycie, bonusy i cechy,
`WorldData/Scripts/GothicItemReader.cs` odczyt z gry, `server/gothic-roleplay/client/player/items` klient.
Testy: `tests/GothicRoleplay.Checks` i `tests/native-ui/tests/items.nut`.
