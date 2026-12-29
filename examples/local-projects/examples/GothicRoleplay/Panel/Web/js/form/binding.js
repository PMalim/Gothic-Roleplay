// A field of a form knows only get and set. set(undefined) removes the value from the file.
export function bind(target, key, changed) {
    return {
        get: () => target[key],
        set: value => {
            if (value === undefined) delete target[key];
            else target[key] = value;
            changed();
        },
    };
}
