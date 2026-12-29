# Menu Esc

Folder `server/gothic-roleplay/menu`. Esc otwiera nasze menu zamiast menu Gothica.

- **Twoja postać**: statystyki, własny opis, skrót relacji i przepisy, także pod B ([players-and-relations.md](players-and-relations.md)).
- **Dziennik misji**: misje w toku i ukończone, także pod L ([missions.md](missions.md)).
- **Relacje**: miejsca, poznani NPC i nazwani gracze ([players-and-relations.md](players-and-relations.md)).
- **Ustawienia**: szerokość, wiersze, wielkość tekstu i tło czatu, skala interfejsu, głośność, zasięg widzenia. Działają od razu
  i są zapisane u gracza w `LocalStorage`.
- **Wyloguj**: po potwierdzeniu wraca do ekranu logowania i zapomina zapamiętane konto. Menu Gothica nie jest już dostępne z gry; grafikę i klawisze zmienia się w `Gothic.ini`.
- **Wyjdź z gry**: po potwierdzeniu.

`escape.nut` od `onInit` wyłącza `GAME_END` i odpina od niego klawisze (`setLogicalKeyBinding`). Oddaje je tylko przy otwartej
skrzyni, w edytorze, w kamerze i przy wyjściu. Komenda `/esc` wypisuje na czacie stan blokady.
Nowa strona: `Ui.view("menu.nazwa", ...)` i wpis w `window/main.nut` z `menuOpenPage("menu.nazwa")`; Esc cofa z niej do menu.

Testy: `tests/native-ui/tests/menu.nut`.
