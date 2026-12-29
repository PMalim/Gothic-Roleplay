# Czat

Folder `server/gothic-roleplay/chat`. Zastępuje `default/client/chat.nut`, którego `scripts.xml` już nie ładuje.
Domyślna połowa serwerowa też jest wyłączona: zasięg mowy liczy `Gamemode/Players/Speech.cs`.

Czat ma trzy zakładki, każda z własną historią:

| zakładka | tryb | kto słyszy | komenda |
|---|---|---|---|
| IC | Mowa | 12 m | |
| IC | Szept | 3 m | `/s`, `/whisper` |
| IC | Krzyk | 45 m | `/k`, `/shout` |
| Globalny | | wszyscy na serwerze | `/g`, `/globalny` |
| OOC | | 12 m, jak mowa | `/o`, `/ooc` |

Zasięgi są w `behaviors/settings.json` → `speech` (cm). Słyszą tylko gracze w tym samym świecie; martwi nie mówią, ale w Globalnym i OOC mogą pisać.
W Globalnym i OOC obok imienia jest numer gracza, np. „Nieznajomy [3]”, bo obcych nie da się odróżnić po imieniu.

Wiadomość innego gracza w zakładce, której nie widać, podświetla jej ikonę; wejście w zakładkę gasi podświetlenie. Zakładki to same ikony, nazwa jest w podpowiedzi po najechaniu myszką, a otwarta ma kolor ciemnego złota. Wiadomości serwera
widać w każdej zakładce i niczego nie podświetlają. Nowy tekst pojawia się w 140 ms (`fadeTime` w `UiLog`).

| plik | co robi |
|---|---|
| `chat.nut` | klawisze, odbieranie wiadomości, `chatPrint`, `chatShow`, `chatIsTyping` |
| `gestures.nut` | gestykulacja podczas pisania |
| `channels.nut` | zakładki: nazwa, ikona, tryby |
| `modes.nut` | tryby (numery jak w `SpeechMode`) i odbiór wypowiedzi |
| `settings.nut` | ustawienia gracza: szerokość (domyślnie 70% ekranu), wiersze, wielkość tekstu, tło |
| `history.nut` | 20 ostatnio wysłanych wiadomości w `LocalStorage` |
| `window/tab.nut` | zakładka: ikona i podświetlenie |
| `window/view.nut` | okno: zakładki, dzienniki i pole, start i koniec pisania, wysyłanie |
| `window/input.nut` | pole tekstowe ze skrótami czatu |
| `window/window.nut` | tło okna, widoczne tylko podczas pisania |

Dziennik to ogólna kontrolka `UiLog` (`ui/lists/log/log.nut`), można jej użyć w innych oknach.

## Klawisze

| klawisz | działanie |
|---|---|
| T | pisanie |
| Page Up / Page Down | poprzednia, następna zakładka, także bez pisania; podczas pisania można też kliknąć zakładkę |
| Tab / Shift+Tab | w IC zmiana trybu; wybrany tryb zostaje na następne wiadomości |
| Enter / Esc | wyślij / porzuć |
| Strzałki góra i dół | poprzednie wiadomości |
| Kółko myszy nad czatem, Shift+Page Up, Shift+Page Down | przewijanie |
| Mysz | zaznaczanie w czacie i w polu; dwuklik: słowo w czacie, trzy kliki: cała wiadomość, Shift + klik: rozszerzenie |
| Ctrl+C | kopiuje zaznaczenie z czatu albo z pola, a bez zaznaczenia całe pole |
| Ctrl+A | zaznacza pole, a gdy jest puste, cały czat |
| Ctrl+X, Ctrl+V, Shift i Ctrl ze strzałkami | jak w każdym polu tekstowym |
| F7 | ukryj lub pokaż czat |
| `/chatclear` | czyści otwartą zakładkę |

## Działanie

- Wypowiedź idzie jako `SpeechMessage`, a komendy z `/` przez `chatInputSend`. Natywne pole jest otwierane tylko na moment wysłania.
  Nie działają już `/chatlines`, `/chatlimit` i `/chatinputlimit` domyślnego czatu.
- Imię nadawcy pochodzi z `getPlayerName`, więc jest to imię nadane przez gracza albo „Nieznajomy” ([client-scripts.md](client-scripts.md)).
  Wpisane już wiadomości zachowują imię z chwili odebrania.
- Gest zaczyna się przy T i powtarza do końca pisania (`playGesticulation`). Nie ma go przy wyjętej broni, w wodzie, przy używaniu obiektu
  ani gdy postać leży lub nie żyje. Pisać można wtedy normalnie. Rozpoczęty gest nie jest przerywany.
- Podczas pisania widać kursor, a postać nie reaguje na klawisze.
- Zakładka trzyma 200 wiadomości. Przewinięty czat nie skacze na dół, gdy przyjdzie nowa.

Testy: `tests/native-ui/tests/chat.nut`. Niesprawdzone w kliencie: czy Page Down poza pisaniem nie rusza też postacią (w Gothicu bywa klawiszem kroku w bok), czy inni gracze widzą gesty, polskie znaki po wysłaniu i `Ctrl+V`.
