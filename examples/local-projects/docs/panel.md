# Panel WWW

Panel startuje razem z trybem gry: **http://localhost:8090**. Hasło powstaje przy pierwszym starcie w `config/panel.env`
w folderze serwera (`runtime/gothic-roleplay-server`). Zmiana hasła albo portu działa po restarcie serwera.

| widok | co można zrobić |
|---|---|
| **Mapa** | na żywo widać graczy (strzałki) i NPC (kropki w kolorze frakcji). Kliknięcie pokazuje kartę: edycja, drzewo, przeniesienie, zabicie, wskrzeszenie, wyrzucenie, ban. Tu też stawia się nową postać, ustawia porę dnia i wysyła ogłoszenie |
| **Gracze** | kto jest na serwerze, znane postacie z bazy i bany. Kliknięcie nicku otwiera kartę gracza, także kogoś, kogo nie ma na serwerze ([niżej](#karta-gracza)) |
| **Postacie** | dane NPC, jej zachowania, rutyna z miejscami na mapie i krokami (obiekt MDS, przedmiot, animacja), jej dialogi i misje z edycją na miejscu i schematem |
| **Zachowania** | gotowe bloki zachowań (walka, broń w ręku, rozmowa, powitanie, dzień) i gotowe rutyny ([zachowania.md](zachowania.md)) |
| **Miejsca i grupy** | nazwane miejsca i podział mieszkańców z gry na grupy |
| **Drzewa** | ten sam edytor drzew co pod F4 ([gothic-roleplay.md](gothic-roleplay.md)), z mapą zamiast kamery |
| **Dialogi** | wszystkie dialogi według postaci. Każdy ma id, słowa gracza i odpowiedź, wymagania przed i akcje po, np. daje misję ([dialogi-i-npc.md](dialogi-i-npc.md)) |
| **Misje** | cele, nagroda i wpisy w dzienniku. Kto daje i odbiera, wynika z dialogów. Obok pola do zbierania |
| **Przedmioty** | wszystkie przedmioty Gothica według rodzaju (broń, zbroje, runy, zwoje…) z obrażeniami, ochroną i wymaganiami z gry; co się dzieje po użyciu, bonusy, animacje. Broni, zbroi i runie można zmienić tylko nazwę. Przedmiot „z gry” po zapisaniu staje się nasz, a usunięcie naszego przywraca ten z gry |
| **Rzemiosło** | przepisy, przedmioty, które ich uczą, stanowiska, animacje pracy |
| **Codzienność** | praca w terenie, miejsca do użycia, izby, zdobycz, łowiska, napady i zasady głodu, prawa i bractw ([zycie.md](zycie.md)) |
| **Targowiska** | co jest do kupienia, ile sztuk i po jakim czasie wraca, które dialogi je otwierają, mnożniki cen ([targowiska.md](targowiska.md)) |
| **Zasady świata** | ustawienia ogólne, gildie, farmy i miasta, frakcje, relacje |
| **Pliki** | cała treść jako tekst, dla tych, którzy wolą JSON |
| **Dziennik** | czat i czynności z panelu od startu serwera |

## Zapis

- Zmiany działają od razu, bez restartu. Gra najpierw wczytuje nową wersję na próbę, więc błędna treść nie zostanie zapisana.
- Rzeczy z gry mają nazwę techniczną, a polską w nawiasie: `ITPL_BEET (Rzepa)`, `BSANVIL (Kowadło)`. Animacja przedmiotu to nazwy z MDS w kolejności grania,
  np. `T_POTIONFAST_STAND_2_S0 → T_POTIONFAST_S0_2_STAND (potion)`. Robi to `npc/catalog.js` (`technical`).
- Wymogi i akcje wybiera się z listy z wyszukiwarką. Lista pochodzi z gry, więc nowa reguła w C# pokazuje się sama; jej nazwę po angielsku dopisuje się w
  `Panel/Web/js/form/ruleWords.js`, nazwę nowego pola w `labels.js`, a polskie teksty w `lang/pl.json` ([translation.md](translation.md)).
- Wymogi, akcje, cele i nagrody misji to zawsze ta sama lista: typ, obok rzecz (np. przedmiot) i ile. Dwa przedmioty to dwa wiersze. Wiersza bez wybranej rzeczy albo liczby
  panel nie zapisze. Typy nagród i celów są w `Panel/Web/js/missions/parts.js`, sama lista w `form/typedRows.js`.
- Dwie osoby mogą naraz zmieniać dwie różne misje. Gdy ktoś zmienił tę samą, panel odmawia i prosi o ponowne wczytanie.
- Poprzednie wersje (20 na plik) są w `gamemodes/GothicRoleplay/player-data/panel-backups`.
- `khorinis.json`, `gothic-items.json`, `gothic-stations.json`, `gothic-chests.json` i `npc.schema.json` powstają automatycznie i są tylko do podglądu.

## Dialogi i misje w karcie postaci

Postacie → postać → „Dialogi i misje”. Niczego nie trzeba otwierać w innych widokach:

- **Lista**: wiersz rozwija się w formularz. Każdy dialog i misja ma własny przycisk „Zapisz”, a niezapisane zmiany zostają także po zwinięciu.
- **Schemat**: co z czego wynika, z góry na dół. Można zobaczyć całą postać albo jedną misję od dialogu, który ją daje, po to, co otwiera, razem z dialogami innych
  postaci. Kliknięta karta otwiera się pod schematem. Ten sam rysunek jest w widoku „Misje”.
- Strzałki powstają same z wymagań i akcji: `after`, `startMission`, `finishMission`, `dialogue`, `fact`, `counter`, `mission…` i celu „Odbądź dialog”.
  Zasady są w `Panel/Web/js/story/graph.js`, ułożenie w `layout.js`, a wybór części schematu w `scope.js`.

## Treść w bazie

Misje, rozmowy, NPC, drzewa, przedmioty, rzemiosło i ustawienia serwer wczytuje przy starcie z PostgreSQL (tabela `content_entry`, jeden wiersz na misję,
przepis itd.). Panel, edytor F4 i komendy w grze zapisują do bazy.

Pliki `behaviors/*.json` są treścią początkową i sposobem na dostarczanie nowej z projektu:

| co się stało | co zrobi serwer |
|---|---|
| nowy wpis w pliku | doda go do bazy |
| wpis zmieniony w pliku, nietknięty w panelu | weźmie wersję z pliku |
| wpis zmieniony albo usunięty w panelu | zostawi stan z panelu i napisze o tym w logu |

Dlatego wdrożenie nie cofa zmian z panelu, ale zmiana z panelu nie wraca też do plików projektu. Bez bazy serwer startuje z ostatniej kopii
(`player-data/content-copy`); przy zupełnym braku konfiguracji bazy działa na plikach.

Dialogi wszystkich postaci są w `dialogues.json`, misje w `missions.json`, a dane postaci zależą od tego, skąd ona jest:

| postać | dane, zachowania i rutyna |
|---|---|
| własna | `npcs/<id>.json` |
| mieszkaniec z gry | `resident-edits.json`, tylko zmienione pola; przetrwa `/khorinis map` |

„Przenieś na chwilę” zmienia tylko obecne miejsce, a plan dnia zaraz odwoła postać. Na stałe przenosi się ją w planie dnia.

## Bany

Lista jest w `player-data/bans.json`, więc działa także bez bazy. Ban gracza, który jest na serwerze, obejmuje jego postać, konto G2O i komputer,
a na życzenie także adres IP. Ban postaci z bazy zna tylko konto i nick; konto i komputer dopisują się, gdy ta postać spróbuje wejść.
„Kod do hasła” przy znanej postaci wydaje nowy kod odzyskiwania jej konta (poprzedni przestaje działać), opis: [konta-i-postacie.md](konta-i-postacie.md).
Uszkodzony `bans.json` zatrzymuje start trybu, żeby bany nie znikły po cichu.

## Dostęp z internetu

Domyślnie panel słucha tylko na tym komputerze. Bezpieczna droga na zewnątrz to nginx z HTTPS na tej samej maszynie, `BIND=localhost` i `PROXY=true`:

```nginx
location / {
    proxy_pass http://127.0.0.1:8090;
    proxy_set_header Host localhost:8090;
    proxy_set_header X-Real-IP $remote_addr;
    proxy_set_header X-Forwarded-For $remote_addr;
    proxy_set_header X-Forwarded-Proto https;
    proxy_read_timeout 60s;
}
```

`BIND=all` otwiera panel w sieci bez szyfrowania, więc hasło da się podsłuchać. Używaj go tylko w zaufanej sieci domowej. Windows wymaga wtedy
zgody, wydanej raz w PowerShellu administratora:

```powershell
netsh http add urlacl url=http://+:8090/ user=$env:USERNAME
```

Po pięciu złych hasłach adres czeka minutę. Sesja kończy się po 2 godzinach bez użycia, najpóźniej po 12 godzinach, i przy każdym restarcie.
Puste `PASSWORD` wyłącza panel.

## Tereny

Granice farm, pola, uprawy i najścia bestii rysowane na mapie: [tereny.md](tereny.md).

## Mapa

Obraz i wysokości (`Panel/map/`) powstają z `NEWWORLD.ZEN`. Trzeba je odświeżyć tylko po zmianie świata:

```powershell
dotnet run --project tests/GothicRoleplay.Checks -c Release -- relief "C:/Program Files (x86)/Steam/steamapps/common/Gothic II" examples/GothicRoleplay/Panel/map
```

Jedno miejsce może mieć kilka poziomów (jaskinia, ziemia, dach, korona drzewa). Panel pokazuje wszystkie i zaznacza ten, na którym stoją postacie w pobliżu.

## Kod

| folder | co w nim jest |
|---|---|
| `Panel/Http` | serwer HTTP, logowanie, odpowiedzi |
| `Storage` | treść w bazie i w plikach, zapis, kopie |
| `Panel/Content` | podpowiedzi do formularzy |
| `Panel/Web` | strona (HTML, CSS i moduły JS bez budowania), wbudowana w DLL |
| `Panel/Web/trees/CSHARP-CEF.JS` | zastępuje most CEF, dzięki czemu edytor F4 działa w przeglądarce bez zmian |
| `Gamemode/Panel` | łączenie panelu z grą |
| `WorldData/Relief` | mapa z plików gry |

## Karta gracza

Otwiera się po kliknięciu nicku na liście „Na serwerze” albo „Znane postacie”. Działa tak samo dla obu: gracz w grze widzi zmianę od razu, a gracz poza serwerem przy następnym wejściu. Liczby zapisują się po Enterze albo po wyjściu z pola.

| Zakładka | Co widać i co można zmienić |
| --- | --- |
| **Postać** | stan ciała, gildia, cechy zyskane na stałe, doświadczenie, punkty nauki, sytość, rany, cela, wypłaty i grzywny w społecznościach, własny koń, opis |
| **Przedmioty** | co ma, ile i **skąd**: źródła z liczbą sztuk. „Historia” pokazuje wszystkie zmiany jednego przedmiotu |
| **Relacje** | reputacja i zemsta w każdej społeczności, sympatia każdej poznanej postaci (można też dodać niepoznaną), gracze znani z imienia |
| **Misje i wiedza** | misje (dać, ukończyć bez nagrody, wyczyścić), przepisy, zapamiętane fakty |
| **Dziennik** | każda zmiana postaci: kiedy, co, o ile, ile jest teraz i dlaczego. Można wybrać rodzaj |

### Skąd wiadomo, skąd co jest

Serwer zapisuje przyczynę w chwili zmiany: misja, dialog, targowisko, rzemiosło, praca, pole, polowanie, najazd, list, skrzynia, użycie, strzał, komenda, administrator. Rzecz podniesiona z ziemi pamięta, kto ją wyrzucił, dopóki serwer działa. Kilka takich samych zmian między zapisami (co minutę) to jeden wpis.

Dziennik jest w tabeli `player_event` i wymaga bazy. Rzeczy zdobyte, zanim powstał, mają dopisek „sprzed dziennika”. Głód, leczenie się ran i powolne wygasanie uraz nie są zapisywane.

### W kodzie

- `Players/Diary`: dziennik i przyczyny. Kod, który coś daje, mówi raz `using var _ = causes.Begin("market", id);`, a wszystko w środku dostaje tę przyczynę. Liczy się najbardziej wewnętrzna.
- `Panel/Players`: zmiany postaci bez serwera i bez bazy, wspólne dla obecnych i nieobecnych.
- `Gamemode/Panel/Players/PanelPlayerEdits.cs`: pokazanie zmiany w grze albo zapis do bazy. W czasie zapisu nie da się wejść do gry tą postacią.
- `Panel/Web/js/players`: karta, jeden plik na zakładkę.
