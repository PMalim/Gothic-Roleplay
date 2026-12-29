// Refusals of the game use field names from the file. Here they get the names seen in the form.
import { fieldTitle } from "../form/labels.js";
import { ruleTitle } from "../form/ruleWords.js";

export const inWords = message => message.replace(/[„"]([a-zA-Z]+)[”"]/g, (whole, name) => {
    const title = fieldTitle(name) ?? ruleTitle(name);
    return title ? tr`'${title}'` : whole;
});
