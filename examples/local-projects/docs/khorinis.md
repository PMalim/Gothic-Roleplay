# Khorinis: grupy, trwała śmierć, rozmowa i handel

## Mapowanie wyspy

`/khorinis map` czyta pliki zainstalowanego Gothica (skrypty `GOTHIC.DAT` i świat `NEWWORLD.ZEN`) i zapisuje `behaviors/khorinis.json`: ludzi, ich grupy, plan dnia z pozycjami i krokami (rutyny z gry zamienia na nie `WorldData/Mapping/GameWork.cs`), wygląd, statystyki, towary i ceny przedmiotów. Plik trafia na serwer i do źródeł projektu, a serwer sam wczytuje zmianę. Bierze się stan z pierwszego rozdziału gry.

| Komenda | Co robi |
| --- | --- |
| `/khorinis` | lista grup: ilu ludzi, ilu zabitych, stosunek do ciebie |
| `/khorinis map [folder Gothica]` | wczytuje wyspę od nowa; bez folderu sprawdza `GOTHIC_DIRECTORY` i typowe miejsca |
| `/khorinis go <grupa>` | przenosi do grupy, np. `FAC_AKIL`, `FAC_ONAR`, `FAC_KHORINIS` |
| `/revive <imię, grupa albo *>` | przywraca zabitych na stałe |
| `/forgive` | kończy zemstę i zeruje złe stosunki |

Bez serwera, z folderu `examples/local-projects`:

```
dotnet run --project tests/GothicRoleplay.Checks -- map "<folder Gothica>" runtime/gothic-roleplay-server/data.xml examples/GothicRoleplay/behaviors
```

`khorinis.json` powstaje z komendy, więc ręczne zmiany znikną przy następnym mapowaniu. O tym, kto należy do której grupy, decyduje `behaviors/groups.json` (pierwsza pasująca reguła). Grupy, ich frakcje i wzajemne stosunki są w `settings.json` (`communities`, `factions`).

Hilda, Vino i Maleth mają w `resident-edits.json` własne zachowania i rutyny, które zostają po każdym mapowaniu ([zachowania.md](zachowania.md)).

## Trwała śmierć i zemsta

Gdy gracz zabije człowieka z grupy, ten już nie wraca (tabela `npc_death`), a grupa zaprzysięga zemstę (`player_vendetta`): nikt z niej nie rozmawia z graczem, a gdy ten wyciągnie broń, wszyscy atakują od razu, bez ostrzeżenia. Zemsta trwa po restarcie, do `/forgive`. Dotyczy tylko tej grupy. NPC zabity przez innego NPC albo zwierzę odradza się jak dawniej. Wyłącznik: `permanentDeath` w `settings.json`.

## Tereny

Gracz, który wejdzie na teren farmy, miasta albo obozu, widzi na środku ekranu dużą nazwę miejsca, jego rodzaj i swoją relację z tą grupą. Przy wrogiej relacji jest też rada, żeby nie wyciągać broni. Ten sam napis wraca najwcześniej po minucie, chyba że zmieniła się relacja.

Teren to koła w `settings.json` → `communities` → `territory` (`x`, `z`, `radius`, opcjonalnie `minY` i `maxY`, w cm). W panelu: „Zasady świata”, „Farmy i miasta”. Serwer: `Gamemode/Players/TerritoryWatch.cs`, klient: `player/territory/`. Gdy grupa ma granicę narysowaną na stronie „Tereny” ([tereny.md](tereny.md)), koła nie są już używane.

## Rozmowa

Lewy Ctrl przy NPC (bez broni w ręce) otwiera rozmowę: napis z kwestią u góry, lista pytań na dole. Strzałki i Enter, mysz albo cyfry wybierają, spacja pomija kwestię, Esc albo KONIEC kończy. NPC wrogi, śpiący albo zajęty walką nie rozmawia.

Dialogi z wymaganiami i akcjami oraz własne postacie: [dialogi-i-npc.md](dialogi-i-npc.md).

## Handel

Towar należy do targowisk, a nie do postaci. Kwestia „Pokaż mi swoje towary” u kupca otwiera jego targowisko, opis: [targowiska.md](targowiska.md).
Klik wybiera, podwójny klik kupuje albo sprzedaje sztukę. Ceny, złoto i stan towaru liczy serwer.

## Kod

`WorldData/` mapowanie, `Dialogues/` i `Trading/` zasady bez sieci, `Gamemode/Commands/`, `Gamemode/World/Graves.cs`, `Gamemode/Dialogue/` łączą je z graczami. Klient: `server/gothic-roleplay/client/dialogue/` (`talk/` rozmowa, `trade/` handel), testy `tests/native-ui/tests/dialogue.nut`. NPC daleko od graczy (`farRadius`) myślą rzadziej (`farSlowdown`).

`skip` w `groups.json` wymienia postacie, których mapowanie nie tworzy. Są tam `MIL_302_TORWACHE` i `MIL_303_TORWACHE`: ich punktów przy koszarach nie ma w świecie gry,
więc stali w przejściu bramy. `TA_Stand_WP` stawia postać dokładnie w punkcie z rutyny, inne `TA_Stand_*` szukają wolnego miejsca obok.

## Poprawki mieszkańców

`resident-edits.json` nakłada zmiany na mieszkańców z `khorinis.json` (klucz postaci i tylko zmienione pola), więc przetrwają `/khorinis map`.
Zapisuje go panel WWW ([panel.md](panel.md)).
