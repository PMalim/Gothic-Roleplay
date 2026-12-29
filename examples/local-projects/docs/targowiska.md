# Targowiska

> Najwygodniej zmieniać to w panelu, widok **Targowiska** ([panel.md](panel.md)). Źródłem jest baza; plik JSON poniżej to treść początkowa i nie nadpisze wpisu zmienionego w panelu.

Postacie niczego same nie sprzedają. Towar należy do targowiska, np. „Targowisko Hildy”, a gracz trafia na nie przez dialog z akcją „Otwórz targowisko”.
Jedno targowisko może otwierać kilka postaci (mają wtedy wspólny towar), a jedna postać może w różnych dialogach otwierać różne targowiska.

## Plik `behaviors/markets.json`

```json
"hilda": {
  "name": "Targowisko Hildy",
  "restockMinutes": 60,
  "items": {
    "ITFO_CHEESE": { "amount": 5, "minutes": 30 },
    "ITFO_MILK": { "amount": 4 }
  }
}
```

| pole | znaczenie |
|---|---|
| `name` | nagłówek okna handlu |
| `restockMinutes` | po tylu prawdziwych minutach wraca towar, który nie ma własnego czasu |
| `buys` | `false`: niczego nie skupuje od graczy |
| `items` | przedmiot → `amount` (ile sztuk na start) i `minutes` (własny czas uzupełniania) |

## Uzupełnianie

- Leży 5 serów, ktoś kupuje 3. Czas liczy się od pierwszego zakupu i po 30 minutach znowu leży 5. Kolejne zakupy w tym czasie go nie przedłużają.
- Każdy przedmiot ma własny zegar.
- Rzecz sprzedana przez gracza leży na targowisku i można ją odkupić, dopóki nie minie jej czas.
- Zmiana w panelu działa od razu. Przedmiot, który ktoś właśnie wykupił, dostaje nową liczbę dopiero po swoim czasie.
- Stan targowisk nie jest zapisywany: po restarcie serwera wszystko jest pełne.

Panel pokazuje przy towarze, ile sztuk leży teraz i za ile minut będzie pełno (stan z chwili otwarcia karty).

## Dialog

```json
"DIA_MARKET_HILDA": {
  "who": ["bau_951_hilda"],
  "player": "Pokaż mi swoje towary.",
  "when": { "score": 15 },
  "do": { "market": "MARKET_HILDA" }
}
```

To, kto i kiedy może kupować, mówią wymagania dialogu, np. wynik relacji, ukończona misja albo pora dnia. Bez wymagań kupuje każdy.
Kupcy z gry handlują od wyniku relacji 15, a farma Lobarta także po zebraniu rzepy. Obcym odpowiadają dialogi `DIA_WARES_STRANGER` i `DIA_WARES_DISLIKE`.
Targowisko, którego nikt nie otwiera, wypisuje log jako ostrzeżenie. Targowiska użytego w dialogu nie da się usunąć.

## Ceny

Cena wynika z wartości przedmiotu w grze i mnożników z `settings.json` → `trade` (w panelu Targowiska → Ceny). Przyjaciele mają lepsze ceny.
Rzeczy bez wartości, np. kluczy, targowisko nie przyjmie. Serwer nie wie, ile strzał gracz wystrzelił, ile wytrychów złamał i ile mięsa usmażył,
dlatego targowiska tego nie skupują (`trade.neverBuys`). Złoto targowiska jest nieograniczone.

## Kod

`Trading/` zasady i stan bez sieci, `Gamemode/Dialogue/Trade.cs` handel z graczem, `Panel/Web/js/markets/` i `views/markets.js` panel, `Storage/Upgrades/OldTrade.cs` usuwa z bazy dawny handel postaci.
Testy: `tests/GothicRoleplay.Checks/Life/MarketChecks.cs`.

Ceny zależą też od gleby pola, zapasu na półce i napadów (`field`, `community`), opis: [zycie.md](zycie.md).
