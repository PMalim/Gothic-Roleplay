// Every question to the game. An error of the server comes back as an ApiError with a text to show.
export class ApiError extends Error {
    constructor(message, status) {
        super(message);
        this.status = status;
    }
}

let signedOut = () => {};
export function onSignedOut(handler) { signedOut = handler; }

async function call(path, options) {
    let response;
    try {
        response = await fetch(path, { credentials: "same-origin", ...options });
    } catch {
        throw new ApiError(tr("No connection with the game server."), 0);
    }

    const answer = await response.json().catch(() => ({}));
    if (response.ok) return answer;
    if (response.status === 401 && path !== "/api/login") signedOut();
    throw new ApiError(answer.error || tr`Error ${response.status}`, response.status);
}

export function get(path, query = {}) {
    const text = new URLSearchParams(query).toString();
    return call("/api/" + path + (text ? "?" + text : ""));
}

export function post(path, body = {}) {
    return call("/api/" + path, {
        method: "POST",
        headers: { "Content-Type": "application/json", "X-Requested-With": tr("panel") },
        body: JSON.stringify(body),
    });
}
