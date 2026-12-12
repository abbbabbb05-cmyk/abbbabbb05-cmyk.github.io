'use strict';
/* Ses: Web Audio ile sentezlenmiş efektler ve üretken ortam müziği */
const Sound = (() => {
  let ac = null, master, sfx, mus, musTimer = 0, step = 0, world = 0, reverb;
  const SCALES = [
    [0, 2, 4, 7, 9], [0, 1, 4, 7, 8], [0, 2, 3, 7, 10], [0, 3, 5, 6, 7], [0, 2, 3, 7, 9], [0, 2, 4, 7, 11], [0, 1, 3, 7, 8], [0, 4, 7, 9, 11]];
  const ROOTS = [220, 196, 246.9, 174.6, 207.7, 233.1, 185, 261.6];
  function init() {
    if (ac) { if (ac.state === 'suspended') ac.resume().catch(() => { }); return true; }
    const C = window.AudioContext || window.webkitAudioContext; if (!C) return false;
    try {
      ac = new C(); master = ac.createGain(); master.gain.value = .9;
      const comp = ac.createDynamicsCompressor(); master.connect(comp); comp.connect(ac.destination);
      sfx = ac.createGain(); sfx.gain.value = .55; sfx.connect(master);
      mus = ac.createGain(); mus.gain.value = 0; mus.connect(master);
      // basit yankı
      reverb = ac.createDelay(); reverb.delayTime.value = .28; const fb = ac.createGain(); fb.gain.value = .35; const lp = ac.createBiquadFilter(); lp.frequency.value = 1800;
      reverb.connect(lp); lp.connect(fb); fb.connect(reverb); lp.connect(mus);
      return true;
    } catch (e) { ac = null; return false; }
  }
  function tone(f, d = .15, type = 'sine', vol = .3, slide = .65, delay = 0, dest) {
    if (!ac || !s.sound && !dest) return;
    const t = ac.currentTime + delay, o = ac.createOscillator(), g = ac.createGain();
    o.type = type; o.frequency.setValueAtTime(f, t); if (slide !== 1) o.frequency.exponentialRampToValueAtTime(Math.max(30, f * slide), t + d);
    g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(vol, t + .012); g.gain.exponentialRampToValueAtTime(.0001, t + d);
    o.connect(g); g.connect(dest || sfx); o.start(t); o.stop(t + d + .05);
  }
  function noise(d = .3, vol = .3, freq = 800, q = 1, delay = 0) {
    if (!ac || !s.sound) return;
    const t = ac.currentTime + delay, len = Math.floor(ac.sampleRate * d), b = ac.createBuffer(1, len, ac.sampleRate), ch = b.getChannelData(0);
    for (let i = 0; i < len; i++) ch[i] = (Math.random() * 2 - 1) * (1 - i / len);
    const src = ac.createBufferSource(), f = ac.createBiquadFilter(), g = ac.createGain();
    src.buffer = b; f.type = 'bandpass'; f.frequency.value = freq; f.Q.value = q; g.gain.value = vol;
    src.connect(f); f.connect(g); g.connect(sfx); src.start(t);
  }
  const fx = {
    click() { tone(660, .07, 'triangle', .18, 1.2); },
    draw() { tone(380, .12, 'sine', .15, 1.4); },
    release() { noise(.35, .25, 900, .7); tone(520, .2, 'sine', .12, 1.3); },
    seed(k = 0) { const b = 660 * Math.pow(1.26, k); tone(b, .22, 'sine', .25, 1); tone(b * 1.5, .3, 'sine', .15, 1, .07); tone(b * 2, .4, 'triangle', .08, 1, .14); },
    crash() { noise(.3, .5, 300, .8); tone(140, .25, 'square', .12, .5); },
    shield() { tone(900, .3, 'sine', .2, .5); noise(.2, .2, 2500, 2); },
    burn() { noise(.5, .35, 1200, .5); },
    freeze() { tone(1500, .25, 'sine', .1, 1.5); tone(2000, .2, 'sine', .07, 1.2, .05); },
    zap() { noise(.25, .6, 3000, .4); tone(90, .3, 'sawtooth', .15, .5); },
    sw() { tone(500, .1, 'triangle', .15, 1.5); tone(750, .12, 'triangle', .12, 1.3, .06); },
    win() { [0, 4, 7, 12, 16].forEach((n, i) => tone(523.25 * Math.pow(2, n / 12), .5, 'triangle', .22, 1, i * .09)); noise(.6, .15, 4000, 1, .3); },
    fail() { [7, 3, 0].forEach((n, i) => tone(330 * Math.pow(2, n / 12), .4, 'triangle', .18, .97, i * .15)); },
    coin() { tone(1200, .08, 'square', .08, 1); tone(1600, .15, 'square', .08, 1, .06); },
    up() { [0, 7, 12].forEach((n, i) => tone(440 * Math.pow(2, n / 12), .25, 'triangle', .2, 1, i * .07)); },
    boss() { tone(110, .8, 'sawtooth', .15, .6); noise(.8, .2, 200, .5); },
    wave() { tone(200, .5, 'sine', .2, .4); },
    harbor() { tone(392, .3, 'sine', .15, 1); },
  };
  function musicTick() {
    if (!ac || !s.music) return;
    const sc = SCALES[world], root = ROOTS[world], t = step++;
    const note = k => root * Math.pow(2, (sc[(k % 5 + 5) % 5] + 12 * Math.floor(k / 5)) / 12);
    if (t % 16 === 0) { // pad akoru
      const ch = [0, 2, 4].map(k => note(k + (Math.floor(t / 16) % 2 ? 1 : 0)) / 2);
      ch.forEach(f => tone(f, 3.6, 'sine', .05, 1, 0, mus));
    }
    if (Math.random() < .55) { const k = Math.floor(Math.random() * 8) + (t % 8 < 4 ? 2 : 4); tone(note(k), .9, 'triangle', .045, 1, 0, mus); }
    if (t % 4 === 0) tone(note(0) / 4, .6, 'sine', .07, 1, 0, mus);
  }
  function music(on, w) {
    if (w !== undefined) world = w;
    if (!ac) return;
    mus.gain.cancelScheduledValues(ac.currentTime);
    mus.gain.linearRampToValueAtTime(on && s.music ? .55 : 0, ac.currentTime + .6);
    clearInterval(musTimer); musTimer = 0;
    if (on && s.music) { mus.connect(reverb); musTimer = setInterval(musicTick, 260); }
  }
  function suspend(v) { if (!ac) return; v ? ac.suspend().catch(() => { }) : ac.resume().catch(() => { }); }
  return { init, fx: new Proxy(fx, { get: (o, k) => (...a) => { try { o[k] && o[k](...a); } catch (e) { } } }), music, suspend, get ready() { return !!ac; } };
})();
function vibrate(ms) { if (s.vibe && navigator.vibrate) try { navigator.vibrate(ms); } catch (e) { } }
