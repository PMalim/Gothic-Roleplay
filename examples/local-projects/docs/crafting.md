# Rzemiosło: przepisy i stanowiska

> Najwygodniej zmieniać to w panelu ([panel.md](panel.md)). Źródłem jest baza; plik JSON poniżej to treść początkowa i nie nadpisze wpisu zmienionego w panelu.

1. Gracz zdobywa przepis. To zwykły przedmiot: można go kupić, wyrzucić, dać innemu.
2. Używa go w ekwipunku. Postać czyta, przepis znika, a gracz zna go na zawsze (baza, tabela `player_recipe`).
   Przepisu, który już zna, nie da się użyć, więc się nie zmarnuje.
3. Podchodzi do stanowiska (kowadło, stół alchemiczny, kocioł) i używa go jak w Gothicu. Otwiera się okno ze znanymi przepisami.
4. Wybiera przepis i liczbę sztuk. Postać pracuje, a składniki znikają dopiero, gdy sztuka jest gotowa.

Podejście, narzędzie w ręce i ruchy pracy (MDS) robi sama gra, tak jak u NPC. Okno otwiera się, gdy postać zaczyna pracować, i postać pracuje dalej, dopóki jest otwarte.
„Wróć” albo Esc odkłada narzędzie. Własne okna gry (kucie, warzenie) są wyciszone. Przy ognisku z `life.json` nie ma obiektu gry, więc ruchy nadal gra serwer (pola `animation` i `tool`).

Odejście, cios, wyjęcie broni albo ponowne użycie stanowiska przerywa pracę. Gotowe sztuki zostają, a składniki na niegotową nie przepadają.

Praca męczy: sztuka kosztuje czas przepisu × `workPerSecond` kondycji. Gdy jej zabraknie, praca się kończy. Opis: [kondycja.md](kondycja.md).

## Plik `behaviors/crafting.json`

Zapis pliku działa bez restartu. Ma te same sekcje co [items.json](items.md) oraz dwie własne: `stations` i `recipes`.

Nowy przepis to dwa wpisy: co powstaje i przedmiot, który tego uczy.

```json
"recipes": {
  "sword": {
    "name": "Miecz", "station": "STATION_ANVIL", "item": "ITMW_1H_COMMON_01", "seconds": 14,
    "needs": { "ITMISWORDRAWHOT": 3, "ITMI_PITCH": 1 },
    "requires": { "Strength": 20 }
  }
},
"items": {
  "ITWR_ADDON_PIRATES_01": {
    "name": "Plan: Miecz", "animation": "read",
    "effects": [{ "type": "recipe", "recipes": ["sword"] }]
  }
}
```

| pole przepisu | znaczenie |
|---|---|
| `name` | nazwa w oknie |
| `station` | klucz z sekcji `stations` |
| `item`, `amount` | co powstaje i ile sztuk naraz |
| `needs` | zużywane przedmioty, najwyżej 5 rodzajów mieści się w oknie |
| `seconds` | czas jednej sztuki |
| `requires` | najmniejsze wartości cech |

| pole stanowiska | znaczenie |
|---|---|
| `name` | tytuł okna |
| `schemes` | początki nazw modeli: `BSANVIL_OC.MDS` to `BSANVIL` |
| `animation` | animacja pracy z sekcji `animations` |
| `tool` | przedmiot widoczny w ręce (gracz nie musi go mieć) |

Klucza przepisu nie zmieniaj po publikacji: pod nim baza pamięta, kto go zna.

### Przedmiot przepisu

Instancja musi istnieć w grze, dlatego przepisy używają listów z oryginału, a `name` nadaje im naszą nazwę w ekwipunku, na karcie i w handlu.
Leżący na ziemi przedmiot pokazuje jeszcze nazwę z gry. Własne instancje wymagają zmiany `GOTHIC.DAT` u graczy.

### Gdzie kupić

Na targowiskach ([targowiska.md](targowiska.md)), np. przepisy kowalskie u Harada i Benneta.

## Stanowiska w świecie

`gothic-stations.json` to pozycje obiektów z `NEWWORLD.ZEN`. Tworzy go `/khorinis map`. Serwer pozwala pracować najdalej 4 m od stanowiska.
Modele do wykorzystania: `BSANVIL`, `BSFIRE`, `BSSHARP`, `BSCOOL`, `LAB`, `HERB`, `STOVE`, `PAN`, `BARBQ`, `CAULDRON`, `BAUMSAEGE`, `RMAKER`, `BOOK`, `ORE`,
`REPAIR`, `SMOKE`, `INNOS`. Stanowisko, którego nie ma w `stations`, działa tak jak w grze.

## Komendy do testów

| komenda | działanie |
|---|---|
| `/recipes` | przepisy, które znasz |
| `/recipes learn <id>`, `/recipes learn *` | uczy jednego albo wszystkich |
| `/recipes forget` | czyści znane przepisy |

## Kod

`Items/Crafting/` to definicje, `Gamemode/Items/` (`CraftOrders.cs`, `CraftingStations.cs`, `Recipes.cs`) przebieg na serwerze, `server/gothic-roleplay/client/player/crafting` klient:
`stations.nut` rozpoznaje stanowiska, `working.nut` pilnuje pracy przy nich, `window` to okno i pasek postępu.
Testy: `tests/GothicRoleplay.Checks` i `tests/native-ui/tests/crafting.nut`.
