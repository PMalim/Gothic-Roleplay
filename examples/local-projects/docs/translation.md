# Tłumaczenie tekstów

Kod, komentarze i nazwy są po angielsku. Teksty widoczne dla ludzi stoją w kodzie po angielsku, a polska wersja jest w jednym pliku:
`server/gothic-roleplay/lang/pl.json`. Kluczem jest angielski tekst. Bez wpisu widać tekst angielski.

| część pliku | gdzie działa | jak napisać tekst |
|---|---|---|
| `client` | interfejs w grze (`.nut`) | `tr("Close")` |
| `server` | komunikaty i komendy z C# | `Tr("Done")`, `Tr($"You get: {name}")` |
| `panel` | panel WWW i edytor drzew | `tr("Save")`, w szablonie: znacznik `tr` przed tekstem; teksty z HTML tłumaczą się same |

Wartości w tekście to w pliku `{0}`, `{1}` i tak dalej: `"You get: {0}": "Dostajesz: {0}"`. W tłumaczeniu mogą stać w innej kolejności.

## Nowy tekst

1. Napisz go w kodzie po angielsku w `tr` albo `Tr`.
2. Dopisz tłumaczenie w `pl.json` w odpowiedniej części.
3. Wdróż. Skrypt `scripts/build-lang.ps1` (uruchamia go wdrożenie) robi z części `client` plik `lang/lang.g.nut`, którego nie edytuj.

## Inny język

Skopiuj `pl.json` np. na `de.json` i przetłumacz wartości. Nazwa pliku jest podana w `Gamemode/Language.cs`, w `GothicRoleplay.csproj` i w `scripts/deploy-gothic-roleplay.ps1`,
a `build-lang.ps1` przyjmuje `-Language`.

## Czego tu nie ma

- Treść świata (dialogi, misje, nazwy przedmiotów i farm) jest w bazie i edytuje się ją w panelu.
- Dziennik serwera i błędy dla programisty są po angielsku.
- `WorldData/Scripts/GameWords.cs`: słowa, po których czyta się opisy z polskich plików gry.
