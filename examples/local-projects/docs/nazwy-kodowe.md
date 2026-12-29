# Nazwy kodowe

Wszystko, co sami dodajemy, ma kod jak w grze (`ITMI_GOLD`, `DIA_…`, `MIS_…`): po angielsku, wielkimi literami, z przedrostkiem mówiącym, co to jest.
W panelu nazwa kodowa powstaje sama z wpisanej nazwy: „Nóż rzeźnika” w rzemiośle to `RECIPE_NOZ_RZEZNIKA`. Można ją zmienić przed zapisem.
Wielkość liter nie ma znaczenia przy wyszukiwaniu.

| co | przedrostek | przykład |
|---|---|---|
| dialog | `DIA_<kto>_<o czym>` | `DIA_LOBART_WORK_YES`, wspólny `DIA_FAREWELL` |
| misja | `MIS_` | `MIS_LOBART_TURNIPS` |
| zapamiętany fakt, umiejętność | `FACT_`, `SKILL_` | `FACT_KNOWS_LOBART`, `SKILL_SKINNING` |
| blok zachowań | `NPC_AI_` | `NPC_AI_DEFEND` |
| rutyna | `NPC_ROUTE_` | `NPC_ROUTE_FARM_WORK` |
| drzewo | `TREE_` | `TREE_COMBAT_MELEE` |
| grupa, frakcja | `FAC_` | `FAC_LOBART`, `FAC_KHORINIS` |
| gildia gracza | `GIL_`, jak w grze | `GIL_NONE`, `GIL_BAU`, `GIL_MIL` |
| teren, wizyta bestii | `AREA_`, `VISIT_` | `AREA_LOBART_FIELD_01`, `VISIT_LOBART_WOLVES` |
| miejsce, pole z roślinami | `PLACE_`, `FIELD_` | `PLACE_FARM_BED_01`, `FIELD_LOBART_TURNIPS_01` |
| przepis, stanowisko | `RECIPE_`, `STATION_` | `RECIPE_STEW`, `STATION_ANVIL` |
| bonus | `BONUS_` | `BONUS_RESTED` |
| animacja użycia przedmiotu | `ANI_<schemat MDS>` | `ANI_POTIONFAST` |
| targowisko | `MARKET_` | `MARKET_HILDA` |
| praca, pokój, punkt, stado, napad | `JOB_`, `ROOM_`, `SPOT_`, `PACK_`, `RAID_` | `ROOM_LOBART_BARN`, `RAID_LOBART_BANDITS` |
| pochodzenie i zajęcie z prologu | `HOME_`, `CALLING_` | `HOME_FARM`, `CALLING_SMITH` |
| własna postać | gildia, numer, imię | `bau_5001_mirka` |

Bez zmian zostają nazwy z gry: przedmioty, instancje, zawody (`BAU`, `VLK`…), klucze mieszkańców (`bau_950_lobart`), MDS i animacje.

## Przejście ze starych nazw

- `Storage/old-codes.json`: tabela starych i nowych nazw.
- `Persistence/migrations/018_codes.sql`: dane graczy (gildia, pamięć rozmów, misje, przepisy, relacje, gleba) i wpisy treści w bazie.
- `Storage/Upgrades/OldCodes.cs`: treść zmieniona w panelu pod starymi nazwami, przy wczytaniu.
