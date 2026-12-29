# Misje

> Najwygodniej zmieniać to w panelu ([panel.md](panel.md)). Źródłem jest baza; plik JSON poniżej to treść początkowa i nie nadpisze wpisu zmienionego w panelu.

Misje zlecają NPC w zwykłej rozmowie (lewy Ctrl). Ukończenie podnosi sympatię NPC i reputację na farmie. Od ukończonej misji mogą też zależeć dialogi, np. ten, który otwiera targowisko.

| misja | co robi gracz | nagroda |
|---|---|---|
| Rzepa z pola Lobarta | zbiera 20 rzep z pola i oddaje Lobartowi | 30 złota, sympatia, reputacja, targowiska na farmie Lobarta |
| Maść Mirki (zielarka obok pola) | zbiera 3 rośliny lecznicze i odbiera garnek od Hildy | 25 złota, esencja lecznicza, sympatia, reputacja, nauka przepisu |
| Obiad u Hildy (po pierwszej) | zanosi Hildzie 5 rzep od Lobarta | 10 złota, 2 gulasze, sympatia, reputacja |
| Wino w krzaku (Vino) | znajduje butelkę w krzakach na zachód od pastwiska Maletha, pilnuje jej skolopendromorf | 25 złota, gorzałka, sympatia, reputacja |
| Ciepła kolacja pasterza (Maleth) | piecze 3 kawałki mięsa nad ogniskiem przy młynie; mięso i przepis dostaje od Maletha | 20 złota, 2 mleka, sympatia, reputacja |
| Pierścień Hildy | szuka pierścienia pod krzakami przy ścieżce na zachód od stodoły | 40 złota, 2 gulasze, sympatia, reputacja |
| Zgubione grabie (Lobart, po rzepie) | wypytuje parobka i przynosi 3 pary grabi z brzegów pól | 45 złota, sympatia, reputacja |
| Nieproszeni goście (Akil) | dogaduje się z najemnikiem Engardem: 50 złota, 3 piwa, siła 50 albo reputacja 15 u Onara | 40 złota, 2 sery, sympatia, reputacja |
| Pusta spiżarnia (Kati) | zbiera 5 ciemnych grzybów na zachód od pola Egilla | 15 złota, 2 gulasze, sympatia, reputacja |
| Zwaśnieni bracia (Ehnim) | godzi go z Egillem: butelką gorzałki albo słowem Kati (gdy jej misja jest ukończona) | 20 złota, wino, sympatia, reputacja |
| Dług w gospodzie (Randolph) | płaci za niego 30 złota Orlanowi | 55 złota, sympatia, reputacja |
| Dostawa dla Baltrama (Akil, po najemnikach) | zanosi paczkę na targ w Khorinis | 80 złota, sympatia, reputacja |

Dziennik otwiera L albo Esc → Dziennik misji. Tam też można misję porzucić (sympatia -5, `relations.abandonMission` w `settings.json`).

Misja powtarzana po pierwszym ukończeniu liczy się jako ukończona dla innych misji i dialogów, także gdy gracz robi ją znowu.

Do testów: `/missions` wypisuje misje, `/missions reset` zaczyna misje i dialogi od nowa.

## Nowa misja

Misja to tylko cel i nagroda. Daje ją i odbiera dialog ([dialogi-i-npc.md](dialogi-i-npc.md)):

1. Panel → Misje → Nowa misja: tytuł, co trzeba zrobić, nagroda. Zapisz.
2. Na dole, w „Kto ją daje i odbiera”, kliknij „Dialog, który ją daje”, wybierz postać i zapisz. Ma już akcję `startMission`.
3. To samo z „Dialog, który ją kończy” (`finishMission`).

Kto może ją dostać, ustalasz w wymaganiach dialogu, np. nastawienie albo inna ukończona misja. Misji, której nikt nie daje albo nie odbiera, dotyczy ostrzeżenie w logu.

| pole w `missions.json` | znaczenie |
|---|---|
| `title`, `journal`, `journalDone` | tytuł i teksty dziennika |
| `needs` | przedmioty do oddania |
| `kills` | kogo pokonać: `[{ "target": "hunters", "name": "Łowcy", "count": 3 }]`. `target` to klucz postaci, zawód albo frakcja |
| `crafts` | co zrobić przy stanowisku: `[{ "recipe": "RECIPE_ROASTED_MEAT", "name": "Upieczone nad ogniskiem", "count": 3 }]`. Liczą się tylko sztuki zrobione w trakcie misji |
| `finds` | rzeczy schowane w świecie tylko dla gracza z tą misją, opis niżej |
| `tasks` | dialogi do odbycia w trakcie misji i ich opis: `{ "DIA_HILDA_POT": "Garnek od Hildy" }` |
| `field` | pole, na którym rośnie to, co trzeba zebrać; sama wskazówka, pole rośnie też bez misji |
| `reward` | `gold`, `items`, `affinity`, `reputation`, `trade` (lista społeczności) |
| `repeat` | `{ "times": 5, "minutes": 1440 }`: ile razy i co ile prawdziwych minut; `{}` bez ograniczeń, bez pola: raz |

