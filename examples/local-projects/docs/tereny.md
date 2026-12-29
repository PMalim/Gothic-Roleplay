# Tereny: granice farm, pola i najścia bestii

Strona **Tereny** w panelu WWW. Lewa kolumna to lista (farma, a pod nią jej pola), środek to mapa, prawa strona to wszystko o wybranym terenie.

## Rysowanie

1. **Narysuj nowy teren**, potem klikaj kolejne rogi. Enter albo kliknięcie pierwszego rogu zamyka obrys, Backspace cofa jeden, Esc rezygnuje.
2. Podaj nazwę i to, w czym teren leży. Teren bez „Leży w” jest osobną granicą i ma właściciela. Teren w środku dziedziczy go.
3. Obrys zmieniasz myszą: przeciągnij punkt, przeciągnij małą kropkę między punktami (nowy punkt) albo kliknij punkt prawym przyciskiem (usuwa).

Granica farmy decyduje o napisie przy wejściu i o tym, u kogo działa łóżko. Grupa, która nie ma narysowanej granicy, używa kół z `settings.json` (`territory`). Mapa pokazuje je przerywaną linią.

## Co można tu robić

- **Co tu rośnie**: przedmiot, czas odrastania, kto uprawia. Rośliny rozsiewa przycisk „Rozsiej od nowa” albo stawiasz je ręcznie na mapie.
- **Można uprawiać glebę motyką**: praca z narzędziem w ręce działa na całym terenie, a nie tylko przy roślinach ([prace.md](prace.md)).
- **Zbieranie tutaj to kradzież**: poza przyjaciółmi i tymi, którzy mają misję od właściciela.
- **Inne prace tutaj**: miejsca prac z `life.json` ([zycie.md](zycie.md)), np. piłowanie.

## Najścia bestii

Teren może mieć kilka najść. Raz na dobę w grze, na początku podanych godzin, serwer losuje, czy bestie przyjdą (`chance`) i o której minucie. Jeśli w pobliżu jest za mało graczy (`players`), czekają do końca tych godzin. Pojawiają się w losowym miejscu wewnątrz obrysu i odchodzą po `minutes` prawdziwych minutach. Przycisk „Sprowadź teraz” służy do prób.

Bestie walczą też z ludźmi z farmy. Zagryziony chłop wraca po zwykłym czasie odrodzenia, bo na stałe zabija tylko gracz. Za bestię ubitą przez kogoś innego gracz nie dostanie zapłaty.

Zapłata idzie przez dialog. „Dodaj rozmowy o tym i o zapłacie” tworzy trzy gotowe dla wybranej postaci: o bestiach, o zapłacie i odmowę dla kogoś nielubianego. Można je też ułożyć samemu:

| reguła | znaczenie |
|---|---|
| wymóg `beasts` | bestie z tego najścia przyszły i choć jedna żyje |
| wymóg `bounty` | gracz ubił choć jedną i nie dostał jeszcze zapłaty |
| wymóg `area` | gracz stoi na tym terenie |
| akcja `payBounty` | wypłaca złoto i reputację za każdą ubitą, raz |

Relację sprawdza zwykły wymóg `attitude`.

## Kod

- `behaviors/areas.json`: tereny. Uprawy zostają w `missions.json` (`fields`) i wskazują teren polem `area`.
- `Areas/`: `AreaShape` (geometria), `AreaBook` (granice, właściciel, sprawdzanie), `VisitPlan` (losowanie godziny), `BeastVisits` (stawianie i znikanie).
- `Gamemode/World/Visits.cs`: komunikat i dług wobec gracza (fakt `bounty:<id>` w jego pamięci).
- `Gamemode/Panel/Content/PanelAreas.cs`, `Panel/Web/js/areas/`, `Panel/Web/js/views/areas.js`: panel.
