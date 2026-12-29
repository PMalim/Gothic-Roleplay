# Zwierzęta farm

Na pastwisku Lobarta, przy Malecie, pasie się sześć owiec. Lewy Ctrl na owcy otwiera jej okno.

## W grze

| co | kto może | skutek |
|---|---|---|
| **Weź ze sobą** | reputacja od 15 albo przyjaciel farmy | owca idzie za graczem, a gdy zostaje w tyle, biegnie. Jeden gracz prowadzi jedną owcę |
| **Puść wolno** | kto ją prowadzi | wraca sama na pastwisko. Tak samo, gdy gracz odejdzie dalej niż 30 m, padnie albo wyjdzie z gry |
| **Nakarm** | każdy, kogo farma nie ma za wroga | rzepa albo jabłko, +1 reputacji. Owca jest znów głodna po 30 minutach. Samo karmienie daje reputację tylko do 30, więc nikogo nie zrobi przyjacielem (od 40) |
| **Zabij** | przyjaciel farmy | mięso, a skóra dla tego, kto umie oprawiać |

Kto nie jest przyjacielem, a zabije albo zrani owcę (z okna lub bronią), tego atakuje cała farma, jeśli ktoś z niej nie śpi i jest do 15 m.
Do tego grzywna 60 złota, −25 u świadka i −12 reputacji. Gdy nikt nie widział, ale gracz tę owcę prowadził, farma traci do niego 10 reputacji.

Owce uciekają przed wilkami, także gdy idą za graczem. Wilki z południa mogą po nie przyjść. Zabita owca wraca po 20 minutach.

## Ustawienia

Stado to wpis w `packs` w `life.json`, jak wilki, tylko z `community`. Każde stado z `community` ma takie okno, więc wystarczy dopisać je dla innej farmy.
Liczby są w `rules.livestock`, w panelu: „Codzienność”.

## Kod

`Life/Rules/LivestockRules.cs` i `Life/Beasts/Herd.cs` to zasady bez serwera, `Gamemode/Life/People/Livestock.cs` i `Windows/LivestockWindow.cs` łączą je z grą.
Za graczem prowadzi drzewo `TREE_SHEEP_FOLLOW` (klucz `herder`). Testy: `Life/LivestockChecks.cs` i `tests/life.nut`.