## Schowane rzeczy

`finds` to rzeczy, które widzi i może podnieść (lewy Ctrl) tylko gracz z tą misją. Inni nie widzą w tym miejscu nic.

```json
"needs": { "ITFO_WINE": 1 },
"finds": [
  { "item": "ITFO_WINE", "model": "ITFO_WINE.3DS", "x": 10425, "y": 1597, "z": -19300, "reach": 160,
    "guard": { "who": "npc:skolo", "x": 10600, "y": 1635, "z": -19130 } }
]
```

- Przedmiot musi być też w `needs`, tyle razy, ile razy jest schowany. Taki sam kupiony gdzie indziej nie wystarczy, trzeba znaleźć ten schowany.
- Kto go zgubi albo wypije po znalezieniu, musi przynieść inny. Schowany nie pojawi się drugi raz, także po porzuceniu i ponownym wzięciu misji.
- `guard` pojawia się, gdy gracz z misją podejdzie na 50 m, i znika, gdy odejdzie na 80 m. Każdy gracz ma własnego strażnika, a zabity już nie wraca.
  Strażnika widzą też inni, bo walka musi wyglądać tak samo dla wszystkich.

## Ognisko

Ogniska z gry nie da się użyć, więc miejsce wskazuje `life.json` → `spots`: `"kind": "Station"` i `"station"` z `crafting.json`. Model nie jest potrzebny, gdy ognisko już stoi w świecie.

## Pola

Pole (`fields` w tym samym pliku, w panelu „Misje → Pola do zbierania”) to miejsca, w których przedmioty rosną same. Jest wspólne: wszyscy widzą to samo i zebrać może każdy, z misją albo bez.

| pole | znaczenie |
|---|---|
| `item`, `points` | co rośnie i gdzie |
| `respawnSeconds` | po tylu sekundach zebrana sztuka odrasta |
| `workers` | kto uprawia pole: klucze postaci, zawody albo frakcje. Puste: rośnie samo |
| `workRadius` | tak daleko (cm) od punktu pola może być miejsce pracy |

Przy podanych `workers` czas odrastania płynie tylko wtedy, gdy ktoś z nich żyje, nie walczy, ma w rutynie miejsce na tym polu i już tam jest.
Noc, przerwa i śmierć pracownika zatrzymują wzrost, a to, co już wyrosło, zostaje. Postać zabita przez gracza nie wraca, więc zabicie ostatniego
pracownika zatrzymuje pole na stałe, aż administrator go wskrzesi albo doda innego. Rzepy Lobarta uprawia Vino, zioła Mirki ona sama.

Panel pokazuje, ile wyrosło i kto teraz pracuje. Gdy żaden pracownik nie ma miejsca na polu, ostrzega o tym log. Zapis w panelu nie odnawia zebranych sztuk, restart serwera tak.
Zebranie sztuki męczy, opis: [kondycja.md](kondycja.md). Pole może mieć też pracę przy glebie (`work`), opis: [prace.md](prace.md).

Punkty przedmiotu z oryginalnego świata:

```
dotnet run --project tests/GothicRoleplay.Checks -- find "<folder Gothica>" ITPL_BEET
```

## Handel i rozmowy

- Żeby misja otwierała handel, daj dialogowi z akcją `market` wymaganie `missionDone` ([targowiska.md](targowiska.md)).
- Wymaganie `missionDone` pokazuje dialog tylko temu, kto ukończył misję.

## NPC jako PC_HERO

Każdy człowiek powstaje jako `PC_HERO`, więc Gothic nie uruchamia dialogów z gry. Wygląd bierze z `data.xml`, a chód i tuszę z `khorinis.json`.
Broń i zbroję zakłada serwer. Zwierzęta i potwory zachowują swoje instancje.

## Kod

`Missions/` zasady bez sieci, `Gamemode/Missions/` i `Gamemode/World/Fields.cs` łączą je z graczami. Stan jest w tabeli `player_mission`, a zabici i zadania w `player_memory`.
Klient: `server/gothic-roleplay/client/player/missions`, testy `tests/native-ui/tests/missions.nut`.
