# Handel między graczami

1. Ctrl na graczu → **Handel**. Druga osoba dostaje pytanie u góry ekranu z twarzą i imieniem, pod jakim zna pytającego.
2. **Y** to zgoda, **N** odmowa. Pytanie nie zabiera myszy ani ruchu i znika po 30 s. Zgodzić się można też przez Ctrl na pytającym → „Przyjmij handel”.
3. Obu graczom otwiera się okno. U góry są twarze, zgody, złoto i rzeczy obu stron, na dole własny ekwipunek.
4. Rzecz dodaje się przyciskiem „Dodaj” (dowolna liczba) albo dwuklikiem (jedna sztuka). Klik w swojej ofercie ją zabiera. Złoto ma własne pole: „Daj złoto” ustawia całą kwotę.
5. Gdy obie strony się zgodzą, wszystko zmienia właściciela naraz.

## Zasady

- Każda zmiana oferty cofa obie zgody. Zgoda dotyczy wersji oferty, którą gracz widział, więc podmiana w ostatniej chwili nic nie daje. Okno ostrzega, gdy druga strona zmieniła ofertę po zgodzie.
- Można dać coś za nic, ale nie nic za nic.
- Handel kończy się, gdy ktoś odejdzie dalej niż 5 m, straci przytomność, wyjdzie z gry albo zamknie okno. Nikt wtedy nic nie traci.
- Założonych rzeczy nie ma na liście. Najwyżej 24 rodzaje rzeczy w jednej ofercie.
- Po odmowie albo braku odpowiedzi tej samej osoby nie można pytać przez 20 s.
- Każda wymiana jest w logu serwera i w dzienniczku gracza w panelu.

## Kod

`Life/Property/Exchange.cs` (oferty i zgody), `Life/Property/TradeInvites.cs` (zaproszenia), `Gamemode/Life/People/PlayerTrades.cs` (przebieg), `Messages/ExchangeMessages.cs`, klient `client/player/exchange`.
Testy: `CityChecks.cs` i `tests/native-ui/tests/exchange.nut`.
