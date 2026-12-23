"use strict";

const api = "/dou-admin/api/";
const byId = (id) => document.getElementById(id);
let timer = 0;
let statisticsAge = 0;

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
    console.error(error);
    showError(cancelled ? `The browser stopped the passkey. It was cancelled, took too long or is not allowed here. (${error.message})`
      : known ? "This device already has a passkey here."
      : error instanceof DOMException ? `${error.message} (${error.name})`
      : error.message);
  } finally {
    button.disabled = false;
  }
  await refresh().catch((error) => showError(error.message));
}

// What PublicKeyCredential.parse...OptionsFromJSON() returns, which older browsers do not have.
function fromJSON(options) {
  const bytes = (text) => Uint8Array.from(atob(text.replace(/-/g, "+").replace(/_/g, "/")), (character) => character.charCodeAt(0));
  const parsed = { ...options, challenge: bytes(options.challenge) };
  if (options.user) {
    parsed.user = { ...options.user, id: bytes(options.user.id) };
  }
  for (const list of ["excludeCredentials", "allowCredentials"]) {
    if (options[list]) {
      parsed[list] = options[list].map((known) => ({ ...known, id: bytes(known.id) }));
    }
  }
  return parsed;
}

// What passkey.toJSON() returns. Some password managers put in a passkey of their own, where that
// function is missing or fails.
function toJSON(passkey) {
  const text = (buffer) => btoa(String.fromCharCode(...new Uint8Array(buffer)))
    .replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "");
  const response = {};
  for (const name of ["clientDataJSON", "attestationObject", "authenticatorData", "signature", "userHandle"]) {
    if (passkey.response[name]) {
      response[name] = text(passkey.response[name]);
    }
  }
  return { id: passkey.id, rawId: text(passkey.rawId), type: passkey.type, response, clientExtensionResults: {} };
}

async function register() {
  const options = await call("register/begin", {});
  const passkey = await navigator.credentials.create({
    publicKey: fromJSON(options),
  });
  await call("register/finish", toJSON(passkey));
}

async function login() {
  const options = await call("login/begin", {});
  const passkey = await navigator.credentials.get({
    publicKey: fromJSON(options),
  });
  await call("login/finish", toJSON(passkey));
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

function tiles(numbers) {
  return numbers.map(([name, value]) => {
    const box = document.createElement("div");
    box.append(element("dt", name), element("dd", value));
    return box;
  });
}

// One line per player. The server knows an IPv6 address only as the network of the home.
function participantLines(participants) {
  return participants.map((player) =>
    element("div", `${player.host ? "Host" : "Guest"}: ${countryName(player.country)}, ${player.ip}`));
}

function showStatus(status, passkeys) {
  byId("numbers").replaceChildren(...tiles([
    ["Running for", duration(status.uptimeSeconds)],
    ["Open rooms", `${status.rooms.length} of ${status.maxRooms}`],
    ["Connections", status.connections],
    ["Rooms since start", status.totalRooms],
    ["Traffic since start", size(status.totalBytes)],
  ]));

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
    row.cells[2].replaceChildren(...(room.hostHere ? [] : [element("div", "Host is away")]), ...participantLines(room.participants));
    row.cells[3].textContent = size(room.bytes);
    return row;
  }));
  byId("rooms").hidden = status.rooms.length === 0;
  byId("no-rooms").hidden = status.rooms.length > 0;
  byId("keys").textContent = passkeys === 1
    ? "One passkey is registered. Add another, on a second device, in case you lose this one."
    : `${passkeys} passkeys are registered.`;
}

// Turns ids such as ua_rifleman and twin-ledges into something to read.
function pretty(id) {
  const text = id.replace(/^ua_/, "Ukrainian ").replace(/^ru_/, "Russian ").replace(/[_-]/g, " ");
  return text.charAt(0).toUpperCase() + text.slice(1);
}

const gameNames = { sandbreaker: "Sandbreaker", ukraine: "Defence of Ukraine" };
const gameName = (id) => gameNames[id] ?? pretty(id);
const endings = {
  won: "Somebody won", draw: "Draw", left: "Host left early", desync: "Stopped by a sync error", cut: "Host disappeared",
};
const countryNames = new Intl.DisplayNames(["en"], { type: "region" });

function countryName(code) {
  try {
    return code ? countryNames.of(code) : "Unknown";
  } catch {
    return code;
  }
}

function setupName(setup) {
  const [people, computers] = setup.split("+").map(Number);
  const seats = [`${people} ${people === 1 ? "person" : "people"}`];
  if (computers > 0) {
    seats.push(`${computers} computer${computers === 1 ? "" : "s"}`);
  }
  return seats.join(", ");
}

function card(title, ...content) {
  const made = document.createElement("div");
  made.className = "card";
  made.append(element("h3", title), ...content);
  return made;
}

function table(heads, rows) {
  const made = document.createElement("table");
  const head = made.createTHead().insertRow();
  head.append(...heads.map((text) => element("th", text)));
  const body = made.createTBody();
  for (const cells of rows) {
    body.insertRow().append(...cells.map((cell) => cell instanceof Node ? cell : element("td", cell)));
  }
  return made;
}

// A table with a bar per row. The first number decides the length.
function ranking(title, heads, rows, most = 10) {
  const largest = Math.max(...rows.map((row) => row[1]));
  const list = table([heads[0], "", ...heads.slice(1)], rows.slice(0, most).map(([name, ...values]) => {
    const bar = document.createElement("td");
    bar.className = "bar";
    const fill = bar.appendChild(document.createElement("i"));
    fill.style.width = `${100 * values[0] / largest}%`;
    return [name, bar, ...values];
  }));
  const hidden = rows.length - most;
  return card(title, list, ...(hidden > 0 ? [element("p", `And ${hidden} more.`)] : []));
}

