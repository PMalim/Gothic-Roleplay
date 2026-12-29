# Moby pod F4

Zakładka **Moby** w edytorze (F4, Eksplorator) stawia zwierzęta i potwory w świecie. To samo jest w panelu WWW, w „Drzewach”, z mapą zamiast kamery.

1. Wybierz **rodzaj** (nazwa instancji z gry i polska w nawiasie) i **schemat walki**.
2. Ustaw, ile sztuk, jak daleko od środka stoją i po ilu minutach się odradzają. Własna nazwa, zdrowie i siła są nieobowiązkowe, puste pole znaczy: jak u rodzaju.
3. **Stawiaj, klikając w ziemię**: pod kursorem widać przezroczyste zwierzę, koło ze strzałką i miejsca reszty grupy. Kółko myszy albo przytrzymanie i ruch obraca ([sterowanie](budowanie.md)). Każde kliknięcie to nowa grupa z tymi samymi ustawieniami. Esc kończy.

Lista pod spodem pokazuje grupy, ile sztuk żyje i kiedy wróci następna. Kliknięcie prowadzi tam kamerę i otwiera grupę do zmiany: zapis, obrót kołem, przeniesienie myszą, odrodzenie zabitych, usunięcie.
Zmiana samego czasu odrodzenia nie rusza żywych. Inne zmiany stawiają grupę od nowa.

## Schematy walki

Bloki z `blocks.json` o rodzaju `Mob`. Można je zmieniać i dodawać w panelu, w „Zachowaniach”.

| blok | co robi |
|---|---|
| `NPC_AI_MOB_TERRITORIAL` | ostrzega (`T_WARN`), potem atakuje tego, kto podejdzie bliżej niż 12 m |
| `NPC_AI_MOB_AGGRESSIVE` | atakuje bez ostrzeżenia do 20 m |
| `NPC_AI_MOB_CUNNING` | często odskakuje (`T_FISTJUMPB`), ciężko ranny ucieka |
| `NPC_AI_MOB_PEACEFUL` | tylko oddaje |
| `NPC_AI_MOB_TIMID` | zawsze ucieka |

Parametry: `territory` (cm), `dodge` (szansa odskoku), `roam` (krążenie, cm), `idle` (animacje w spoczynku, zależne od MDS). Drzewa: `behaviors/trees/mobs.json`.
Zasięg pościgu ogranicza dalej `settings.json`, `chaseRadius`.

## Pliki

- Rodzaj: `behaviors/npcs/<id>.json` z polem `beast`. Nowy taki plik sam pojawia się na liście (oprócz koni).
- Grupa: `behaviors/life.json`, `packs`. Pola `scheme`, `name`, `health`, `strength` i `angle` (kąt, bez niego każde patrzy gdzie indziej) są nieobowiązkowe. Łup i doświadczenie są w `beasts`.
- Ciało leży 90 s albo krócej, jeśli czas odrodzenia jest krótszy.
- Kod: `Life/Beasts/BeastPack.cs`, `Life/Beasts/BeastPacks.cs` (odradzanie), `Editor/Mobs`, `Editor/Service/EditorService.Mobs.cs`, strona `Editor/web/BT-MOBS.JS`.
- Zapis trafia do bazy i od razu do gry, bez przeładowania reszty treści.

Zdrowie, siła, zasięg ciosu i doświadczenie nowych rodzajów to wartości do dostrojenia w grze.
