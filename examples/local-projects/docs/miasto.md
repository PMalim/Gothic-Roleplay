# Miasto, straż, złodzieje i wydarzenia

Ustawienia są w `behaviors/life.json`, w panelu: „Codzienność”. Rozmowy i misje są w `dialogues.json` i `missions.json`.

## W grze

| co | gdzie i jak |
|---|---|
| **Brama** | strażnik zawraca obcych przy bramie głównej i targowej. Wchodzi: straż, paladyni, magowie i nowicjusze, reputacja 15 w mieście, strój farmera, przepustka za 100 złota, pismo Xardasa albo paczka Baltrama. Wyjście jest wolne. Gdy strażnicy nie żyją, brama stoi otworem |
| **Straż** | Andre: szczury w kanałach → sakiewka Jory → gobliny przy trakcie → zbroja, miecz i służba. Trzy obchody, żołd u Andre, cięższa zbroja po 5 + 5 + 3 obchodach |
| **Władza strażnika** | Ctrl na graczu → „Straż: grzywna, areszt” (widać tylko na służbie): w mieście grzywna do 100 złota raz na 10 minut, a od 50 złota grzywien areszt |
| **Mistrzowie** | Harad (węgiel), Bosper (wilcze skóry), Constantino (zioła). Jeden mistrz naraz. Zlecenia się powtarzają, a lepsze przepisy kosztują punkty nauki i złoto |
| **Złodzieje** | Nagur w tawernie → Cassia w kanałach (srebrny puchar i talerz) → gildia. Jesper uczy kieszeni, Ramirez zręczności i wytrychów. Nagur skupuje towar od 18:00 do 6:00, o połowę drożej |
| **Kieszenie** | w rozmowie, po nauce u Jespera: linia mówi, jak duża jest szansa. Porażka to grzywna. Ta sama kieszeń po 12 godzinach |
| **Zamki** | Ctrl przy skrzyni, w lewo albo w prawo. Pomyłka cofa wszystko i może złamać wytrych. Kto usłyszy, ten atakuje z całą gildią: [skrzynie.md](skrzynie.md) |
| **Legowiska** | 7 skrzyń, których pilnują stwory: otworzą się dopiero, gdy żadne nie żyje |
| **List gończy** | na każdej tablicy, także w mieście. Nagroda czeka przy tablicy, ponownie po kilkunastu godzinach. Bractwo w pobliżu dzieli zdobycz |
| **Handel** | Ctrl na graczu → „Handel”, druga osoba musi się zgodzić: [handel.md](handel.md) |
| **Stragany** | trzy na targu, 25 złota za dobę. Sprzedają także pod nieobecność właściciela |
| **Domy** | chata w porcie (900 złota, od 2 poziomu) i izba w kanałach (450). Łóżko, skrzynia, podatek co 14 dni |
| **Zimno i sen** | noc na dworze, a deszcz podwójnie, wychładza. Ogień albo dach pomaga. Po 3 godzinach bez łóżka siły wracają wolniej |
| **Deszcz** | mniej więcej co trzeci dzień. Pola rosną wtedy szybciej |
| **Wydarzenia** | jarmark (ceny −20%), wielkie łowy i turniej na wzgórzu pod miastem, zapisy na tablicy |

## Komendy administratora

`/event EVENT_FAIR`, `/event end`, `/weather rain`, `/weather dry`.

## life.json

| część | co opisuje |
|---|---|
| `gates` | strażnicy, środek przejścia, `angle` prowadzi do środka, `back` to miejsce odesłania, `open` to te same warunki co w dialogach |
| `patrols` | posterunki po kolei i zapłata. Zaczyna je akcja dialogu `patrol`, warunek `onPatrol` |
| `wanted` | nagroda za stwory z `packs` |
| `pockets` | klucz to postać. Warunek dialogu `pocket` (szansa w procentach) i akcja `pickpocket` |
| `houses` | cena, podatek, łóżko. Drzwi i skrzynia to `spots` rodzaju `House` i `HouseChest` |
| `events` | `Fair`, `Hunt`, `Tournament` |
| `spots` | nowe rodzaje: `Treasure` (z `treasure`: zapadki, właściciel, `pack`, łup), `Stall`, `House`, `HouseChest` |
| `rules` | `service`, `theft`, `stalls`, `cold`, `sleep`, `weather` |

Domy, stragany i ceny są w bazie, w tabelach `lease` i `good_price` (migracja 019).

## Kod

Reguły bez serwera: `Life/City`, `Life/Theft`, `Life/Property`, `Life/Events`, `Life/Rules/WeatherRules.cs`.
Serwer: `Gamemode/Life` (`Gates`, `Patrols`, `GuardService`, `Pockets`, `Stores`, `WantedList`, `Houses`, `Stalls`, `Meetings`, `Events`, `Tournaments`, `Body`) i `Gamemode/World/Weather.cs`.
Skrzynie ze świata przejmuje `client/player/life/chests`.
Testy: `Life/CityChecks.cs` i `Life/CityStoryChecks.cs`. Domy i ceny w bazie sprawdza `LifeStoreChecks.cs`, tylko z `GOTHIC_ROLEPLAY_TEST_DB`.
