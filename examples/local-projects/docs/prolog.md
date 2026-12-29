# Prolog nowej postaci

Po utworzeniu postaci gracz ogląda scenę we własnym wirtualnym świecie, a potem odpowiada na dwa pytania paladyna. Odpowiedzi ustalają
pochodzenie, przynależność, perki i rzeczy na start. Prolog jest raz na postać. Postacie sprzed tej zmiany go nie zobaczą.

## Co widać

| czas | ujęcie |
|---|---|
| 0–5 s | zza pleców bohatera: na drodze pod farmą Bengara leży przewrócona kareta |
| 5–11 s | kamera zbliża się do wraku; dwa zabite konie, martwy woźnica |
| 11–16 s | trzy wilkołaki nad końmi, ryk |
| 16–18,6 s | trzej paladyni galopują przez most |
| 18,6–22,2 s | szarża; każdy wilkołak ginie od jednego ciosu |
| 22–32 s | pobojowisko, kapitan jedzie do bohatera |
| potem | rozmowa: „Skąd jesteś?” i „Kim jesteś?” |

**Spacja** pomija scenę, ale nie pytania. Nad odpowiedziami widać, co daje ta podświetlona.
Po rozmowie postać pojawia się tam, dokąd paladyni zawożą ludzi z wybranego miejsca.

## Co dają odpowiedzi

Wszystko jest w `behaviors/prologue.json`, a po pierwszym starcie w bazie: panel → **Fabuła** → **Prolog**.

- **Skąd** (`homes`): gildia, reputacja, cechy, perki i miejsce startu. Perki działają stale, także po zmianie w panelu: dodatkowa kondycja
  oraz mnożniki zmęczenia przy zbieraniu i rzemiośle i cen na targowiskach.
- **Kim** (`callings`): przedmioty (`wear`: od razu założone, `female`: zamiennik dla kobiety), cechy i znane przepisy.
- **Rozmowa** (`scene`): kwestie paladyna, strój na czas sceny i wyłącznik `enabled`. Bez prologu nowa postać dostaje `startItems` jak dawniej.

Najwyżej 9 odpowiedzi na pytanie. W dialogach i misjach można sprawdzać fakty `home.<id>` i `calling.<id>`.

## Kod

| gdzie | rola |
|---|---|
| `Prologue/` | treść, sprawdzanie jej i perki |
| `Gamemode/Accounts/PrologueFlow.cs` | wejście do prologu i przyjęcie odpowiedzi; komunikaty 61 i 62 |
| `migrations/014_player_origin.sql` | kolumny `home` i `calling` |
| `server/gothic-roleplay/client/prologue/scene/` | miejsce, tor jazdy, kareta, aktorzy, ujęcia (`shots.nut`) i przebieg (`story.nut`) |
| `server/gothic-roleplay/client/prologue/window/`, `talk.nut` | czarne pasy, napisy, odpowiedzi |

Całą scenę odgrywa klient: aktorzy to jego lokalni NPC, więc nikt inny ich nie widzi, a serwer dostaje tylko numery odpowiedzi.
Nikt tu naprawdę nie walczy, wilkołaki giną samą animacją. Paladyni noszą dwuręczne miecze `ITMW_2H_PAL_SWORD` i dostają siłę 200, żeby gra pozwoliła je założyć.
Miecz wyciąga gra (`drawWeaponQueued`), a `sword.nut` pilnuje dłoni i w razie potrzeby sam przekłada go z pleców. Po walce wszyscy trzej mają miecze na plecach. Kareta to wóz i dwie szafy z gry, bo Gothic nie ma modelu karety.
Gdy scena się nie uda (np. brak modelu), klient pisze `Prologue: the scene failed` i przechodzi od razu do rozmowy.
Postać jest zapisana jako „przed prologiem”, dopóki nie padną odpowiedzi, więc zerwane połączenie oznacza prolog od nowa.

Test: `tests/native-ui/tests/prologue.nut` odgrywa całą scenę na czasie i pozycjach w udawanym świecie (`tests/native-ui/scene.nut`).
