const test = require('node:test');
const assert = require('node:assert');
const ProblemLog = require('../js/problem.js');

function fakeStorage() {
  const map = new Map();
  return {
    getItem: (k) => (map.has(k) ? map.get(k) : null),
    setItem: (k, v) => map.set(k, String(v)),
    removeItem: (k) => map.delete(k)
  };
}

function fakeWindow() {
  const listeners = new Map();
  return {
    addEventListener: (name, fn) => listeners.set(name, fn),
    removeEventListener: (name) => listeners.delete(name),
    fire: (name, event) => listeners.get(name)?.(event),
    listeners
  };
}

test('a reference is a stable, quotable string', () => {
  const a = ProblemLog.mint(1700000000000, 0.5);
  assert.match(a, /^MF-[0-9A-Z]+-[0-9A-Z]{4}$/);
  assert.equal(a, ProblemLog.mint(1700000000000, 0.5));
  assert.notEqual(a, ProblemLog.mint(1700000000000, 0.6));
});

test('a recorded problem is kept with its reference', () => {
  const storage = fakeStorage();
  const entry = ProblemLog.record('theme', 'storage refused the read', { storage, console: false, now: 1700000000000, random: 0.25 });
  const kept = ProblemLog.recent(storage);
  assert.equal(kept.length, 1);
  assert.equal(kept[0].reference, entry.reference);
  assert.equal(kept[0].where, 'theme');
});

test('the log keeps the newest twenty', () => {
  const storage = fakeStorage();
  for (let i = 0; i < 25; i++) {
    ProblemLog.record('page', 'problem ' + i, { storage, console: false, now: 1700000000000 + i * 1000, random: i / 100 });
  }
  const kept = ProblemLog.recent(storage);
  assert.equal(kept.length, ProblemLog.LIMIT);
  assert.equal(kept[0].message, 'problem 5');
  assert.equal(kept[kept.length - 1].message, 'problem 24');
});

test('a corrupt store reads as empty instead of throwing', () => {
  const storage = fakeStorage();
  storage.setItem(ProblemLog.KEY, 'not json');
  assert.deepEqual(ProblemLog.recent(storage), []);
});

test('a store that refuses writes still produces a reference', () => {
  const refusing = { getItem: () => null, setItem: () => { throw new Error('quota'); }, removeItem: () => {} };
  const entry = ProblemLog.record('page', 'quota', { storage: refusing, console: false, now: 1700000000000, random: 0.1 });
  assert.match(entry.reference, /^MF-/);
});

test('the console line carries the same reference', () => {
  const lines = [];
  const original = console.error;
  console.error = (line) => lines.push(String(line));
  try {
    const entry = ProblemLog.record('page', 'boom', { storage: fakeStorage(), now: 1700000000000, random: 0.9 });
    assert.equal(lines.length, 1);
    assert.ok(lines[0].includes('reference=' + entry.reference), lines[0]);
  } finally {
    console.error = original;
  }
});

test('an uncaught error on the page becomes a reference the visitor is shown', () => {
  const win = fakeWindow();
  const shown = [];
  const storage = fakeStorage();
  const originalError = console.error;
  console.error = () => {};
  try {
    const uninstall = ProblemLog.install(win, (text) => shown.push(text));
    win.fire('error', { message: 'Something in a handler blew up' });
    win.fire('unhandledrejection', { reason: { message: 'a promise rejected' } });

    assert.equal(shown.length, 2);
    assert.match(shown[0], /^Something went wrong on this page\. Reference MF-/);
    assert.equal(ProblemLog.recent(storage).length, 0, 'the store is the page one, not this fake');

    uninstall();
    assert.equal(win.listeners.size, 0, 'uninstall removes both listeners');
  } finally {
    console.error = originalError;
  }
});

test('recording with no storage at all still works and still gives a reference', () => {
  const originalError = console.error;
  console.error = () => {};
  try {
    // This is the case the page actually hits when localStorage is blocked: no storage, no throw.
    const entry = ProblemLog.record('page', 'no storage available', { console: false, now: 1700000000000, random: 0.3 });
    assert.match(entry.reference, /^MF-/);
  } finally {
    console.error = originalError;
  }
});

test('a browser that blocks storage still produces a reference instead of throwing', () => {
  const original = Object.getOwnPropertyDescriptor(globalThis, 'localStorage');
  Object.defineProperty(globalThis, 'localStorage', {
    configurable: true,
    get() { throw new DOMException('Access to storage is not allowed from this context.', 'SecurityError'); }
  });
  try {
    delete require.cache[require.resolve('../js/problem.js')];
    const Blocked = require('../js/problem.js');
    const entry = Blocked.record('theme', 'storage refused the read', { console: false });
    assert.match(entry.reference, /^MF-[0-9A-Z]+-[0-9A-Z]{4}$/);
    assert.equal(entry.where, 'theme');
  } finally {
    if (original) Object.defineProperty(globalThis, 'localStorage', original);
    else delete globalThis.localStorage;
    delete require.cache[require.resolve('../js/problem.js')];
  }
});
