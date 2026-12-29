# Życie wokół farmy Lobarta

Praca za złoto, poziomy, prawo, izba, bractwa, tablica, głód, napady, ceny, polowania i koń. Ustawienia są w `behaviors/life.json`, w panelu: „Codzienność”.
Miasto, straż, złodzieje, domy i wydarzenia: [miasto.md](miasto.md). Owce: [zwierzeta.md](zwierzeta.md).
Miejsc (pniak, tablica, skrzynia, stajnia) używa się lewym Ctrl, gdy na dole ekranu widać podpowiedź.

## W grze

| co | gdzie i jak |
|---|---|
| **Praca** | drewno pod lasem (piła), kamienie (kilof), stara kopalnia (kilof, dla siebie), zagroda (młot kowalski), pole (grabie). Narzędzia sprzedaje Lobart. Zapłata czeka u niego: „Przychodzę po zapłatę za robotę” |
| **Poziomy** | doświadczenie za pracę, misje, polowania, rzemiosło i napady. Poziom daje 10 punktów nauki i 10 zdrowia |
| **Nauczyciele** | Lobart (siła), Vino (broń jednoręczna), Maleth (łuk, oprawianie zwierzyny), Hilda (smażenie) |
| **Prawo** | kradzież z pola, pobicie i zabójstwo przy świadku to grzywna. Płaci się ją miejscowemu przywódcy (na farmie Lobarta: Lobart, w mieście: Andre), a reszta do niego odsyła. Można ją też odpracować albo odsiedzieć w koszarach. Gdy przywódca nie żyje, złoto przyjmie każdy z tej społeczności. Przywódcę wybiera się w panelu, w „Farmy i miasta” (`leader` w `settings.json`). Do tego czasu nikt tam z graczem nie handluje |
| **Izba** | Hilda wynajmuje kąt w stodole: 50 złota za 3 doby, łóżko i własna skrzynia |
| **Bractwo** | klawisz K. Od 2 poziomu, 300 złota. Rangi, wspólna skrzynia w stodole, część zdobytej reputacji dla wszystkich |
| **Tablica** | przy trakcie pod farmą: zlecenia graczy z odłożoną nagrodą i listy, także ze złotem |
| **Głód** | najedzony odpoczywa szybciej, głodny wolniej. Od głodu się nie umiera |
| **Choroby** | ciężka rana albo gorączka po surowym mięsie spowalniają odpoczynek. Leczy Mirka albo czas |
| **Napady** | najwyżej co 3 godziny, gdy ktoś jest na farmie. Przegrana: mniej towaru i drożej przez 2 godziny |
| **Ceny** | rosną, gdy półka pustoszeje, a jedzenie tanieje, gdy gleba Lobarta jest dobra |
| **Polowania** | wilki na południe od farmy i stary wilk nad kopalnią. Skóry i kły dostaje tylko ten, kto umie oprawiać |
| **Koń** | Maleth sprzedaje go zaprzyjaźnionym za 800 złota. Czeka w stajni, je rzepę i jabłka |

Zakładka „Życie” pod klawiszem B pokazuje jedzenie, choroby, zapłatę, grzywny, konia i bractwo.
Ryb nie ma, bo w pobliżu farmy nie ma wody, do której da się podejść. Łowisko można dodać w panelu jako pracę.

## Misje

Lobart: Dobra ziemia → Pismo do Andre. Maleth: Wilki pod lasem → Kto otwiera furtkę → (Lobart) Złodzieje owiec, obok Stary wilk.
Hilda: Mięso do garnka. Vino: Coś na rozgrzewkę. Mirka: Amulety od gorączki, po niej leczy za darmo.

## life.json

| część | co opisuje |
|---|---|
| `jobs` | praca: narzędzie, animacja, miejsca, koszt, zapłata, znaleziska, ile razy zanim miejsce się wyczerpie |
| `spots` | `Board`, `Chest` (z `room`), `GuildChest`, `Stable` (z `exit`). `model` stawia klient |
| `rooms` | izba: na ile godzin i które łóżko |
| `beasts`, `packs` | zdobycz (ciało albo jedna postać) i łowiska, stawiane też pod F4: [moby.md](moby.md) |
| `raids` | kto, kogo, jak często, nagroda i skutki przegranej |
| `rules` | liczby poziomów, prawa, głodu, chorób, koni, bractw i tablicy |

Pole ma `owner` i `work.pay`, targowisko `field` i `community`, nagroda misji `experience`.
Dialogi: wymagania `level`, `points`, `fine`, `wage`, `ill`, `rents`, `horse`; akcje `experience`, `points`, `payWage`, `payFine`, `jail`, `cure`, `rent`, `horse`.
Po odparciu napadu gracz ma fakt `raid:<id>`.

Komendy administratora: `/raid <id>`.

## Kod

`Life/` zasady bez serwera (`PlayerLife`, `CompanyBook`, `ChestBook`), `Gamemode/Life/` łączy je z graczami, `Gamemode/Life/Windows/` okna opisywane przez serwer.
Tabele: migracja 016 (skrzynie, ogłoszenia, listy, bractwa); reszta to fakty `life:` w pamięci gracza. Komunikaty 67–72. Klient: `player/life`, sprawdziany `LifeChecks.cs` i `tests/life.nut`.
