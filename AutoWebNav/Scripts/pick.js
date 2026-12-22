// Harvest picking: a one-shot mode in which the person's next click INDICATES an element instead of
// acting on it. Embedded resource in AutoWebNav; requires harvest.js (__automataPickSet and
// __automataPickField) and frames.js, both in the document-start bundle.
//
// The click is CONSUMED rather than replayed, because the whole point is to indicate an element, and
// letting a product tile's link navigate would take the page out from under the thing being picked.
//
// Loaded immediately before recorder.js (ToolkitScripts.RecorderJs is the two together), and the
// order is load-bearing: both listen on document in the capture phase, listeners there run in the
// order they were added, and this one has to swallow a pick before the recorder can write it down as
// a click. The calls hang off window.__automataRecorder because that is the name hosts already use.
(function () {
    'use strict';
    var api = window.__automataRecorder = window.__automataRecorder || {};
    if (api.pick) return;

    var pending = null;   // { mode: 'row' | 'field', itemSelector }

    function swallow(e) {
        e.preventDefault();
        e.stopPropagation();
        e.stopImmediatePropagation();
    }

    // A pick has to swallow the mousedown too, or a link follows before the click ever arrives.
    document.addEventListener('mousedown', function (e) { if (pending) swallow(e); }, true);

    document.addEventListener('click', function (e) {
        if (!pending) return;
        swallow(e);

        var request = pending;
        pending = null;
        // composedPath, because an event leaving an open shadow root is retargeted to its host.
        var path = e.composedPath ? e.composedPath() : null;
        var el = path && path.length ? path[0] : e.target;
        var answer;
        try {
            answer = request.mode === 'row'
                ? window.__automataPickSet(el)
                : window.__automataPickField(el, request.itemSelector);
        } catch (err) {
            answer = JSON.stringify({ ok: false, error: String(err && err.message || err) });
        }

        var payload = JSON.parse(answer);
        payload.kind = 'pick';
        payload.mode = request.mode;
        // The field's own fingerprint comes along so a picked field can also be used as an
        // ordinary step target later, without asking the user to point at it a second time.
        try { payload.fingerprint = window.__automataFingerprint(el); } catch (err) { /* optional */ }
        // The envelope the host already reads picks from, shared with recorder.js.
        payload.source = 'automata-recorder';
        payload.url = location.href;
        payload.ts = Date.now();
        window.__automataFrames.toHost(payload);
    }, true);

    function apply(command) {
        if (command.what === 'pick') {
            pending = { mode: command.mode === 'field' ? 'field' : 'row', itemSelector: command.itemSelector || '' };
        } else if (command.what === 'cancelPick') pending = null;
    }

    var clients = window.__automataFrameClients = window.__automataFrameClients || {};
    clients.pick = { onCommand: apply };

    function command(payload) {
        apply(payload);
        window.__automataPostDown(payload);
    }

    /// Arms a one-shot pick, here and in every frame. 'row' generalises the click into "everything
    /// like this"; 'field' locates it relative to the row set that a previous 'row' pick found.
    /// Armed everywhere because the user points at a thing on screen and has no reason to know, or
    /// care, which document drew it.
    api.pick = function (mode, itemSelector) {
        command({ what: 'pick', mode: mode, itemSelector: itemSelector || '' });
    };
    api.cancelPick = function () { command({ what: 'cancelPick' }); };
    api.isPicking = function () { return pending !== null; };
})();
