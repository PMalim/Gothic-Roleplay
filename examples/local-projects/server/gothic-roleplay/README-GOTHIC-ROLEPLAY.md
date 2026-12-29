# Gothic Roleplay — serwer

Na farmie Lobarta Vino grabi, Maleth zamiata, a Hilda gotuje (G2O 0.4.2, `NEWWORLD.ZEN`). Każda postać ma własną listę zachowań (gotowe bloki
z `behaviors/blocks.json` i te tylko jej) oraz własną rutynę, a zmienia się je w panelu. Lewy Ctrl zagaduje postać; pobici bronią się razem i długo pamiętają urazę.

Start: `start-server.cmd`, potem połącz się klientem G2O 0.4.2 z `127.0.0.1:28970`.

## Rozdzieracz

Wilkołak (`LAB_WEREWOLF`, postać `werewolf`) nie pojawia się sam: przywołuje go `/spawn werewolf` w odległości 2,5 m od gracza. Przy kuchni Hildy możesz go przywołać po `/tp farm-kitchen-1`. W spoczynku bestia od czasu do czasu je (`T_EAT`). Widoczny gracz w promieniu 12 m uruchamia walkę. Tryb ducha i edytor ukrywają gracza przed AI.

Drzewo `werewolf.melee` korzysta z npcAttackMelee. Przy celu do 210 cm wilkołak tnie łapą raz lub dwa razy. Po wymianie może odskoczyć do tyłu lub na bok. Jeżeli cel jest w odległości do 285 cm, wilkołak skraca dystans do zwykłego ciosu. Przy dłuższym pościgu z odległości około 395 cm przechodzi z galopu w skok, uderza lewą łapą w locie i przetacza się przez bark. Cały atak to jedna animacja `T_FISTATTACKMOVE` (wariant `Run`). Ugryzienie pozostaje dostępne jako `T_LAB_BITE`. Kamienny wilk pozostaje dostępny przez `/spawn stonewolf`.

Serwer wysyła `resources/LAB_WEREWOLF.VDF`. Tej paczki nie ma w publicznym repozytorium: bez niej nie ma też koni, a prolog zaczyna się od rozmowy. Używaj pasującego `data.xml` z instalatora `creature-lab/werewolf/gothic-v11/install.ps1`. W archiwum jest wspólny GOTHIC.DAT dla obu bestii. Po zmianie paczki uruchom ponownie serwer i połącz się na nowo.

## Komendy w czacie

| komenda | co robi |
|---|---|
| `/wolf jump`, `/wolf attack`, `/wolf back` | Podgląd wyskoku, ugryzienia lub ugryzienia z wycofaniem. Wymaga wilka w promieniu 15 m. |
| `/wolf dodge`, `/wolf double`, `/wolf combo` | Podgląd pozostałych ruchów bojowych. Komenda odtwarza animację bez zlecania ataku na gracza. |
| `/bt view` | podgląd nad głową NPC, na którego patrzysz: aktywna gałąź drzewa, czynność, potrzeby (domyślnie wyłączony) |
| `/bt`, `/bt full`, `/bt <id>` | drzewo NPC w focusie / najbliższego (`full` = całe, nie tylko aktywna ścieżka) |
| `/bb`, `/npc` | tablica (blackboard) i karta postaci (wyposażenie i zachowania) |
| `/village`, `/spawn <postać> [ile]` | wszyscy stają od nowa / kopia postaci obok ciebie |
| `/need <potrzeba> <0..1> [*]`, `/time HH:MM` | wymuś głód / zmęczenie, zmień porę dnia (harmonogramy) |
| `/guild [id]`, `/attitude`, `/forgive` | twoja gildia, stosunek NPC do ciebie, wybaczenie win |
| `/kill`, `/ghost`, `/tp <miejsce>`, `/place add/del/list` | testy: zabij NPC, niewidzialność dla NPC, teleport, edycja miejsc |
| `/editor`, klawisz **F4** | edytor drzew w grze (CEF): spawn NPC, rysowanie jego drzewa, zastosowanie od razu, zmiana trybu istniejącego NPC |
| `/nodes`, `/stats`, `/reload`, `/help` | katalog węzłów (`behaviors/NODES.md`), statystyki, przeładowanie JSON, lista komend |

