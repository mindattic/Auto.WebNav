// Capture script for a browser pane. Installed dormant on every document — the top one AND every
// frame inside it, at any depth and any origin, because the host injects it with
// AddScriptToExecuteOnDocumentCreated; a Spectator/Record mode enables it. Listeners sit on
// document in the CAPTURE phase so pages that stopPropagation can't hide events.
//
// Being in every frame is not the same as WORKING in every frame, and the two things that had to be
// arranged are both about which document a message can reach:
//
//   * A frame's `chrome.webview` posts to that frame's own WebMessageReceived, which nothing is
//     listening to. So an event captured in a frame travels OUT through frames.js, parent by
//     parent, and only the top document hands it to the host.
//   * Each document has its own copy of this script and its own `enabled` flag. Arming the top one
//     arms one document, so the enable/disable command travels IN the same way, to every frame
//     below, at any depth.
//
// A CLOSED shadow root is still out of reach for recording, and unlike the rest of that family it
// is not a plumbing problem: an event leaving a closed root is retargeted to the host element with
// an EMPTY composedPath, so there is nothing to read. Replaying into one works; watching someone
// click inside one does not.
(function () {
    'use strict';
    // pick.js, loaded just before this, may have made the object already; only enable() is ours.
    var api = window.__automataRecorder = window.__automataRecorder || {};
    if (api.enable) return;

    var enabled = false;

    // Session Recording (AutoWebNav.WebView2.SessionRecording) sets window.__awnSessionRecording on
    // every document, every frame, so an app always has a record of what happened in this pane —
    // independent of, and never toggled by, an explicit Spectator/Record arm. Read at event time, not
    // at load, so the order the two document-start scripts were registered in doesn't matter.
    function capturing() { return enabled || window.__awnSessionRecording === true; }

    function post(payload) {
        payload.source = 'automata-recorder';
        payload.url = location.href;
        payload.ts = Date.now();
        window.__automataFrames.toHost(payload);
    }

    function targetKind(el) {
        var tag = el.tagName.toLowerCase();
        if (tag === 'option') return 'option';
        if (tag === 'select') return 'select';
        if (tag === 'textarea') return 'text';
        if (tag === 'input') {
            var ty = (el.getAttribute('type') || 'text').toLowerCase();
            if (ty === 'checkbox') return 'checkbox';
            if (ty === 'radio') return 'radio';
            if (ty === 'file') return 'file';
            if (ty === 'submit' || ty === 'button' || ty === 'reset' || ty === 'image') return 'button';
            return 'text';
        }
        var role = el.getAttribute('role');
        if (role === 'checkbox') return 'checkbox';
        if (role === 'radio') return 'radio';
        if (tag === 'button' || role === 'button' || tag === 'a' || role === 'link') return 'button';
        if (el.isContentEditable) return 'text';
        return 'other';
    }

    function isMasked(el) {
        return el.tagName === 'INPUT' && (el.getAttribute('type') || '').toLowerCase() === 'password';
    }

    // Click targets are often a <span> deep inside the actual control — lift to the control.
    function actionTarget(el) {
        if (!el || !el.closest) return el;
        return el.closest('button, a, input, select, textarea, option, label, [role=button], [role=checkbox], [role=radio], [role=link]') || el;
    }

    // What was really clicked. An event that crosses an open shadow boundary is RETARGETED on the
    // way out — e.target becomes the component's host element, so recording it would produce a step
    // that clicks the wrapper and never the control inside. composedPath()[0] is the element the
    // user actually hit; for an ordinary page it is e.target and nothing changes.
    //
    // An iframe never delivers its events here either, and the answer to that one was to be in
    // there as well rather than to reach further from here — see the header. A CLOSED root remains
    // out of reach: it retargets with an empty path, so there is nothing to read.
    function realTarget(e) {
        var path = e.composedPath ? e.composedPath() : null;
        return (path && path.length ? path[0] : e.target);
    }

    function onClick(e) {
        if (!capturing()) return;
        var el = actionTarget(realTarget(e));
        if (!el || el.nodeType !== 1) return;
        if (el.tagName === 'LABEL') {
            var ctl = el.control ||
                (el.htmlFor ? document.getElementById(el.htmlFor) : null) ||
                el.querySelector('input, textarea, select');
            if (ctl) el = ctl;
        }
        var kind = targetKind(el);
        var payload = { kind: 'click', targetKind: kind, fingerprint: window.__automataFingerprint(el) };
        // Checkbox/radio activation flips `checked` BEFORE the click event fires — this is the
        // post-click state, exactly what the coalescer wants.
        if (kind === 'checkbox' || kind === 'radio') {
            payload.checked = el.tagName === 'INPUT' ? el.checked : el.getAttribute('aria-checked') === 'true';
        }
        if (kind === 'option') payload.value = (el.textContent || '').trim();
        post(payload);
    }

    function onInput(e) {
        if (!capturing()) return;
        var el = realTarget(e);
        if (!el || el.nodeType !== 1 || targetKind(el) !== 'text') return;
        var masked = isMasked(el);
        post({
            kind: 'input', targetKind: 'text', masked: masked,
            value: masked ? '' : (el.isContentEditable ? el.textContent : el.value),
            fingerprint: window.__automataFingerprint(el)
        });
    }

    function onChange(e) {
        if (!capturing()) return;
        var el = realTarget(e);
        if (!el || el.nodeType !== 1) return;
        var kind = targetKind(el);
        var masked = isMasked(el);
        var payload = { kind: 'change', targetKind: kind, masked: masked, fingerprint: window.__automataFingerprint(el) };
        if (kind === 'checkbox' || kind === 'radio') {
            payload.checked = el.tagName === 'INPUT' ? el.checked : el.getAttribute('aria-checked') === 'true';
        } else if (kind === 'select') {
            payload.selectedText = el.selectedIndex >= 0 ? (el.options[el.selectedIndex].textContent || '').trim() : '';
        } else if (kind === 'file') {
            // Only the NAME is readable from JS — the local path never is. The editor prompts
            // the user for a real path before this step can replay.
            payload.value = el.files && el.files.length ? el.files[0].name : '';
        } else {
            payload.value = masked ? '' : el.value;
        }
        post(payload);
    }

    function onKeydown(e) {
        if (!capturing() || e.key !== 'Enter') return;
        var el = realTarget(e);
        if (!el || el.nodeType !== 1 || targetKind(el) !== 'text') return;
        post({ kind: 'key', value: 'Enter', targetKind: 'text', fingerprint: window.__automataFingerprint(el) });
    }

    document.addEventListener('click', onClick, true);
    document.addEventListener('input', onInput, true);
    document.addEventListener('change', onChange, true);
    document.addEventListener('keydown', onKeydown, true);

    // ---- one command, every document ------------------------------------------------------------
    //
    // The host only ever talks to the top document, so everything the Spectator/Record toggle does
    // has to be repeated in every frame below. Applied here first, then passed on down by frames.js
    // — which is what makes a frame's recorder arm at the same moment as the top one's, rather than
    // whenever somebody remembers to arm it.
    function apply(command) {
        if (command.what === 'enable') enabled = true;
        else if (command.what === 'disable') enabled = false;
    }

    var clients = window.__automataFrameClients = window.__automataFrameClients || {};
    clients.recorder = { onCommand: apply };

    function command(payload) {
        apply(payload);
        window.__automataPostDown(payload);
    }

    api.enable = function () { command({ what: 'enable' }); };
    api.disable = function () { command({ what: 'disable' }); };
    api.isEnabled = function () { return enabled; };
})();
