// Acts on an element that turned out to be inside a cross-origin frame. Embedded resource in
// AutoWebNav; requires resolver.js (which decides what frame that is) and frames.js (which carries the
// action there). BrowserActions is the caller: an element in this document never comes near this file,
// because its action body is inlined into the evaluated script instead.
//
// Forwarding an action means shipping a function body into the frame and calling `new Function` on it.
// A frame whose Content-Security-Policy forbids `unsafe-eval` refuses that, and the step fails saying so.
// Resolving never evals anything, so FINDING an element in such a frame still works — which is exactly the
// information a person needs to know where the wall is.
(function () {
    'use strict';

    /// Forward one action to the frame the last resolve went through. Resolves to the JSON STRING
    /// the action produced — the same text an action run in this document would have returned.
    function askAct(target, body) {
        var frameEl = window.__automataFrames.resolvedFrame;
        if (!frameEl) return Promise.reject(new Error('nothing was resolved in a frame'));
        var win = null;
        try { win = frameEl.contentWindow; } catch (e) { win = null; }
        if (!win) return Promise.reject(new Error('the frame the element was in has gone'));
        return window.__automataFrames.ask(win, 'act', { target: target, body: body });
    }

    function failed(err) {
        return JSON.stringify({ ok: false, error: String(err && err.message || err) });
    }

    /// Run an action body here, with `el` bound. Only ever reached inside a frame that was asked to
    /// act.
    function actHere(target, body) {
        var el = target === 'active' ? document.activeElement : window.__automataLastResolved;
        if (!el || !el.getBoundingClientRect) {
            return JSON.stringify({ ok: false, error: 'no element resolved in that frame' });
        }
        try {
            var out = new Function('el', body)(el);
            return typeof out === 'string' ? out : JSON.stringify({ ok: false, error: 'the action returned nothing' });
        } catch (e) {
            // A frame whose CSP forbids eval lands here, and saying so is the point: the element WAS
            // found, and only the acting is refused.
            return JSON.stringify({ ok: false, error: 'the frame refused the action: ' + String(e && e.message || e) });
        }
    }

    /// This document's answer when its parent forwards an action: run it, or pass it one level down
    /// when the element is in a frame of this one.
    var clients = window.__automataFrameClients = window.__automataFrameClients || {};
    clients.act = {
        onRequest: function (msg, reply) {
            if (!window.__automataFrames.resolvedFrame) { reply(actHere(msg.target, msg.body)); return; }
            askAct(msg.target, msg.body).then(reply, function (err) { reply(failed(err)); });
        }
    };

    /// What an action script calls when the element it means to act on is not in this document.
    ///
    /// Same shape as the resolver's deep pass and for the same reason: an answer that has to travel
    /// through a frame cannot come back inside one synchronous call, so the first call starts the
    /// errand and says it is waiting, and the caller's next attempt collects it. The caller here is
    /// BrowserActions, which polls a few times a second rather than twice.
    window.__automataActInFrame = function (target, body) {
        var sig = JSON.stringify([target, body]);
        var state = window.__automataDeepAct;
        if (!state || state.sig !== sig) {
            state = window.__automataDeepAct = { sig: sig, done: false, result: null };
            askAct(target, body).then(
                function (r) { state.result = r; state.done = true; },
                function (err) { state.result = failed(err); state.done = true; });
            return JSON.stringify({ ok: false, waitingOnFrames: true });
        }
        if (!state.done) return JSON.stringify({ ok: false, waitingOnFrames: true });
        window.__automataDeepAct = null;
        return state.result;
    };
})();
