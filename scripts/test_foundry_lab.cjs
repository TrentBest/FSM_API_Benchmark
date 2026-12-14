const assert = require("node:assert/strict");
const fs = require("node:fs");
const vm = require("node:vm");

const source = fs.readFileSync("site/foundry-lab.js", "utf8");
const elements = new Map();

function makeElement(id) {
  return {
    id,
    hidden: id === "foundry-hud" || id === "foundry-panel",
    textContent: "",
    href: "",
    listeners: Object.create(null),
    addEventListener(name, callback) {
      this.listeners[name] = callback;
    },
    focus() {},
    setPointerCapture() {}
  };
}

for (const id of [
  "foundry-entry", "foundry-enter", "foundry-intro", "foundry-hud",
  "foundry-status", "foundry-prompt", "foundry-panel",
  "foundry-panel-title", "foundry-panel-body", "foundry-panel-link",
  "foundry-close"
]) {
  elements.set(id, makeElement(id));
}

const context = new Proxy({}, {
  get(target, property) {
    if (property === "createLinearGradient" || property === "createRadialGradient") {
      return () => ({ addColorStop() {} });
    }
    if (property === "canvas") return canvas;
    if (typeof target[property] === "function") return target[property];
    return () => {};
  },
  set(target, property, value) {
    target[property] = value;
    return true;
  }
});

const canvas = makeElement("foundry-canvas");
canvas.getContext = () => context;
canvas.getBoundingClientRect = () => ({ width: 900, height: 620 });
canvas.width = 0;
canvas.height = 0;

const document = {
  getElementById(id) {
    return id === "foundry-canvas" ? canvas : elements.get(id);
  }
};

let animationFrame = null;
let now = 1000;
const windowListeners = Object.create(null);
const window = {
  devicePixelRatio: 1,
  matchMedia() { return { matches: true }; },
  addEventListener(name, callback) {
    windowListeners[name] = callback;
  }
};

const sandbox = {
  document,
  window,
  performance: { now: () => now },
  requestAnimationFrame(callback) { animationFrame = callback; }
};

vm.runInNewContext(source, sandbox, { filename: "foundry-lab.js" });
assert.equal(typeof animationFrame, "function", "the scene should start its render loop");

elements.get("foundry-enter").listeners.click();
assert.equal(elements.get("foundry-intro").hidden, true, "entry overlay should clear after activation");
assert.equal(elements.get("foundry-hud").hidden, false, "the first-person HUD should appear");

function step(frames) {
  for (let i = 0; i < frames; i++) {
    now += 40;
    const callback = animationFrame;
    assert.equal(typeof callback, "function", "animation loop should schedule the next frame");
    callback(now);
  }
}

function key(name, down) {
  const callback = down ? windowListeners.keydown : windowListeners.keyup;
  callback({ key: name, preventDefault() {} });
}

// Walk west along the open cross-hall, then south into the diagnostic alcove.
key("a", true);
step(55);
key("a", false);
key("s", true);
step(33);
key("s", false);

// Turn toward the Diagnostic Core, then use the requested left-click interaction.
key("ArrowLeft", true);
step(25);
key("ArrowLeft", false);
canvas.listeners.pointerdown({ clientX: 300, button: 0, pointerId: 1 });
canvas.listeners.pointerup({ clientX: 300, button: 0, pointerId: 1 });

assert.equal(elements.get("foundry-panel").hidden, false, "a nearby station should open its projection");
assert.equal(elements.get("foundry-panel-title").textContent, "Diagnostic Core");
assert.match(elements.get("foundry-panel-body").textContent, /threshold/i);
assert.equal(elements.get("foundry-panel-link").href, "#coverage");

elements.get("foundry-close").listeners.click();
assert.equal(elements.get("foundry-panel").hidden, true, "Escape/close projection control should dismiss the panel");

console.log("PASS: first-person entry, movement, station interaction, projection, and close behavior.");
