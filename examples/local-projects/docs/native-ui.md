# Natywne UI klienta (bez CEF)

Framework okien i kontrolek w Squirrel dla G2O 0.4.2. Rysuje klasami `Sprite`, `Label` i `ItemRender`
([dokumentacja](https://docs.gothic-online.com/0.4.2/)), teksturami i fontami z Gothica II NK. Gracz pobiera tylko małą paczkę ikon `resources/NPCB_UI.VDF`.
Podgląd w grze: **F8** (`demo/`).

| folder w `server/gothic-roleplay/ui` | co zawiera |
|---|---|
| `ui.xml` | lista skryptów w dobrej kolejności; w `scripts.xml` wystarczy `<import src="ui/ui.xml" />` |
| `core/` | wygląd (`theme`), skala (`screen`), tekst, widoki, baza `UiElement`, mysz, klawiatura, fokus, klatka |
| `layout/` | panel, wiersz, przewijanie, siatka, grupa, zakładki, wiersz formularza |
| `controls/`, `lists/` | kontrolki, po jednej na plik |
| `windows/` | okno, podpowiedź, powiadomienia, okna pytań, menu |
| `view/` | rejestr widoków |
| `demo/` | przykłady: galeria, ekwipunek, HUD (można usunąć z `ui.xml`) |

W innym trybie: skopiuj folder i dodaj import przed skryptami, które go używają. Nowy plik trzeba dopisać do `ui.xml`.

## Widoki

Widok to nazwa i funkcja, która buduje okno. Każdy skrypt może go otworzyć, a podgląd narysować na każdym ekranie.

```squirrel
Ui.view("sklep", function(data) {
    local window = UiWindow({ title = "Sklep", w = "60%", h = "70%", responsive = { small = { w = "96%", h = "92%" } } });
    window.add(UiList({ items = data, flex = 1 }));
    return window;
});
Ui.open("sklep", ["Miecz", "Mikstura"]);   // Ui.toggle(nazwa, dane), Ui.closeView(nazwa), Ui.opened(nazwa) -> okno albo null
```

Zupełnie inny układ na małym ekranie: `Ui.view("sklep", { small = function(data) {...}, large = function(data) {...} })`.
Brakująca klasa bierze najbliższą. Gdy klasa ekranu się zmieni, okno zbuduje się od nowa z danymi z `onRebuild(window)`.

## Rozdzielczości

Wymiary są logiczne: piksele przy 1080p. `Ui.scale` powiększa je na większych ekranach (1440p: 1,33; 4K: 2). Poniżej 1080p
bitmapowy font nie maleje, więc zamiast tego zwęża się układ. Klasa ekranu (`Ui.sizeClass`) zależy od logicznego miejsca:

| klasa | przykłady |
|---|---|
| `small` | 800x600, 1024x768 |
| `medium` | 1280x720, 1366x768, 1600x900 |
| `large` | 1080p, 1440p, 4K, ultrapanoramy |

- **Procenty:** `w = "60%"`, `h = "70%"`: okna od ekranu, dzieci od rodzica.
- **`responsive`:** inne opcje dla klasy ekranu, na każdej kontrolce, np. `{ small = { visible = false } }`.
- **`UiGrid({ columns = 8, minColumn = 68 })`:** na wąskim ekranie ma mniej kolumn.
- **`UiRow({ wrap = true })`** przenosi nadmiar do następnej linii, a **`stackBelow = 440`** układa dzieci pod sobą, gdy wiersz jest węższy.
  `uiField` robi to sam: podpis przechodzi nad pole.
- **Kolumny listy:** `{ title = "Stan", w = 90, from = 200 }` znika, gdy lista jest węższa niż 200.
- **Brak wysokości:** najpierw maleją listy, panele i zakładki, potem zawartość zaczyna się przewijać. Okno nigdy nie wychodzi poza ekran.
- **HUD:** `anchor = "bottom-left"`, a `x` i `y` to odstęp od krawędzi. `safe = true` trzyma okno w środkowych 16:9.
- **Przesunięte okno** zostaje w tym samym miejscu proporcjonalnie po zmianie rozdzielczości. Z `id` (widoki mają je same) gra je pamięta.
- **Skala gracza:** `Ui.setUserScale(1.25)` (0,75 - 2), zapisywana na jego komputerze. Zawsze zostaje co najmniej 800x600 logicznych pikseli.

### Podgląd na różnych ekranach

W grze: F8, zakładka *Ekran*, albo `Ui.preview(1024, 768)` w skrypcie; `Ui.preview()` wraca do prawdziwego ekranu.

Bez gry, wszystkie widoki naraz w 10 rozdzielczościach:

```
node tests/native-ui/preview.js <folder serwera G2O> <folder Gothica> [moj-widok.nut ...]
```

Potem otwórz `build/ui-preview/index.html`. Tekstury i litery pochodzą z podanej instalacji, a modele przedmiotów są zastąpione ramką.
Widok, który potrzebuje danych, powinien znieść `data = null`, bo tak otwiera go podgląd.

## Przykład

```squirrel
local name = UiInput({ placeholder = uiPl("wpisz imię"), maxLength = 24 });
local guild = UiDropdown({ items = [{ text = "Najemnicy", value = "SLD" }, { text = "Paladyni", value = "PAL" }], selected = 0 });

local window = UiWindow({ title = uiPl("Postać"), w = 420 });
window.add(uiField(uiPl("Imię"), name));
window.add(uiField("Gildia", guild));
window.add(UiButton({ text = "Zapisz", primary = true, onClick = function(button) {
    CSharpProtocol.send(SaveHeroMessage(name.text, guild.value()));   // rekord [Message] z Messages.cs
    window.close();
} }));
window.show();
```

`close()` niszczy okno, więc wartości kontrolek czytaj przed nim. `hide()` tylko chowa: potem można znowu `show()`.

## Kontrolki

Opcje podaje się tabelą w konstruktorze; nieznana nazwa zgłasza błąd. Zmiana później: `control.set({ text = "...", enabled = false })`
albo metody z tabeli (same `control.text = ...` nie odświeża ekranu).

| klasa | opcje | zdarzenia i metody |
|---|---|---|
| `UiWindow` | `title`, `id`, `w`, `h` (0 = z zawartości), `anchor`, `x`, `y`, `safe`, `minW`, `minH`, `movable`, `closable`, `resizable`, `modal`, `capture` | `onClose(window)`; `show`, `hide`, `close`, `toFront` |
| `UiPanel` | `padding`, `gap`, `scroll` (`"auto"`, `"always"`, `"none"`) | dzieci w kolumnie; `add`, `clear` |
| `UiRow` | `wrap`, `stackBelow` | dzieci w wierszu |
| `UiGrid` | `columns`, `minColumn` | siatka |
| `UiGroup` | `title`, `collapsible`, `open` | ramka z tytułem; `onToggle(group, open)` |
| `UiSpacer` | `flex` | puste miejsce |
| `UiScroll` | `h` | kolumna z przewijaniem |
| `UiTabs` | `selected` | `page("Nazwa")` zwraca panel; `onChange(tabs, index)`; `select` |
| `UiText` | `text`, `wrap`, `align`, `font`, `color` | |
| `UiButton` | `text`, `icon` (tekstura), `primary` (naciska go Enter) | `onClick(button)` |
| `UiInput` | `text`, `placeholder`, `maxLength`, `password`, `filter` (`"int"`, `"number"`, funkcja) | `onChange(input, text)`, `onSubmit(input, text)`; `setText`, `number` |
| `UiDropdown` | `items` (napisy albo `{ text, value }`), `selected`, `placeholder`, `rows` | `onChange(dropdown, index)`; `value`, `select`, `selectValue`, `setItems` |
| `UiNumber` | `value`, `min`, `max`, `step` | `onChange(number, value)`; `setValue` |
| `UiTextArea` | jak `UiInput` oraz `rows` | `onSubmit`: Ctrl+Enter |
| `UiCombo` | `items`, `rows`, `text` | pole z podpowiedziami; `onPick(combo, item)`, `onChange(combo, text)` |
| `UiMultiDropdown` | `items`, `chosen` (indeksy) | `onChange(dropdown, chosen)`; `values` |
| `UiRadio` | `items`, `selected` | `onChange(radio, index)`; `value` |
| `UiKeyBind` | `value` (KEY_*, -1 = brak) | `onChange(keybind, code)`; nazwa klawisza: `uiKeyName(code)` |
| `UiColor` | `value` (`[r, g, b]`) | `onChange(color, rgb)` |
| `UiCheckbox`, `UiSwitch` | `text`, `checked`, `group` | `onChange(checkbox, checked)`; `setChecked` |
| `UiSlider` | `min`, `max`, `step`, `value`, `textFor` | `onChange(slider, value)`; `setValue` |
| `UiList` | `items`, `columns` (`[{ title, w }]`), `rows`, `selected` | `onSelect(list, index)`, `onActivate(list, index)`; `setItems`, `value` |
| `UiLog` | `limit`, `quiet` (bez paska i zaznaczenia) | dziennik z zawijaniem, zaznaczanie myszą; `append(tekst, kolor, nagłówek, kolor nagłówka)`, `selection`, `selectAll`, `deselect`, `scrollBy`, `toBottom`, `wipe` |
| `UiTree` | `nodes` (`[{ text, open, children }]`), `rows` | `onSelect`, `onActivate`, `onToggle(tree, node)`; `setNodes` |
| `UiProgress` | `value`, `max`, `text`, `file` | `setValue` |
| `UiItem` | `instance`, `amount`, `selected`, `marked` (złoty znacznik) | `onClick(item)` |
| `UiFlatItem` | jak `UiItem` oraz `badge` (napis w rogu) | `onClick(item)` |
| `UiFlatButton` | `text` albo `icon`, `active` | `onClick(button)` |
| `UiFlatTab` | `text`, `icon`, `active`: zakładka z ikoną | `onClick(tab)` |
| `UiMeter` | `value`, `max`, `color`: cienki pasek bez napisu | |
| `UiOrnament` | `mark`, `markSize` | cienka linia, opcjonalnie ze znakiem w środku |
| `UiImage`, `UiSeparator` | `file`, `uv`, `color`, `aspect` | `onClick(image)` |

Każda ma też `w`, `h`, `flex`, `visible`, `enabled`, `tooltip`, `tag`.

Gotowe okna: `Ui.alert(tytuł, tekst)`, `Ui.confirm(tytuł, tekst, onYes, onNo)`, `Ui.prompt(tytuł, tekst, onOk, opcjePola)`,
`Ui.toast(tekst, ms)`, `Ui.menu(items, onPick)` (menu przy kursorze). Esc albo X w `confirm` zamyka okno bez wywołania `onNo`.

## Układ

- `w` w wierszu: liczba = stała, `-1` = własna szerokość kontrolki, `0` = wolne miejsce dzielone według `flex`.
- `flex` w kolumnie: kontrolka zabiera wolną wysokość (lista w oknie z `resizable`).
- Cały serwer ma jeden wygląd: gładkie ciemne tło bez wzoru (`texPanel`, `flatPanel`) i cienka ramka. Tekst ma trzy kolory: złoty (tytuł, wybrane), jasny (treść), szary (podpowiedź); bez ozdobnych ikon. `frame()` daje tło okna, `field()` pole kontrolki; kolory zwykłych kontrolek to te same `flat*`.
- Kolory, tekstury i odstępy: `UiTheme`. Kolor podmieniaj na nową tablicę (`UiTheme.accent = [r, g, b, a]`), nie edytuj starej.

### Wielkość tekstu

Gra (SystemPack, `Scale`) sama powiększa fonty na dużych ekranach. `uiFontScale(font)` mierzy próbkę tekstu i dzieli przez jej
szerokość bez skalowania, więc napis rośnie razem z oknem, a nie podwójnie. Kontrolki rysują tekst przez `uiFontScale`, nie `Ui.scale`.

### Płaski styl

Ciemne panele z cienką ramką, jak w ekwipunku: okno z `frameless = true` nie rysuje własnego tła, a w środku stoją `UiCard`
(panel z tłem i ramką), `UiFlatItem`, `UiFlatButton`, `UiOrnament` i pola z `flat = true`. Kolory to `UiTheme.flat*`.

Ikony opisują pliki w `tools/ui-textures`: `icons.js` (ogólne), `bonuses.js` (bonusy), `daytime.js` (widnokrąg), `chat.js` (medaliony czatu: kaptur, róg, maska), `orbs.js` (kule życia, many i kondycji); siatka 64 × 64. Po zmianie uruchom `node tools/ui-textures/build.js`, co zapisze
`server/gothic-roleplay/resources/NPCB_UI.VDF`, i dopisz nazwę do `UiTheme`. Zmieniona paczka wymaga restartu serwera i klienta.

## Klawiatura, mysz i inne skrypty

- Okno z `capture = true` (domyślnie) włącza kursor i wyłącza sterowanie grą. `capture = false` to panel HUD.
- Tab / Shift+Tab, Enter, spacja, strzałki, Esc (lista, potem fokus pola, potem okno).
- Pole: Shift + strzałki, Ctrl + strzałki, Ctrl+A / C / X / V, dwuklik zaznacza wszystko.
- Skrypt z własnym klawiszem niech najpierw sprawdzi `Ui.isOpen()` (jest okno) albo `Ui.typing()` (gracz pisze w polu).
  Domyślny czat jest obsłużony: podczas pisania T go nie otwiera.
- Gdy skrypt otwiera okno klawiszem, którego używa też UI (np. Tab), niech zaraz potem wywoła `Ui.holdKey(key)`.
  Bez tego trzymany klawisz zadziała drugi raz, już w nowym oknie.
- Przed otwarciem strony CEF wywołaj `Ui.closeAll()` (tak robi `npc/editor`), bo kursor może mieć tylko jeden z nich.

## Pamięć

Squirrel w G2O zwalnia obiekt, gdy zniknie ostatnia referencja, a `Sprite` i `Label` znikają z ekranu razem ze swoim obiektem.
Framework trzyma mocno tylko w dół: `Ui.windows` → okno → dzieci → widoki. `parent`, `Ui.focus`, `Ui.hover`, `Ui.grabbed` i właściciel
listy rozwijanej to słabe referencje (`weakref`).

- `window.close()` (także X, Esc i `Ui.closeAll()`) niszczy całe drzewo: zwalnia widoki, odpina callbacki, `tag`, `items` i filtry.
  Callback może więc trzymać okno, w którym siedzi jego przycisk.
- Okno po `hide()` żyje, dopóki masz do niego referencję. Gdy nie będzie już potrzebne, wywołaj `close()`: callback, który
  łapie własne okno, tworzy cykl i samo porzucenie zmiennej go nie zwolni.
- Okno w zmiennej globalnej wyzeruj w `onClose` albo używaj `Ui.opened(nazwa)`, które trzyma tylko słabą referencję.
- Pojedynczą kontrolkę usuwa `control.destroy()`, a zawartość panelu `panel.clear()`. `detach()` tylko ją odpina.
- Własna kontrolka tworzy widoki przez `box()` i `glyphs()`, a dodatkowe referencje czyści w `dropReferences()`.

## Kodowanie

Gra używa windows-1250. Napisy z polskimi znakami w pliku `.nut` zapisanym w UTF-8 przepuszczaj przez `uiPl("...")`.
Tekstów z serwera C# i z pól `UiInput` nie, bo są już w windows-1250.

## Ekwipunek gracza

Widok `player.inventory`, folder `server/gothic-roleplay/client/player/inventory`. Układ wszystkich skryptów i struktura graczy: [client-scripts.md](client-scripts.md).

| plik lub folder | co robi |
|---|---|
| `items/` | czyta `getEq()`: kategorie (`groups`), opis i liczby (`stats`), lista przedmiotów (`entries`) |
| `actions/` | użycie, zakładanie, zdejmowanie, prośba o wyrzucenie (`actions`) |
| `window/` | części okna: ikony z boku (`side`), sloty 1–9 (`slots`), cechy (`attributes`), siatka (`grid`), karta (`card`); łączy je `view` |
| `window/worn.nut` | założone rzeczy wokół otwartej ramki, w której widać bohatera |
| `window/camera.nut` | kamera stojąca przed bohaterem, dopóki ekwipunek jest otwarty |
| `inventory.nut` | wyłączenie ekwipunku z gry, klawisz, odświeżanie |

- G2O rysuje w oknach tylko modele przedmiotów, więc bohatera pokazuje kamera przez ramkę bez tła. Odległość i przesunięcie liczone są z pola widzenia i miejsca ramki na ekranie. Gdy przed twarzą jest ściana, kamera szuka wolnej strony, a gdy ściany są wokół, podchodzi bliżej. Przeciąganie w ramce obraca kamerę, nie bohatera. Z bronią w ręku, w siodle i po otrzymaniu ciosu kamera wraca do gry, a ramka dostaje ciemne tło.
- Ramkę okien rysuje `UiGilt` (`ui/core/drawing/gilt.nut`). `UiRoomyScale` (1.15) powiększa interfejs na ekranach klasy `large`.
- Podgląd (`tests/native-ui/preview.js`) rysuje przedmioty i bohatera z modeli gry (`models.js`).
- Ekwipunek z gry jest wyłączony przez `disableLogicalKey(GAME_INVENTORY, true)`, a `onOpenInventory` jest anulowane.
  Wyjątek: skrzynie i ciała, bo korzystają z tego samego zdarzenia.
- Okno otwiera klawisz ekwipunku ustawiony w opcjach gry (`getLogicalKeyBinding`).
- Otwarte okno porównuje się z `getEq()` co 200 ms. Trzyma zwykłe tabele, a obiekt `Item` pobiera dopiero przy akcji.
- Płomień na przedmiocie znaczy „założone”, a cyfra to klawisz, pod którym ma go gra. Sloty 1–9 opisuje [client-scripts.md](client-scripts.md).
- Obrażenia, ochrona i wymagania są przy ikonach na karcie, więc ich wiersze z opisu Gothica są pomijane.
- Klient G2O nie ma funkcji wyrzucania. `InventoryDropMessage` prosi serwer, a ten zabiera przedmiot i kładzie go 90 cm przed graczem.
- Serwer G2O nie zna ekwipunku klienta. `ItemLedger` liczy więc, ile sztuk serwer wydał i ile gracz podniósł, i nie pozwala
  wyrzucić więcej. Zjedzonych sztuk nie odejmuje, więc zmodyfikowany klient może wyrzucić także je.
  Przedmioty dawane w innym miejscu trybu trzeba dopisać przez `ledger.Add`. Po przeładowaniu trybu w locie gracze, którzy
  już grają, nie są sprawdzani do ponownego wejścia.
- Przedmioty na start: `startItems` w `behaviors/settings.json` (`female` to zamiennik dla kobiety). Dostaje się je tylko przy pierwszym wejściu.

## Wygląd okien

Kolory `flat*` i nazwy tekstur są w `ui/core/theme.nut`. `UiCard` ma gładkie ciemne tło i cienką ramkę.
Pola rysowane bez karty pod spodem: `solid = true`.
Tekstury robi `node tools/ui-textures/build.js`: kształty w `icons.js`, `bonuses.js` i `daytime.js`, tło w `panel.js`.

## Ograniczenia

- Fonty Gothica nie mają części znaków ASCII, np. `*` (rysuje się jako nic), dlatego hasło jest maskowane literą `x`.
- Napisów nie da się przyciąć w połowie, więc panele przewijają się o całe linie kontrolek.

## Testy bez gry

```
node tests/native-ui/run.js <folder serwera G2O 0.4.2> [folder Gothica]
```

Skrypty UI działają w Squirrel tymczasowych kopii serwera, z atrapami API klienta (`stubs.nut`). Zestawy z `tests/` idą równolegle:
zachowanie, nowe kontrolki, rozdzielczości (wszystkie widoki na 7 ekranach w 4 skalach: nic nie wystaje) i pamięć (po zamknięciu nie żyje
żaden widok ani element). Sprawdzone 2026-12-24: 351 sprawdzeń oraz start całego trybu z tymi skryptami.

**Niesprawdzone w kliencie:** rysowanie i kolejność warstw, wycinanie ramki przez `setUV`, kody znaków z `onKeyInput` dla polskich liter,
`Ctrl+V`, powtarzanie klawiszy, blokada menu gry po Esc, `ItemRender` w slotach, wygląd fontu w skali innej niż 1 i `LocalStorage`.

## Portrety głów

`node tools/ui-textures/heads.js "<katalog Gothic II>"` rysuje każdą głowę z kreatora postaci (modele MMB z `Anims.vdf`) z każdą pasującą twarzą i zapisuje `resources/NPCB_HEADS.VDF` (954 obrazki 64 × 64, około 2 MB). Kąt, światło i tło są w `head-render.js`, odczyt modelu w `head-mesh.js`. Po dodaniu głów w `LookCatalog.cs` dopisz je w `heads.js` i w `player/people/list/rows.nut`.
