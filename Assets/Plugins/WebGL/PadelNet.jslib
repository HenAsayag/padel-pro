// What the game needs from the browser: the slow key, the meeting point, one data channel, the clipboard and a tap in the hand.
var PadelNet = {
  $PN: {
    key: null, notes: [], ears: [], pc: null, dc: null, state: 0, inbox: [], ready: null, begun: 0,
    stun: [{ urls: ['stun:stun.l.google.com:19302', 'stun:stun.cloudflare.com:3478'] }],
    drop: function (soon) {
      var pc = PN.pc, dc = PN.dc; PN.pc = PN.dc = null; PN.inbox = []; PN.state = 0; PN.ready = null; if (!pc) return;
      if (dc) dc.onmessage = dc.onopen = dc.onclose = null; pc.onconnectionstatechange = null; setTimeout(function () { try { pc.close(); } catch (e) { } }, soon ? 0 : 400);
    },
    fresh: function () {
      PN.drop(true); var pc = new RTCPeerConnection({ iceServers: PN.stun }); PN.pc = pc; PN.state = 1; PN.begun = performance.now(); PN.direct = 0; pc.onicecandidate = function (e) { if (e.candidate && / typ srflx/.test(e.candidate.candidate) && !PN.direct) PN.direct = performance.now(); };
      var dc = pc.createDataChannel('p', { negotiated: true, id: 0, ordered: false, maxRetransmits: 0 }); dc.binaryType = 'arraybuffer'; PN.dc = dc;
      dc.onopen = function () { if (PN.pc === pc) PN.state = 2; }; dc.onclose = function () { if (PN.pc === pc) PN.state = 3; };
      dc.onmessage = function (e) { if (PN.inbox.length < 600) PN.inbox.push(new Uint8Array(e.data)); };
      pc.onconnectionstatechange = function () { if (PN.pc === pc && (pc.connectionState === 'failed' || pc.connectionState === 'closed')) PN.state = 3; }; return pc;
    },
    // one public message broker (MQTT over a web socket): calls again when the line breaks; a note written too early is sent as soon as the line is up
    str: function (s) { var t = new TextEncoder().encode(s), b = [t.length >> 8, t.length & 255]; for (var i = 0; i < t.length; i++) b.push(t[i]); return b; },
    say: function (ear, head, body) { var n = body.length, b = [head]; do { var x = n & 127; n >>= 7; b.push(n ? x | 128 : x); } while (n); if (ear.ws && ear.ws.readyState === 1) ear.ws.send(new Uint8Array(b.concat(body))); },
    send: function (ear) { if (ear.up && ear.last) PN.say(ear, 0x30, PN.str(ear.topic).concat(Array.from(new TextEncoder().encode(ear.last)))); },
    call: function (ear) {
      if (ear.shut) return; var ws, all = []; try { ws = new WebSocket(ear.url, 'mqtt'); } catch (x) { console.log('meeting point: ' + x.message); return; } ear.ws = ws; ws.binaryType = 'arraybuffer';
      ws.onopen = function () { PN.say(ear, 0x10, PN.str('MQTT').concat([4, 2, 0, 60], PN.str('p' + Array.from(crypto.getRandomValues(new Uint8Array(8)), function (v) { return (v + 256).toString(16).slice(1); }).join('')))); ear.beat = setInterval(function () { PN.say(ear, 0xC0, []); }, 30000); };
      ws.onclose = function () { ear.up = false; clearInterval(ear.beat); if (!ear.shut) { setTimeout(function () { PN.call(ear); }, ear.wait); ear.wait = Math.min(ear.wait * 2, 30000); } };
      ws.onmessage = function (e) {
        var d = new Uint8Array(e.data); for (var i = 0; i < d.length; i++) all.push(d[i]);
        while (all.length > 1) {
          var n = 0, at = 1, k = 0; for (; ; k += 7, at++) { if (at >= all.length) return; n |= (all[at] & 127) << k; if (all[at] < 128) break; if (k > 21) { ws.close(); return; } } at++; if (all.length < at + n) return;
          var kind = all[0] >> 4, b = all.slice(at, at + n); all = all.slice(at + n);
          if (kind === 2) { if (b[1]) { ws.close(); return; } PN.say(ear, 0x82, [0, 1].concat(PN.str(ear.topic), [0])); } else if (kind === 9) { ear.up = true; ear.wait = 1000; PN.send(ear); } else if (kind === 3 && b.length > 2) { var from = 2 + (b[0] << 8 | b[1]); if (b.length > from && b.length - from < 6000 && PN.notes.length < 50) PN.notes.push(new TextDecoder().decode(new Uint8Array(b.slice(from)))); }
        }
      };
    },
    mid: function (sdp, own) { var m = /a=mid:(\S+)/.exec(own || ''); return sdp.replace(/MID/g, m ? m[1] : '0'); },
    fail: function (pc) { return function (e) { console.log('connection: ' + e.message); if (PN.pc === pc) PN.state = 3; }; }
  },
  PadelBuzz: function (ms) { try { if (navigator.vibrate) navigator.vibrate(ms); } catch (e) { } },
  PadelCopy: function (text) { try { navigator.clipboard.writeText(UTF8ToString(text)); } catch (e) { } },
  PadelPage: function (buf, max) { var s = location.origin + location.pathname; return stringToUTF8(s, buf, max), lengthBytesUTF8(s); },
  PadelInvited: function (buf, max) { var m = /join=(\d{8})/.exec(location.hash); if (!m) return 0; history.replaceState(null, '', location.pathname + location.search); stringToUTF8(m[1], buf, max); return 8; },
  PadelKey: function (code, salt) {
    var t = new TextEncoder(), c = t.encode(UTF8ToString(code)), s = t.encode(UTF8ToString(salt)); PN.key = null; if (!window.crypto || !crypto.subtle) { PN.key = 0; return; }
    crypto.subtle.importKey('raw', c, 'PBKDF2', false, ['deriveBits']).then(function (k) { return crypto.subtle.deriveBits({ name: 'PBKDF2', hash: 'SHA-1', salt: s, iterations: 50000 }, k, 352); }).then(function (b) { PN.key = new Uint8Array(b); }).catch(function () { PN.key = 0; });
  },
  PadelKeyRead: function (buf) { if (PN.key === null) return 0; if (PN.key === 0) return -1; HEAPU8.set(PN.key, buf); return PN.key.length; },
  PadelListen: function (url, topic) { var ear = { url: UTF8ToString(url), topic: UTF8ToString(topic), wait: 1000, up: false, last: null }; PN.ears.push(ear); PN.call(ear); },
  PadelPost: function (text) { var t = UTF8ToString(text); PN.ears.forEach(function (ear) { ear.last = t; PN.send(ear); }); },
  PadelNote: function (buf, max) { if (!PN.notes.length) return 0; var s = PN.notes.shift(); if (lengthBytesUTF8(s) >= max) return 0; stringToUTF8(s, buf, max); return lengthBytesUTF8(s); },
  PadelDeaf: function () { PN.ears.forEach(function (e) { e.shut = true; clearInterval(e.beat); if (e.ws) e.ws.close(); }); PN.ears = []; PN.notes = []; },
  PadelOffer: function () { var pc = PN.fresh(); PN.ready = pc.createOffer().then(function (o) { return pc.setLocalDescription(o); }); PN.ready.catch(PN.fail(pc)); },
  PadelAnswer: function (sdp) { var far = PN.mid(UTF8ToString(sdp)), pc = PN.fresh(); PN.ready = pc.setRemoteDescription({ type: 'offer', sdp: far }).then(function () { return pc.createAnswer(); }).then(function (a) { return pc.setLocalDescription(a); }); PN.ready.catch(PN.fail(pc)); },
  PadelRemote: function (sdp) { var far = UTF8ToString(sdp), pc = PN.pc; if (!pc) return; PN.ready.then(function () { return pc.setRemoteDescription({ type: 'answer', sdp: PN.mid(far, pc.localDescription.sdp) }); }).catch(PN.fail(pc)); },
  // the own description, as soon as the address outside is known, everything is collected, or it takes too long
  PadelLocal: function (buf, max) {
    var pc = PN.pc, now = performance.now(); if (!pc || !pc.localDescription || !(pc.iceGatheringState === 'complete' || PN.direct && now - PN.direct > 150 || now - PN.begun > 2500)) return 0;
    var s = pc.localDescription.sdp; if (lengthBytesUTF8(s) >= max) return 0; stringToUTF8(s, buf, max); return lengthBytesUTF8(s);
  },
  PadelState: function () { return PN.state; },
  PadelSend: function (p, n) { var d = PN.dc; if (!d || d.readyState !== 'open' || d.bufferedAmount > 3000) return 0; try { d.send(HEAPU8.slice(p, p + n)); return 1; } catch (e) { return 0; } },
  PadelTake: function (p, max) { while (PN.inbox.length) { var b = PN.inbox.shift(); if (b.length > max) continue; HEAPU8.set(b, p); return b.length; } return 0; },
  PadelHang: function () { PN.drop(false); }
};
autoAddDeps(PadelNet, '$PN');
mergeInto(LibraryManager.library, PadelNet);
