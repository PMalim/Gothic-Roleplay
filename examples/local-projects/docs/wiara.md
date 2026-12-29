# Wiara i kapliczki

Gracz może wyznawać jednego z trzech bogów: Innosa, Adanosa albo Beliara. Klęka przy kapliczce tak jak w Gothicu, a wtedy otwiera się okno w barwach boga.

| bóg | gdzie | po modlitwie (15 min) | dary przy wierze 10 / 35 / 65 / 100 |
|---|---|---|---|
| Innos | 14 kapliczek świata | życie +0,5/s, obrażenia otrzymywane −5% | życie +20 / obrażenia +5% / otrzymywane −8% / siła +5 i życie +0,3/s |
| Adanos | świątynia Vatrasa (lewy Ctrl) | życie, mana i kondycja +0,2/s | kondycja +0,1/s / życie i mana +10 / życie i mana +0,2/s / zręczność +5, otrzymywane −5%, kondycja +0,1/s |
| Beliar | 2 posągi świata | mana +0,4/s, obrażenia +5% | mana +20 / siła +5 / obrażenia +8% / obrażenia +5% i mana +0,4/s |

- Modlitwa kosztuje 25 kondycji i trwa 10 s. Odejście, cios albo zamknięcie okna ją przerywa, a kondycja przepada.
- Jedna modlitwa daje 4 punkty wiary, ale tylko 5 pierwszych w ciągu dnia (prawdziwego). Następne dają samo błogosławieństwo.
- Zmiana albo porzucenie boga kasuje całą wiarę i dary. Okno pyta o to drugi raz.
- Dary działają stale i nie znikają po śmierci. Nie mają ikon na ekranie, widać je w oknie kapliczki. Wiarę pokazuje też karta postaci, zakładka „Życie”.

## Zmiana liczb i miejsc

- `life.json` → `rules.faith`: koszt, czas, przyrost i limit. `gods`: teksty, posągi (`statues` = nazwy modeli), dary i błogosławieństwo.
- Dary i błogosławieństwa to bonusy z `items.json` (`BONUS_INNOS_…`). W darach pole `seconds` się nie liczy.
- Nowa kapliczka bez posągu: `spots`, `"kind": "Shrine"` i `"god"`. Pole `model` może postawić model z gry.
- W panelu: „Codzienne życie → Bogowie”, „Miejsca do użycia” i „Zasady → Wiara”.

## Kod

`Life/Faith`, `Life/Player/PlayerLife.Faith.cs` (zapis w pamięci postaci: `life:faith/<bóg>` = wiara + 1, `life:prayers`), `Gamemode/Life/Faith/Faith.cs`, wiadomości 74–76. Dary: `BonusSet.Lasting`.
Klient: `player/faith` (`look.nut` = barwy, `statue.nut` = posągi, `view.nut` = okno). Znaki bogów: `tools/ui-textures/gods.js`. Testy: `FaithChecks.cs`, `tests/native-ui/tests/shrine.nut`.
