# Konta i postacie

Po połączeniu gracz trafia do przedsionka: stoi sam w swoim wirtualnym świecie, inni go nie widzą, NPC na niego nie reagują, a czat jest schowany.
Do świata wchodzi dopiero po zalogowaniu i wybraniu postaci. Konta działają tylko z bazą danych; bez niej każdy wchodzi od razu, jak dawniej.
Świat wczytuje się raz, przy łączeniu: `MoveToWorld` w `Gamemode.cs` ustawia go tylko wtedy, gdy gracz jest w innym (samo `setPlayerWorld` wczytuje świat od nowa nawet bez zmiany).
W tle logowania, rejestracji i kodu kamera leci w kółko nad Khorinis. Trasę (`lobby/scene/flight-path.nut`) układa `node tools/lobby-flight/build.js` z punktów `PLACES`
i pilnuje wysokości nad terenem, a prędkość i pochylenie są w `lobby/scene/flight.nut`.
Przy wyborze postaci i w kreatorze kamera wisi nad jeziorkiem z dwoma wodospadami. Miejsce, wysokość i kierunek są w `lobby/scene/place.nut` (`LobbyPlace`).
Kamera patrzy na to miejsce, nie na ciało, a postać co klatkę wraca w ten sam punkt z wyłączoną fizyką, więc nic nie skacze. Po **Graj** o pozycji decyduje już serwer.
Napisy G2O z łączenia czyści `clearMultiplayerMessages` na początku lobby.

## Dla gracza

1. **Konto.** Login (3–20 znaków) i hasło (co najmniej 8). Gra pamięta login. Po zaznaczeniu **Zapamiętaj mnie** następnym razem loguje od razu i pokazuje listę postaci.
2. **Kod odzyskiwania.** Pokazuje się raz, po założeniu konta. Bez niego nie da się samemu zmienić zapomnianego hasła. Po użyciu gracz dostaje nowy.
3. **Postacie.** Do 4 na konto. Każda ma własne rzeczy, relacje, misje, gildię i miejsce w świecie.
4. **Kreator.** Imię i płeć, wzrost i budowa, cera, kształt głowy i twarz (wybór z obrazków głów, `tools/ui-textures/heads.js`). Postać widać od razu; mysz ją obraca, kółko przybliża.
5. **Prolog.** Nowa postać ogląda scenę i wybiera pochodzenie, opis: [prolog.md](prolog.md).

Postać sprzed kont przypisuje się sama przy pierwszym logowaniu z tego samego komputera i nicku. Ma swoje dawne imię, a wygląd wybiera się raz.

Zgubione hasło i kod: panel → **Gracze** → znane postacie → **Kod do hasła**. Nowy kod przekazuje się graczowi, hasło ustala on sam.

**Wyloguj** jest w menu Esc i na liście postaci. Z gry wraca do logowania bez rozłączania: `Gamemode/Accounts/WorldLeaving.cs` zapisuje postać,
zabiera z gracza jej przedmioty i premie i zapomina token. Martwy gracz musi poczekać na odrodzenie.

## Co się zapisuje

Cały ekwipunek i rzeczy założone: broń, strój, pas, amulet, pierścienie oraz runy i zwoje na swoich klawiszach. Rzeczy na start daje prolog,
a gdy jest wyłączony, `startItems`; tylko raz, przy pierwszym wejściu. `female` w `startItems` to zamiennik dla kobiety, np. suknia.

## Bezpieczeństwo

- Klient wysyła skrót SHA-256 z loginu i hasła, a serwer trzyma z niego PBKDF2 z solą. Samego hasła nie zna ani serwer, ani baza.
- „Zapamiętaj mnie” nie zapisuje hasła. Serwer daje grze losowy token (`account_token` trzyma jego SHA-256), który leży w `LocalStorage` gry.
  Przestaje działać po wylogowaniu, zmianie hasła i 90 dniach bez logowania. Kto ma dostęp do tego komputera, może się nim zalogować.
- Połączenie G2O nie jest szyfrowanym kanałem jak HTTPS. Kto podsłucha sieć, może przejąć skrót i zalogować się nim do tej gry,
  więc nie warto używać hasła z innego miejsca.
- Pięć złych haseł do jednego konta albo dwadzieścia z jednego adresu wymaga odczekania. Bany działają także na konto i postać.

## Kod

| gdzie | rola |
|---|---|
| `Accounts/` | zasady loginu i haseł, limit prób, stan gracza w przedsionku |
| `Players/Looks/LookCatalog.cs` | dostępne głowy, karnacje, twarze i granice sylwetki; klient dostaje tę listę od serwera |
| `Players/GearSlots.cs`, `Players/PlayerInventory.cs` | odczyt i zakładanie rzeczy |
| `Gamemode/Accounts/` | przedsionek, formularze konta i postaci, wejście do świata |
| `Persistence/Accounts/` | SQL kont i postaci; tabele w `migrations/008_accounts.sql` |
| `server/gothic-roleplay/client/lobby/` | klient: `scene` (kamera i podgląd), `window` (logowanie, kod, lista), `creator` (kroki kreatora) |

Nowy krok kreatora to klasa z polami `title`, `shot` (`body` albo `face`) i funkcją `build(panel, creator)`, dopisana do `LobbySteps`.

Komunikaty 39–47 i 55 są w `Messages/AccountMessages.cs`. Serwer sprawdza każdy wygląd według `LookCatalog`, więc klient nie wymyśli własnego.