function periodName(period) {
  const monthly = period.length === 7;
  return new Date(monthly ? `${period}-01` : period).toLocaleDateString("en-GB", {
    timeZone: "UTC", month: "short", ...(monthly ? { year: "numeric" } : { day: "numeric" }),
  });
}

function overTime(periods) {
  const matches = (number) => `${number} match${number === 1 ? "" : "es"}`;
  const largest = Math.max(...periods.map((item) => item.count));
  const best = periods.find((item) => item.count === largest);
  const summary = `Most: ${matches(largest)}, ${periodName(best.period)}`;
  const readout = element("p", summary);
  readout.className = "readout";
  const columns = document.createElement("div");
  columns.className = "columns";
  columns.append(...periods.map((item) => {
    const column = document.createElement("span");
    column.tabIndex = 0;
    column.setAttribute("role", "img");
    const text = `${matches(item.count)}, ${periodName(item.period)}`;
    column.setAttribute("aria-label", text);
    if (item.count > 0) {
      column.appendChild(document.createElement("i")).style.height = `${100 * item.count / largest}%`;
    }
    for (const event of ["pointerenter", "focus"]) {
      column.addEventListener(event, () => { readout.textContent = text; });
    }
    for (const event of ["pointerleave", "blur"]) {
      column.addEventListener(event, () => { readout.textContent = summary; });
    }
    return column;
  }));
  const ends = document.createElement("div");
  ends.className = "ends";
  ends.append(element("span", periodName(periods[0].period)), element("span", periodName(periods.at(-1).period)));
  const details = document.createElement("details");
  details.append(element("summary", "Show as a table"),
    table(["When", "Matches"], periods.filter((item) => item.count > 0).map((item) => [periodName(item.period), item.count])));
  return card("Matches over time", readout, columns, ends, details);
}

function whereFrom(match) {
  const cell = document.createElement("td");
  cell.append(...(match.participants?.length > 0 ? participantLines(match.participants)
    : [[...new Set(match.countries)].map(countryName).join(", ")]));
  return cell;
}

function recentTable(matches) {
  const holder = document.createElement("div");
  holder.className = "table";
  holder.append(table(["Started", "Map", "From", "Sides", "Length", "Ended"], matches.map((match) => [
    new Date(match.started).toLocaleString("en-GB", { dateStyle: "medium", timeStyle: "short" }),
    pretty(match.map),
    whereFrom(match),
    match.seats.map((seat) => seat.who === "human" ? pretty(seat.faction) : `${pretty(seat.faction)} (${seat.who} computer)`).join(", "),
    duration(match.seconds),
    endings[match.end] ?? match.end,
  ])));
  return holder;
}

function showGames(games) {
  const select = byId("game");
  const known = new Set([...select.options].map((option) => option.value));
  for (const { name } of games.filter((game) => !known.has(game.name))) {
    select.append(new Option(gameName(name), name));
  }
}

async function refreshStatistics() {
  statisticsAge = Date.now();
  const place = byId("statistics");
  place.classList.add("busy");
  try {
    const query = new URLSearchParams({ days: byId("days").value, game: byId("game").value });
    const data = await call(`statistics?${query}`);
    showGames(data.games);
    if (data.matches === 0) {
      place.replaceChildren(element("p", "No matches in this period."));
      return;
    }
    const numbers = document.createElement("dl");
    numbers.append(...tiles([
      ["Matches", data.matches], ["Average length", duration(data.averageSeconds)], ["Players per match", (data.players / data.matches).toFixed(1)],
    ]));
    // The games have units with the same names, so those are only shown for one game at a time.
    const both = byId("game").value === "" && data.games.length > 1;
    const pair = document.createElement("div");
    pair.className = "pair";
    pair.append(
      ...(both ? [ranking("Games", ["Game", "Matches"], data.games.map((item) => [gameName(item.name), item.count]))] : []),
      ranking("Where players are", ["Country", "Players"], data.countries.map((item) => [countryName(item.name), item.count])),
      ranking("Maps", ["Map", "Matches", "Average"], data.maps.map((item) => [pretty(item.name), item.count, item.averageSeconds ? duration(item.averageSeconds) : "–"])),
      ranking("Sides people choose", ["Side", "Chosen", "Won"], data.factions.map((item) =>
        [pretty(item.name), item.picked, item.decided ? `${Math.round(100 * item.won / item.decided)} %` : "–"])),
      ranking("Players in a match", ["Players", "Matches"], data.setups.map((item) => [setupName(item.name), item.count])),
      ranking("How matches end", ["Ending", "Matches"], data.endings.map((item) => [endings[item.name] ?? item.name, item.count])),
      ...(both ? [card("Units built", element("p", "Choose one of the games above to see its units."))]
        : data.units.length > 0 ? [ranking("Units built", ["Unit", "Built"], data.units.map((item) => [pretty(item.name), item.count]), 15)] : []),
    );
    place.replaceChildren(numbers, overTime(data.periods), pair, element("h3", "Latest matches"), recentTable(data.recent));
  } finally {
    place.classList.remove("busy");
  }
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
    if (Date.now() - statisticsAge > 60000) {
      await refreshStatistics();
    }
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

for (const id of ["days", "game"]) {
  byId(id).addEventListener("change", () => refreshStatistics().catch((error) => showError(error.message)));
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
