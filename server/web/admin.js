"use strict";

const api = "/dou-admin/api/";
const byId = (id) => document.getElementById(id);
let timer = 0;

async function call(path, body) {
  const options = body === undefined ? {} : {
    method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body),
  };
  const response = await fetch(api + path, options);
  const answer = await response.json().catch(() => null);
  if (!response.ok) {
    throw new Error(answer?.error ?? "The server did not answer as expected.");
  }
  return answer;
}

function showError(text) {
  byId("error").textContent = text;
  byId("error").hidden = !text;
}

// Runs an action from a button, with the button off meanwhile.
async function run(button, action) {
  showError("");
  button.disabled = true;
  try {
    await action();
  } catch (error) {
    const cancelled = error.name === "NotAllowedError";
    const known = error.name === "InvalidStateError";
    showError(cancelled ? "The passkey was cancelled or took too long. Try again."
      : known ? "This device already has a passkey here."
      : error.message);
  } finally {
    button.disabled = false;
  }
  await refresh().catch((error) => showError(error.message));
}

async function register() {
  const options = await call("register/begin", {});
  const passkey = await navigator.credentials.create({
    publicKey: PublicKeyCredential.parseCreationOptionsFromJSON(options),
  });
  await call("register/finish", passkey.toJSON());
}

async function login() {
  const options = await call("login/begin", {});
  const passkey = await navigator.credentials.get({
    publicKey: PublicKeyCredential.parseRequestOptionsFromJSON(options),
  });
  await call("login/finish", passkey.toJSON());
}

function duration(seconds) {
  const minutes = Math.floor(seconds / 60);
  const hours = Math.floor(minutes / 60);
  const days = Math.floor(hours / 24);
  return days > 0 ? `${days} d ${hours % 24} h` : hours > 0 ? `${hours} h ${minutes % 60} min` : `${minutes} min`;
}

function size(bytes) {
  return bytes < 1e6 ? `${Math.ceil(bytes / 1e3)} kB` : bytes < 1e9 ? `${(bytes / 1e6).toFixed(1)} MB` : `${(bytes / 1e9).toFixed(1)} GB`;
}

function element(name, text) {
  const made = document.createElement(name);
  made.textContent = text;
  return made;
}

function closeButton(code) {
  const button = element("button", "Close");
  button.setAttribute("aria-label", `Close room ${code}`);
  button.addEventListener("click", () => {
    if (!button.classList.contains("sure")) {
      button.classList.add("sure");
      button.textContent = "Really close?";
      return;
    }
    run(button, () => call(`rooms/${encodeURIComponent(code)}/close`, {}));
  });
  return button;
}

function showStatus(status, passkeys) {
  byId("numbers").replaceChildren(...[
    ["Running for", duration(status.uptimeSeconds)],
    ["Open rooms", `${status.rooms.length} of ${status.maxRooms}`],
    ["Connections", status.connections],
    ["Rooms since start", status.totalRooms],
    ["Traffic since start", size(status.totalBytes)],
  ].map(([name, value]) => {
    const box = document.createElement("div");
    box.append(element("dt", name), element("dd", value));
    return box;
  }));

  const body = byId("rooms").querySelector("tbody");
  const old = new Map([...body.rows].map((row) => [row.dataset.code, row]));
  body.replaceChildren(...status.rooms.map((room) => {
    // An existing row keeps its button, so that a refresh does not undo the first click.
    let row = old.get(room.code);
    if (!row) {
      row = document.createElement("tr");
      row.dataset.code = room.code;
      row.append(element("td", room.code), element("td", ""), element("td", ""), element("td", ""), element("td", ""));
      row.lastChild.append(closeButton(room.code));
    }
    row.cells[1].textContent = duration(room.ageSeconds);
    row.cells[2].textContent = room.hostHere ? room.guests + 1 : "Host is away";
    row.cells[3].textContent = size(room.bytes);
    return row;
  }));
  byId("rooms").hidden = status.rooms.length === 0;
  byId("no-rooms").hidden = status.rooms.length > 0;
  byId("keys").textContent = passkeys === 1
    ? "One passkey is registered. Add another, on a second device, in case you lose this one."
    : `${passkeys} passkeys are registered.`;
}

async function refresh() {
  clearTimeout(timer);
  const state = await call("state");
  for (const part of ["password", "register", "login", "admin"]) {
    byId(part).hidden = part !== state.access;
  }
  byId("logout").hidden = state.access !== "admin";
  if (state.access === "admin") {
    showStatus(state.status, state.passkeys);
    timer = setTimeout(tick, 5000);
  }
}

async function tick() {
  try {
    await refresh();
    showError("");
  } catch {
    showError("The server does not answer. Trying again.");
    timer = setTimeout(tick, 5000);
  }
}

if (!window.PublicKeyCredential) {
  showError("Passkeys do not work here. Open this page with its https address, in an up to date browser.");
}

byId("password-form").addEventListener("submit", (event) => {
  event.preventDefault();
  const field = byId("password-field");
  run(event.submitter ?? event.target.querySelector("button"), async () => {
    const password = field.value;
    field.value = "";
    await call("password", { password });
  });
});
byId("register-first").addEventListener("click", (event) => run(event.target, register));
byId("register-more").addEventListener("click", (event) => run(event.target, register));
byId("login-button").addEventListener("click", (event) => run(event.target, login));
byId("logout").addEventListener("click", (event) => run(event.target, () => call("logout", {})));
refresh().catch((error) => showError(error.message));
