// The strongest relations, good and bad. The whole list is in the menu window "menu.relations".
CharacterStandingLimit <- 4;

function characterStrongest(rows) {
    local known = rows.filter(@(i, row) row.score != 0);
    known.sort(@(first, second) abs(second.score) <=> abs(first.score));
    return known.len() > CharacterStandingLimit ? known.slice(0, CharacterStandingLimit) : known;
}
