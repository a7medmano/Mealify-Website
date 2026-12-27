/*
 * One reference per problem. This page has no server, so there is no request id to borrow: it mints
 * its own, keeps the newest twenty in localStorage, writes one console line, and never throws - a
 * blocked store still produces a reference, because a reference nobody can read is not a reference.
 */
(function (root, factory) {
  var api = factory(root);
  if (typeof module === 'object' && module.exports) module.exports = api;
  if (root) root.ProblemLog = api;
})(typeof globalThis !== 'undefined' ? globalThis : this, function (root) {
  var KEY = 'mf-problems';
  var LIMIT = 20;
  var PREFIX = 'MF';

  function mint(now, random) {
    var seconds = Math.floor((now === undefined ? Date.now() : now) / 1000).toString(36).toUpperCase();
    var noise = Math.floor((random === undefined ? Math.random() : random) * Math.pow(36, 4))
      .toString(36).toUpperCase();
    while (noise.length < 4) noise = '0' + noise;
    return PREFIX + '-' + seconds + '-' + noise;
  }

  // Reading the property itself can throw (a browser that blocks storage raises a SecurityError
  // on the getter), so the read has to be guarded before usableStorage can probe the object.
  function defaultStorage() {
    try {
      return root ? root.localStorage : null;
    } catch (e) {
      return null;
    }
  }

  function usableStorage(candidate) {
    try {
      if (!candidate) return null;
      var probe = '__problem-probe__';
      candidate.setItem(probe, '1');
      candidate.removeItem(probe);
      return candidate;
    } catch (e) {
      return null;
    }
  }

  function recent(storage) {
    try {
      var raw = storage && storage.getItem(KEY);
      var parsed = raw ? JSON.parse(raw) : [];
      return Array.isArray(parsed) ? parsed : [];
    } catch (e) {
      return [];
    }
  }

  function record(where, message, options) {
    options = options || {};
    var now = options.now === undefined ? Date.now() : options.now;
    var entry = {
      reference: mint(now, options.random),
      at: new Date(now).toISOString(),
      where: String(where || 'unknown'),
      message: String(message || 'no detail')
    };

    var storage = options.storage === undefined ? usableStorage(defaultStorage()) : options.storage;
    if (storage) {
      try {
        var kept = recent(storage);
        kept.push(entry);
        storage.setItem(KEY, JSON.stringify(kept.slice(-LIMIT)));
      } catch (e) {
        // A full or blocked store is not worth a second failure on top of the first.
      }
    }

    if (options.console !== false && typeof console !== 'undefined' && console.error) {
      console.error('[' + PREFIX + '] ' + entry.where + ': ' + entry.message + ' reference=' + entry.reference);
    }
    return entry;
  }

  /**
   * Catches what nothing else caught: a script error or a rejected promise anywhere on the page.
   * `show` receives one line of text to put in front of the visitor.
   */
  function install(win, show) {
    if (!win || !win.addEventListener) return function () {};
    function onError(event) {
      var message = (event && (event.message || (event.reason && event.reason.message))) || 'an unexpected error';
      var entry = record('page', message);
      if (show) show('Something went wrong on this page. Reference ' + entry.reference + '.');
    }
    win.addEventListener('error', onError);
    win.addEventListener('unhandledrejection', onError);
    return function uninstall() {
      win.removeEventListener('error', onError);
      win.removeEventListener('unhandledrejection', onError);
    };
  }

  return { KEY: KEY, LIMIT: LIMIT, PREFIX: PREFIX, mint: mint, record: record, recent: recent, install: install };
});

