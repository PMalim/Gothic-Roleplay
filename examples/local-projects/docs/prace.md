# Prace: gleba na polach

Pole z `work` w `missions.json` ma stan gleby od 0 do 100. Gracz używa na nim narzędzia z ekwipunku i za kondycję poprawia glebę, a na lepszej glebie zebrane rzeczy szybciej odrastają.
Na razie działa tak pole Lobarta: motyka `ITMI_RAKE`, do kupienia na targowisku Lobarta.

## W grze

1. Stań na polu i użyj motyki. Postać kopie, a na dole ekranu widać stan gleby, tempo wzrostu i pasek rundy.
2. Co 4 s runda zabiera 4 punkty kondycji i dodaje 2 punkty gleby. Kondycja w tym czasie nie wraca.
3. Użycie zamyka ekwipunek, a praca trwa do pierwszej próby ruchu. Wtedy narzędzie i pasek znikają od razu (`player/items/using.nut`).
   Sama kończy się, gdy zabraknie sił, gleba jest najlepsza albo coś przerwie animację. Tak samo działają inne narzędzia i praca przy stanowisku.

Poza polem motyka działa jak dotąd, tylko na pokaz. Gleba jest wspólna: kilku graczy poprawia ją razem i widzi to na bieżąco.

## Liczby

| gleba | tempo wzrostu | rzepa Lobarta (600 s) |
|---|---|---|
| 0 | × 0,5 | 20 min |
| 50 | × 1 | 10 min |
| 100 | × 2 | 5 min |

Pomiędzy tempo zmienia się płynnie. Jak dotąd czas odrastania płynie tylko wtedy, gdy na polu pracuje ktoś z `workers`.

| pole `work` | domyślnie | znaczenie |
|---|---|---|
| `title`, `tool` | — | nazwa na ekranie i narzędzie; wymagane |
| `reach` | 350 | tak daleko (cm) od punktu pola można pracować |
| `seconds`, `stamina`, `gain` | 4, 4, 2 | czas rundy, jej koszt i zysk gleby. Koszt mnoży perk `workCost` |
| `wearPerHour`, `wearPerPiece` | 10, 0,5 | ile gleby ubywa na godzinę i z każdą zebraną sztuką |
| `workersKeep` | 50 | do tego poziomu utrzymują ją pracujący NPC |
| `worstGrowth`, `bestGrowth` | 0,5, 2 | tempo na glebie 0 i 100 |

W panelu: „Misje → Pola do zbierania”, część „Praca graczy”. Pole pokazuje tam też obecny stan gleby.

## Kod

`Missions/Fields/FieldWork.cs` ustawienia, `Missions/Fields/FieldSoil.cs` gleba, `Items/Using/FieldJob.cs` rundy, `Gamemode/World/FieldWorks.cs` łączy je z graczami i wysyła `FieldSoilMessage` (64).
Stan gleby jest w tabeli `field_soil` (migracja 015), zapisywany co minutę i przy zatrzymaniu. Klient: `player/work`.

Za rundę farma płaci (`pay`), a pole może mieć właściciela (`owner`), opis: [zycie.md](zycie.md).
