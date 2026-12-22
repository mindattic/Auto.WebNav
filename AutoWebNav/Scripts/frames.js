// Reaches into iframes whose documents this document is not allowed to read. Embedded resource in
// AutoWebNav; requires resolver.js (for __automataReachableRoots).
//
// This file is the TRANSPORT and nothing else: which frames there are, a question and its answer, an
// announcement up, an announcement down. What is worth asking belongs to the feature that asks it, in
// that feature's own script: resolver.js resolves through a frame, act.js acts in one, harvest.js
// calls a harvest in one, recorder.js and pick.js announce through them all.
//
// resolver.js walks every root it CAN see — the document, open shadow roots, same-origin frames.
// A cross-origin frame is not one of those: `frame.contentDocument` throws, and no selector, however
// long, gets past that. The usual answer is to stop running one script in the top document and start
// evaluating in each frame's own execution context over CDP, reconciling coordinates afterwards.
//
// This takes the other road, and it is worth saying why. The host injects its scripts with
// AddScriptToExecuteOnDocumentCreated, which applies to CHILD FRAMES as well as the top document —
// so the resolver is already running inside that cross-origin page. Nothing needs to reach in. The
// two copies only need to be able to TALK, and `postMessage` crosses origins by design; it is the
// one channel the same-origin policy leaves open on purpose.
//
// So the shape is: the top document resolves locally, and if that fails it asks each child frame it
// cannot see into, "do you have this element?". Each child answers for itself and, if it cannot,
// asks ITS unreachable children the same question. The answer comes back up the tree, and every hop
// adds its own frame's position — which is the coordinate reconciliation, done by the only party
// that can do it. A cross-origin child cannot know where it sits on the page (`window.frameElement`
// throws), but its parent knows exactly, because it owns the <iframe> element.
//
// What this costs, stated once:
//
//   * A frame with NO scripting — `sandbox` without `allow-scripts` — never runs our copy and
//     therefore never answers. Nothing else could reach in there either; it has no script at all.
//   * Messages go out with a targetOrigin of '*', because the whole point is that we do not know
//     the child's origin. The payload is the fingerprint the user recorded off that very page.
(function () {
    'use strict';
    // Installed ONCE per document, unlike the rest of the bundle. The others are pure redefinitions
    // and survive being injected on every poll; this one owns state that outlives a single call —
    // the frame the last resolve went through, and the calls still waiting for an answer — and a
    // second copy would take over the globals while the first copy held the in-flight promises.
    if (window.__automataFrames) return;

    // Version the key: a message shape that changed under a page holding an old copy would be worse
    // than no answer at all.
    var KEY = 'automata-frame/1';

    // How long a child gets to answer. Generous enough for a frame that is still parsing, short
    // enough that several dead frames do not eat a step's whole timeout — the caller polls, so a
    // miss here costs one poll and not the step.
    var ANSWER_MS = 1200;

    var pending = {};
    var seq = 0;

    // Who uses this bridge, by name. Each feature's own script puts itself here:
    //
    //   onRequest(msg, reply)   the parent asked this document something with op = the client's name;
    //                           reply(result) answers it, now or later
    //   onCommand(payload)      a command announced from above has reached this document
    //
    // Made by whichever script runs first, so no script depends on another having run before it, and
    // keyed by name, so a script injected again replaces its entry instead of adding a second one.
    var clients = window.__automataFrameClients = window.__automataFrameClients || {};

    /// Every child frame of this document that our own script CANNOT read into.
    ///
    /// Searched across every reachable root rather than just `document`, so a cross-origin frame
    /// nested inside a same-origin one — or inside a shadow root — is found too. The test is the
    /// access itself: a same-origin frame hands over its document, a cross-origin one throws or
    /// answers null, and that IS the question being asked.
    ///
    /// That is a second root walk on top of the resolve's own, and it is paid only by a resolve that
    /// has already FAILED locally — which is the slow path anyway, polling every half second. A
    /// cached list would save one walk and cost the ability to notice a frame that has just
    /// appeared, which is precisely what a poll is waiting for.
    function unreachable() {
        var out = [];
        var roots = window.__automataReachableRoots ? window.__automataReachableRoots() : [document];
        for (var r = 0; r < roots.length; r++) {
            var frames;
            try { frames = roots[r].querySelectorAll('iframe, frame'); } catch (e) { continue; }
            for (var i = 0; i < frames.length; i++) {
                var el = frames[i], doc = null, win = null;
                try { doc = el.contentDocument; } catch (e) { doc = null; }
                try { win = el.contentWindow; } catch (e) { win = null; }
                if (!doc && win) out.push({ el: el, win: win });
            }
        }
        return out;
    }

    /// Put the same question to every unreachable child, in parallel. Resolves to one entry per
    /// child, { kid, result }, with a null result for a child that never answered.
    function askAll(op, makePayload) {
        return Promise.all(unreachable().map(function (kid) {
            return ask(kid.win, op, makePayload()).then(
                function (r) { return { kid: kid, result: r }; },
                function () { return { kid: kid, result: null }; });
        }));
    }

    /// EVERY child frame of this document, reachable or not.
    ///
    /// The resolve path only ever wants the ones it cannot read into; the recorder wants all of
    /// them, because a same-origin frame runs its own copy of the recorder with its own idea of
    /// whether recording is on, and telling only the frames we cannot see would be exactly
    /// backwards.
    function childFrames() {
        var out = [];
        var roots = window.__automataReachableRoots ? window.__automataReachableRoots() : [document];
        for (var r = 0; r < roots.length; r++) {
            var frames;
            try { frames = roots[r].querySelectorAll('iframe, frame'); } catch (e) { continue; }
            for (var i = 0; i < frames.length; i++) {
                var win = null;
                try { win = frames[i].contentWindow; } catch (e) { win = null; }
                if (win) out.push({ el: frames[i], win: win });
            }
        }
        return out;
    }

    /// True when `win` is one of this document's own child frames. The check that stops a page from
    /// answering, or announcing, on another frame's behalf.
    function isChild(win) {
        var kids = childFrames();
        for (var i = 0; i < kids.length; i++) if (kids[i].win === win) return true;
        return false;
    }

    /// Ask one child frame's client `op` something. Resolves to its answer; rejects when none comes.
    function ask(win, op, payload) {
        payload.op = op;
        var id = KEY + '#' + (++seq);
        payload.__automata = KEY;
        payload.id = id;
        return new Promise(function (resolve, reject) {
            var timer = setTimeout(function () {
                delete pending[id];
                reject(new Error('the frame did not answer within ' + ANSWER_MS + 'ms'));
            }, ANSWER_MS);
            // The window is recorded alongside the callback so a reply can be checked against the
            // frame it was asked of. A page that guessed an id could otherwise answer for its
            // neighbour, and the resolver would click whatever it was told to.
            pending[id] = {
                win: win,
                settle: function (msg) { clearTimeout(timer); delete pending[id]; resolve(msg.result); }
            };
            try {
                win.postMessage(payload, '*');
            } catch (e) {
                clearTimeout(timer);
                delete pending[id];
                reject(e);
            }
        });
    }

    /// Announce something to every ancestor, ending at the top document. No answer is expected and
    /// none is sent — this is the direction the resolve protocol never goes, and the recorder is
    /// the reason it exists: an event captured inside a frame has to reach the host, and a frame's
    /// own `chrome.webview` reaches a handler nobody listens to.
    function postUp(payload) {
        if (window.parent === window) return false;
        try { window.parent.postMessage({ __automata: KEY, up: payload }, '*'); return true; }
        catch (e) { return false; }
    }

    /// Hand something to the host from wherever this document is: up the bridge from a frame, and out
    /// from the top document, the only one with a host listening. That is WebView2's own channel, the
    /// binding a host attached over DevTools adds (SessionRecording.AttachCdpAsync), or both.
    function toHost(payload) {
        if (postUp(payload)) return;
        if (typeof window.__awnHostPost === 'function') {
            try { window.__awnHostPost(JSON.stringify(payload)); } catch (e) { /* it has detached */ }
        }
        try { window.chrome.webview.postMessage(payload); } catch (e) { /* no host to tell */ }
    }

    /// Announce something to every frame BELOW, however deep. The other direction, and the reason
    /// it is needed: each frame's recorder has its own idea of whether recording is on, so arming
    /// one document arms one document.
    function postDown(payload) {
        var kids = childFrames();
        for (var i = 0; i < kids.length; i++) {
            try { kids[i].win.postMessage({ __automata: KEY, down: payload }, '*'); } catch (e) { /* gone */ }
        }
    }

    // ---- the responder ---------------------------------------------------------------------------

    window.addEventListener('message', function (e) {
        var msg = e.data;
        if (!msg || msg.__automata !== KEY) return;

        // A reply to something WE asked. Checked against the window it was asked of, so a page that
        // guessed an id cannot answer on another frame's behalf.
        if (msg.re) {
            var call = pending[msg.re];
            if (call && call.win === e.source) call.settle(msg);
            return;
        }

        // An announcement travelling OUTWARD, from one of our own frames. Passed straight on, and
        // handed to whoever is listening once it reaches the top.
        if (msg.up) {
            if (!isChild(e.source)) return;
            toHost(msg.up);
            return;
        }

        // An announcement travelling INWARD. Applied here, then passed on down — so one command at
        // the top reaches every frame in the page, at any depth.
        if (msg.down) {
            if (e.source !== window.parent) return;
            for (var name in clients) if (clients[name].onCommand) clients[name].onCommand(msg.down);
            postDown(msg.down);
            return;
        }

        // A request. Only our own parent may ask — a request arriving from anywhere else is a page
        // trying to drive us, not the host.
        if (!msg.op || e.source !== window.parent) return;
        var reply = function (result) {
            try { e.source.postMessage({ __automata: KEY, re: msg.id, result: result }, '*'); }
            catch (err) { /* the asker has gone; nothing to answer to */ }
        };

        var client = clients[msg.op];
        if (client && client.onRequest) client.onRequest(msg, reply);
    }, false);

    /// Send something to the parent document, which passes it on until it reaches the top.
    window.__automataPostUp = postUp;

    /// Send one command to every frame below this one.
    window.__automataPostDown = postDown;

    window.__automataFrames = {
        unreachable: unreachable,
        childFrames: childFrames,
        ask: ask,
        askAll: askAll,
        toHost: toHost,

        /// The frame element the last successful resolve went through — the DIRECT child on the path,
        /// not the frame the element ended up in. Each hop knows only its own next step, which is all
        /// it needs. Kept here because it outlives an injection; resolver.js sets it, act.js reads it.
        resolvedFrame: null
    };
})();