Pliki JSON są obserwowane: zapis drzewa albo postaci przebudowuje drzewa działającej wioski (błąd = komunikat
w logu i wioska działa dalej na starej wersji). Opis silnika i formatu: `docs/gothic-roleplay.md` w repozytorium.

## Ekwipunek (Tab)

Klawisz ekwipunku z opcji gry otwiera nowe okno zamiast ekwipunku Gothica. Kliknięcie lub strzałki wybierają przedmiot, dwuklik,
prawy przycisk lub Enter używa go albo zakłada, a przycisk *Wyrzuć* kładzie wybraną liczbę sztuk przed graczem. Założonego przedmiotu nie da się wyrzucić.
Ikony z boku i PageUp / PageDown zmieniają kategorię, a przyciski 1, 2 i 3 przełączają zestawy wyposażenia.
Przedmioty na start ustawia `startItems` w `behaviors/settings.json`.

## Menu (Esc), relacje i baza

Esc: relacje z miejscami, NPC i graczami oraz ustawienia czatu, interfejsu i gry. Stan graczy trzyma PostgreSQL, którego
uruchamia `start-server.cmd`. Hasło jest w `config/postgres.env`, a dane w `database/data`: nie usuwaj ich.

## Czat (T)

Tab podczas pisania przełącza mowę (12 m), krzyk (45 m) i szept (3 m).

T otwiera pisanie, a postać gestykuluje. Enter wysyła, Esc zamyka, strzałki przywołują poprzednie wiadomości. Tekst czatu można zaznaczyć myszą
i skopiować (Ctrl+C), działają też Ctrl+A, Ctrl+X i Ctrl+V. F7 ukrywa czat. Opis: `docs/chat.md` w repozytorium.

## Imiona innych graczy (lewy Ctrl)

Obcy gracz nazywa się „Nieznajomy”. Spójrz na niego i naciśnij lewy Ctrl, żeby nadać mu imię, relację i notatkę. Widzisz je tylko ty, a gra pamięta je
między wejściami na serwer. Zachowaj plik `gamemodes/GothicRoleplay/player-data/identity.key` przy przenoszeniu serwera, bo bez niego imiona przepadną.
Opis: `docs/client-scripts.md` w repozytorium.

## Misje (L)

Podejdź do NPC, naciśnij lewy Ctrl i spytaj o robotę. Pierwszą misję daje Lobart: zbierz rzepę z jego pola, a farma zacznie z tobą handlować.
Dziennik otwiera L. Opis: `docs/missions.md` w repozytorium.

## Natywne UI (F8)

F8 otwiera przegląd kontrolek natywnego UI: okna, pola tekstowe, listy rozwijane i inne, bez CEF. Zakładka *Ekran* zmienia skalę i pokazuje UI w innych rozdzielczościach. Skrypty leżą w
`gamemodes/GothicRoleplay/ui`, opis w `docs/native-ui.md` w repozytorium.

## Edytor drzew (F4)

F4 włącza kamerę nad grą (W S A D, E / Q, Shift, przeciąganie myszą, kółko). Kliknij postać w świecie albo na liście: kamera
do niej podjedzie, a obok otworzy się jej schemat. Prawy przycisk na schemacie = nowy węzeł, przeciąganie z wyjścia =
połączenie, kolejność dzieci = z góry na dół. **Ctrl+Enter** stosuje drzewo od razu (działający węzeł świeci na żywo),
**Ctrl+S** zapisuje nazwane drzewo do `behaviors/trees` (i do źródeł w repozytorium, ścieżka w `editor-source.txt`).
Strona leży w `resources/BT_EDITOR.ZIP`.

## Panel WWW

Po starcie serwera: http://localhost:8090 (mapa na żywo, gracze, bany, edycja NPC, rozmów i drzew).
Hasło jest w `config/panel.env`. Opis: `docs/panel.md` w repozytorium.
