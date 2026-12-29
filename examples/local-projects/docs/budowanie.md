# Budowanie świata pod F4

Zakładka **Świat** w edytorze (F4, Eksplorator) stawia w świecie obiekty z gry. Widzą je wszyscy gracze, od razu i po restarcie serwera.

| rodzaj | co to | ile w katalogu |
|---|---|---|
| Obiekty | modele, które tylko stoją: beczki, płoty, skały, budynki, przedmioty | 1324 |
| Moby (do używania) | ławki, łóżka, kowadła, kuchenki, ołtarze, drzwi, drabiny, skrzynie | 66 |
| Efekty (PFX) | cząsteczki, które grają bez końca: ogień, dym, mgła, woda, robaczki, magia | 247 |

## Stawianie

1. Wybierz obiekt z katalogu. Podgląd idzie za kursorem i stoi dokładnie tam, gdzie wyląduje obiekt. Wokół jest koło, a strzałka pokazuje przód.
2. **Kliknij**, żeby postawić. Można klikać dalej, każde kliknięcie to następny obiekt. **Esc** kończy.

| ruch | co robi |
|---|---|
| kółko myszy | obrót o 15 stopni, z Shiftem o 1 |
| przytrzymanie i ruch | obiekt stoi, a przód idzie za kursorem; puszczenie stawia |
| Page Up / Page Down | wyżej / niżej o 5 cm, z Shiftem o 1 cm |
| W / S / A / D | kamera w przód, w tył, w lewo i w prawo, zawsze poziomo; podgląd zostaje pod kursorem |
| E / Q | kamera wyżej / niżej |
| Shift + W / S / A / D | cztery razy szybciej |
| prawy przycisk | obrót kamery |
| Ctrl + kółko | bliżej / dalej |

Kliknięcie w postawiony obiekt (albo w wiersz listy „Postawione”) wybiera go. Wtedy można ciągnąć **koło**, kręcić kółkiem, zmienić przechył i skalę, przenieść go myszą, postawić drugi taki albo usunąć (Del). Zmiany zapisują się same.

Tak samo działają zwierzęta w zakładce Moby: [moby.md](moby.md).

## Co działa, a co nie

- Postawione moby liczą się jak te z gry: przy kowadle działa rzemiosło, w łóżku odpoczynek, przy ołtarzu modlitwa, przy ognisku ciepło.
- Skrzynia jest pustym magazynem gildii, na której ziemi stoi: [skrzynie.md](skrzynie.md).
- Drzwi, dźwignie i koła się ruszają, ale niczego nie uruchamiają.
- NPC nie wiedzą o postawionych rzeczach przy wyznaczaniu drogi. Nie stawiaj ścian na ich drogach.
- Gra tworzy obiekty do 100 m od gracza (w edytorze: od kamery) i usuwa dalsze niż 120 m. Mob, którego ktoś używa, zostaje do końca.
- W panelu WWW tej zakładki nie ma, bo mapa nie pokazuje podglądu.
- Edytor może otworzyć każdy gracz, więc budować też.

## Pliki

- Treść: `behaviors/built.json`, `things` (id → `kind`, `model`, `name`, `x`, `y`, `z`, `yaw`, `pitch`, `roll`, `scale`, `isSolid`), najwyżej 3000. W bazie każdy obiekt to osobny wiersz, więc wdrożenie ich nie rusza.
- Serwer: `Building/`, `Editor/Service/EditorService.Building.cs`, `Messages/BuildingMessages.cs`.
- Klient: `client/building` (obiekty w świecie), `client/npc/placing` (podgląd, koło, wybieranie).
- Strona: `BT-BUILD.JS` (zakładka), `BT-PLACING.JS` (mysz i klawisze, wspólne z Mobami).
- Katalog `BT-CATALOG.JS` i obrazki robi z plików gry `node tools/world-catalog/build.js "<folder Gothic II>"`.

## Bohater a kamera

Bohater leci razem z kamerą, żeby gra wczytywała okolicę, więc gra liczyła mu upadek z wysokości. Teraz w edytorze nie ma prędkości ani grawitacji, a przy zamknięciu przez kilka klatek stoi na ziemi, zanim odzyska ruch.
Obrażenia od upadku są wtedy wyłączone: w kliencie (`npc/camera/landing.nut`, do 3 s po zamknięciu) i na serwerze (`EditorService.Falls.cs`, do 5 s). Ciosy bolą zawsze.
