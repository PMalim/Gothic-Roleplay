# Jazda konna i walka z siodła

Konia przywołuje `/spawn horse` (także `horse_grey`, `horse_chestnut`, `horse_white`). Podejdź do siodła ze schowaną bronią i naciśnij lewy Ctrl.
Drugi raz: zsiadasz. Awaryjnie `/dismount`.

| Klawisz | Bez broni |
| --- | --- |
| W, Shift + W, lewy Alt + W | stęp, galop, cwał |
| A / D | skręt |
| Q / E / S | odskok w lewo, w prawo, do tyłu |
| Spacja | skok do przodu: około 4,4 m i 0,9 m w górę, potem koń wraca do poprzedniego chodu |
| 1 | dobywa broni białej, jedno- albo dwuręcznej (koń najpierw staje) |
| 2 | wyjmuje łuk (koń najpierw staje) |

Z bronią w ręku steruje sama gra, tak jak pieszo: ruch, celowanie, ciosy, trafienia i obrażenia. Drugi raz ten sam klawisz chowa broń.
Skok, kroki w bok i skradanie są wtedy wyłączone, a własnego konia nie da się wziąć na cel. Najpierw schowaj broń, potem zsiadaj.

### Broń biała

- Przytrzymany atak: cięcia na przemian w prawo i w lewo (`s_1hAttack`, `s_2hAttack`), jeździec pochyla się za ciosem.
- Atak w bok: jedno cięcie w wybraną stronę (`t_1hAttackL`, `t_1hAttackR`).
- Atak w galopie: cięcie w stronę wroga na celu, a bez celu w stronę ostatniego skrętu (`t_1hAttackMove`).
- Parowanie działa tak jak pieszo.

Seria jest trochę szybsza niż u niewyszkolonego na piechotę: około 0,6 s na cios zamiast 0,8 s. Pięści i magię klient chowa.

## Nakładki MDS

`HUMANS_RIDE_BOW.MDS` działa jak `HUMANS_BOWT1.MDS`: ma te same nazwy animacji co `HUMANS.MDS`, tylko w siodle
(`s_BowRun`, `s_BowRunL`, `t_BowRun_2_BowAim`, `c_bow_1`–`9`, `s_BowShoot`, `t_BowReload` i pozostałe). Serwer nakłada ją po wejściu w siodło i zdejmuje na początku zsiadania, bo te dwa ruchy są na stojąco.
Koń dobiera krok do animacji jeźdźca (`player/riding/weapon.nut`): `s_BowRunL` to galop, `s_BowWalkL` stęp, `t_BowJumpB` odskok w tył.

Te same zasady mają animacje broni białej (`melee.template.mds`, wspólny szablon dla 1h i 2h).

Cios w biegu ma w grze jedną nazwę, więc stronę wybiera osobna nakładka: `HUMANS_RIDE_RIGHT` albo `HUMANS_RIDE_LEFT`.
Stronę liczy serwer (`RideRules.SideOf`) i wysyła w `RideStateMessage.Side`; klient nie zmienia jej w trakcie ciosu.

Kolejność ma znaczenie: gra bierze animację z nakładki założonej wcześniej. Dlatego `player/riding/overlays.nut` zdejmuje nakładki wyszkolenia
(`HUMANS_1HST*`, `HUMANS_2HST*`, `HUMANS_BOWT*`), zakłada siodło i oddaje je z powrotem. Inaczej wyszkolony jeździec wstawałby z bronią w ręku.

Jedna nazwa nieznana grze unieważnia całą nakładkę. `names.mjs` sprawdza to przy każdym budowaniu.

Nakładka ma też siedzące `s_Run`, `s_RunL`, `s_WalkL`, obroty i spadanie. Gra wraca do nich przy wyjmowaniu i chowaniu łuku; bez nich jeździec spadał o 65 cm.
Skok jeźdźca zajmuje nazwę `t_Plunder` (lista animacji nie przyjmuje nowych nazw), a skok konia to `S_MOUNT_JUMP`.
Strzała leży wzdłuż ujemnej osi X uchwytu `ZS_RIGHTHAND`; `arrow_hand` w `poses.py` obraca dłoń w kierunku celowania.

## Miejsce konia

Każdy klient sam trzyma konia pod jeźdźcem w każdej klatce. Serwer poprawia miejsce konia dopiero, gdy jeździec stoi od 0,6 s albo koń odbiegł o ponad 2,5 m.
Wcześniejsze poprawki co 70 ms przychodziły spóźnione i mogły cofać biegnącego konia na chwilę.
Klipy `S_MOUNT_*` mają w MDS flagę F, więc koń w powietrzu nie przechodzi w animację spadania.

Modele koni i źródła nakładek nie są w publicznym repozytorium. Leżą w `creature-lab/horse/ride-bow`:

- `poses.py`, `build.py`: pozy i ścieżki ASC (Blender),
- `blade.py`: pozy ciosów, garda, dobywanie i parowanie,
- `HUMANS_RIDE_BOW.template.mds`, `melee.template.mds`, `HUMANS_RIDE_SIDE.template.mds`: lista animacji, warstwy i zdarzenia,
- `build.ps1`: całość aż do `server/gothic-roleplay/resources/RIDE_BOW.VDF`, około minuty,
- `check.mjs`: porównuje warstwy, szkielet i kierunki celowania z animacjami gry,
- `act.ps1`: odgrywa wyjęcie łuku, strzał i schowanie w prywatnej kopii gry i podaje pozycje kości; z `-Melee <broń>` odgrywa ciosy, z `-Leap` mierzy skok,
- `preview.py`, `preview-sword.py`: obrazki póz na koniu.

Skok konia: `creature-lab/horse/horse2/jump.py`, potem `clips.py`, `compile-new.ps1` i `mount-root.mjs`.

Kuszy w siodle jeszcze nie ma.
