'use strict';
/* Oynanış: rüzgâr yolu çizme, gemi fiziği, tehlikeler, yıldızlar */
const Game = (() => {
  let run = null, raf = 0, cv = null, g = null, bg = null, scale = 1, dpr = 1, lastT = 0, paused = false, ro = null, ox = 0, oy = 0, EW = W, EH = H;

  function stats(el) {
    const b = s.build, gear = s.gear;
    return {
      maxE: 100 + b[1] * 3,
      speed: 112 * (1 + b[9] * .02 + gear * .01) * (el === 1 ? 1.4 : el === 4 ? .92 : 1),
      drain: (1 - gear * .015) * (el === 0 ? .85 : el === 1 ? 1.12 : 1),
      pickR: 20 + b[7] * 2,
      harborR: 26 + b[6] * 2,
      crashDmg: 12 * (1 - b[2] * .05),
    };
  }
  function recommended(L) {
    const r = new Set();
    if (L.vortex.length) r.add(1);
    if (L.spirits.length || L.guard) r.add(2);
    if (L.brambles.length) r.add(3);
    if (L.wisps.length) { r.add(4); r.add(2); }
    if (L.currents.length || L.bolts.length) r.add(5);
    return [...r].filter(elementUnlocked);
  }

  function start(n) {
    if (!avail(n) && !isDone(n)) { toast('Bu bölüm henüz kilitli'); return; }
    UI.stopAnim(); stop();
    Sound.init();
    const L = genLevel(n), i = L.i;
    const rec = recommended(L);
    let el = elementUnlocked(WORLDS[i].el) && WORLDS[i].el ? WORLDS[i].el : 0;
    if (rec.length && !rec.includes(el)) el = rec[0];
    const st = stats(el);
    run = { n, L, x: L.start.x, y: L.start.y, face: L.harbor.x >= L.start.x ? 1 : -1, tilt: 0, path: [], drawing: false, energy: st.maxE, maxE: st.maxE,
      el, st, crashes: 0, got: 0, t: 0, shake: 0, inv: 0, shieldT: 0, parts: [], over: false, started: false, hint: null, hintT: 0,
      msg: '', msgT: 0, swCd: 0, rec, harborMsgT: 0, lastSeedT: 0, tut: n === 1 && !s.tut.draw ? 1 : 0, demo: null, slow: 1 };
    s.stats.runs++; s.lastWorld = i; saveSoon();
    if (run.tut) { const rt = solveRoute(buildGrid(L, true), L.start, L.seeds, L.harbor); run.demo = rt ? rt.path : null; }
    buildDom();
    makeBg();
    Sound.music(true, i);
    paused = false; lastT = 0;
    // giriş mesajları
    if (run.tut) say('Parmağını gemiden başlatıp bir rüzgâr yolu çiz ✍️', 99);
    else if (n === 2 && !s.tut.rock) { say('Kayalara çarpma! Çarpışma enerjini azaltır.', 5); s.tut.rock = 1; }
    else if (n === 4 && !s.tut.hint) { say('Takılırsan 💡 ipucu, gemine en iyi yolu gösterir.', 5); s.tut.hint = 1; }
    else if (L.boss) { say(`⚠️ Muhafız! ${L.seeds.length} tohumu topla, şok dalgalarından kaç.`, 4); Sound.fx.boss(); }
    else if (L.secret) say('🌫️ Gizli bölüm: sisin içindeki parıltıları takip et.', 4);
    if (i > 0 && !s.seenWorld[i]) { s.seenWorld[i] = 1; saveSoon(); paused = true; UI.worldIntro(i, () => { paused = false; }); }
    raf = requestAnimationFrame(frame);
  }

  function buildDom() {
    const v = $('view'); v.className = 'play'; document.body.classList.add('playing');
    $('nav').classList.add('hide'); $('topbar').classList.add('hide');
    const L = run.L, Wd = WORLDS[L.i];
    const stg = `background:linear-gradient(${Wd.sky[0]} 0%,${Wd.sky[0]} 20%,${Wd.sky[1]} 80%,${Wd.sky[1]} 100%)`;
    const sub = L.boss ? '👑 Muhafız' : L.secret ? '🌫️ Gizli bölüm' : `Bölüm ${L.j + 1}/25`;
    v.innerHTML = `<div class="hud">
      <button class="ib" id="bPause" aria-label="Duraklat">⏸</button>
      <div class="title">${Wd.icon} ${esc(Wd.name)} · ${run.n}<small>${sub}</small></div>
      <div class="seeds" id="hSeeds">✦ 0/${L.seeds.length}</div>
      <div class="ebar"><i id="hE" style="width:100%"></i><span id="hEt">100</span></div>
      <button class="ib" id="bHint" aria-label="İpucu">💡<span class="n" id="hHint"></span></button>
    </div>
    <div class="stage" id="stage" style="${stg}"><canvas id="cv" aria-label="Oyun alanı: rüzgâr yolu çiz"></canvas><div class="float hide" id="fmsg"></div></div>
    <div class="elbar" id="elbar">${ELEMENTS.map((e, k) => `<button class="el ${k === run.el ? 'on' : ''} ${run.rec.includes(k) ? 'rec' : ''}" data-k="${k}" ${elementUnlocked(k) ? '' : 'disabled'} aria-label="${e.name}" title="${e.name}: ${e.desc}">${elementUnlocked(k) ? e.icon : '🔒'}</button>`).join('')}</div>`;
    $('bPause').onclick = () => { Sound.fx.click(); pause(); };
    $('bHint').onclick = hint;
    $('elbar').onclick = e => { const b = e.target.closest('.el'); if (b && !b.disabled) setElement(+b.dataset.k); };
    updateHintBadge();
    cv = $('cv'); g = cv.getContext('2d');
    fit(); ro = new ResizeObserver(fit); ro.observe($('stage'));
    cv.addEventListener('pointerdown', pDown); cv.addEventListener('pointermove', pMove);
    cv.addEventListener('pointerup', pUp); cv.addEventListener('pointercancel', pUp); cv.addEventListener('lostpointercapture', pUp);
  }
  function fit() {
    const st = $('stage'); if (!st || !cv) return;
    const r = st.getBoundingClientRect(); if (!r.width || !r.height) return;
    scale = Math.min(r.width / W, r.height / H); dpr = Math.min(window.devicePixelRatio || 1, 2.5);
    cv.style.width = r.width + 'px'; cv.style.height = r.height + 'px';
    cv.width = Math.round(r.width * dpr); cv.height = Math.round(r.height * dpr);
    EW = r.width / scale; EH = r.height / scale; ox = (EW - W) / 2; oy = (EH - H) / 2;
    makeBg();
  }
  function makeBg() {   // gökyüzü tüm sahneyi kaplar; oyun alanı ortadadır
    if (!run) return;
    bg = document.createElement('canvas'); bg.width = Math.ceil(EW * 2); bg.height = Math.ceil(EH * 2);
    const c = bg.getContext('2d'); c.scale(2, 2); Art.sky(c, EW, EH, run.L.i, run.n);
  }
  function updateHintBadge() { const h = $('hHint'); if (h) h.textContent = s.hints > 0 ? s.hints : '2💎'; }

  function stop() {
    cancelAnimationFrame(raf); raf = 0; if (ro) { ro.disconnect(); ro = null; }
    run = null; cv = null; g = null; document.body.classList.remove('playing');
    $('nav').classList.remove('hide'); $('topbar').classList.remove('hide');
  }
  function exit() { stop(); Sound.music(true, s.lastWorld); }

  function say(text, secs = 3) { if (!run) return; run.msg = text; run.msgT = secs; const f = $('fmsg'); if (f) { f.textContent = text; f.classList.remove('hide'); f.style.opacity = 1; } }

  /* --- giriş --- */
  const pt = e => { const b = cv.getBoundingClientRect(); return { x: clamp((e.clientX - b.left) / scale - ox, 4, W - 4), y: clamp((e.clientY - b.top) / scale - oy, 4, H - 4) }; };
  function pDown(e) {
    if (!run || run.over || paused) return; e.preventDefault();
    try { cv.setPointerCapture(e.pointerId); } catch (er) { }
    Sound.init();
    run.drawing = true; run.pid = e.pointerId; run.path = [pt(e)]; Sound.fx.draw();
  }
  function pMove(e) {
    if (!run || !run.drawing || e.pointerId !== run.pid) return; e.preventDefault();
    const evs = e.getCoalescedEvents ? e.getCoalescedEvents() : [e];
    for (const ev of evs) {
      const p = pt(ev), q = run.path[run.path.length - 1];
      if (!q || dist(p.x, p.y, q.x, q.y) > 6 && run.path.length < 400) run.path.push(p);
    }
  }
  function pUp(e) {
    if (!run || !run.drawing || (e.pointerId !== undefined && e.pointerId !== run.pid)) return;
    run.drawing = false;
    run.path = run.path.filter(Boolean);
    if (!run.path.length) return;
    if (run.path.length >= 3) run.path = chaikin(run.path);   // tek dokunuş: gemi o noktaya gider
    run.started = true; Sound.fx.release();
    if (run.tut === 1) { run.tut = 2; s.tut.draw = 1; saveSoon(); run.demo = null; say('Harika! Gemi rüzgârını izler. 3 ışık tohumunu topla.', 4); }
  }
  function chaikin(p) {
    if (p.length < 3) return p;
    let a = p;
    for (let it = 0; it < 2; it++) {
      const o = [a[0]];
      for (let k = 0; k < a.length - 1; k++) { const P = a[k], Q = a[k + 1]; o.push({ x: P.x * .75 + Q.x * .25, y: P.y * .75 + Q.y * .25 }, { x: P.x * .25 + Q.x * .75, y: P.y * .25 + Q.y * .75 }); }
      o.push(a[a.length - 1]); a = o;
    }
    return a;
  }

  function setElement(k) {
    if (!run || run.over || k === run.el || !elementUnlocked(k)) return;
    if (run.swCd > 0) return;
    if (run.started) { if (run.energy <= SWITCH_COST + 1) { say('Element değiştirmek için enerji yetmiyor', 2); return; } run.energy -= SWITCH_COST; }
    run.el = k; run.st = stats(k); run.swCd = .4; Sound.fx.sw();
    for (let a = 0; a < 16; a++) part(run.x, run.y, ELEMENTS[k].color, 90, .6);
    document.querySelectorAll('#elbar .el').forEach(b => b.classList.toggle('on', +b.dataset.k === k));
    say(`${ELEMENTS[k].icon} ${ELEMENTS[k].name}: ${ELEMENTS[k].desc}`, 2.5);
  }
  function hint() {
    if (!run || run.over || paused) return;
    if (s.hints > 0) s.hints--; else if (s.gems >= 2) s.gems -= 2; else { say('İpucu için 2 💎 gerekir', 2); return; }
    Sound.fx.click(); saveSoon(); updateHintBadge(); updateTop();
    const L = run.L, rest = L.seeds.filter(q => !q.got);
    const rt = solveRoute(buildGrid(L, elementUnlocked(3)), { x: run.x, y: run.y }, rest, L.harbor);
    if (rt) { run.hint = rt.path; run.hintT = 7; const r = run.rec.filter(k => k !== run.el); say(r.length ? `Önerilen element: ${ELEMENTS[r[0]].icon} ${ELEMENTS[r[0]].name}` : 'Altın çizgiyi takip et!', 3); }
    else say('Buradan yol bulunamadı — yeniden başlamayı dene', 3);
  }
  function pause() {
    if (!run || run.over || paused) return; paused = true; run.drawing = false;
    UI.pauseMenu(run.n, () => { paused = false; lastT = 0; });
  }

  /* --- parçacıklar --- */
  function part(x, y, c, sp = 60, life = .8, r = 2.5) { if (run.parts.length > 400) return; const a = Math.random() * TAU, v = Math.random() * sp; run.parts.push({ x, y, vx: Math.cos(a) * v, vy: Math.sin(a) * v, life, max: life, c, r }); }

  function clearPath() { if (run && !run.drawing) run.path = []; }   // çizim sürerken parmağın yolu silinmez
  /* --- çarpışma --- */
  function crash(dmg, nx, ny, what) {
    const r = run; if (r.inv > 0) return false;
    if (r.el === 4 && r.shieldT <= 0) { r.shieldT = 5; r.inv = .6; Sound.fx.shield(); for (let a = 0; a < 20; a++) part(r.x, r.y, '#a3ff9d', 120, .6); say('🌱 Kalkan darbeyi emdi!', 1.5); return true; }
    r.energy -= dmg; r.crashes++; r.inv = .8; r.shake = 9; clearPath(); s.stats.crashes++;
    Sound.fx.crash(); vibrate(60);
    for (let a = 0; a < 18; a++) part(r.x, r.y, a % 2 ? '#ffffff' : '#ffb04f', 140, .6, 3);
    if (nx !== undefined) { r.x += nx * 6; r.y += ny * 6; }
    if (what && r.crashes <= 2) say(what, 2);
    return true;
  }

  /* --- güncelleme --- */
  function update(dt) {
    const r = run, L = r.L, st = r.st;
    r.slow = r.drawing ? .3 : 1;
    const dh = dt * r.slow;
    r.t += dt; r.inv = Math.max(0, r.inv - dt); r.swCd = Math.max(0, r.swCd - dt); r.shake = Math.max(0, r.shake - dt * 30);
    if (r.shieldT > 0) { r.shieldT -= dt; if (r.shieldT <= 0) { r.shieldT = 0; if (r.el === 4) say('🌱 Kalkan yenilendi', 1); } }
    if (r.msgT > 0) { r.msgT -= dt; if (r.msgT <= 0) { const f = $('fmsg'); if (f) f.style.opacity = 0; } }
    if (r.hintT > 0) { r.hintT -= dt; if (r.hintT <= 0) r.hint = null; }

    // gemi hareketi
    let speed = st.speed, inVortex = false;
    for (const v of L.vortex) if (dist(r.x, r.y, v.x, v.y) < v.r) inVortex = true;
    if (inVortex && r.el !== 1) { speed *= .45; r.energy -= 5 * dh; if (Math.random() < .3) part(r.x, r.y, '#e8c27a', 40, .5); }
    const ox = r.x, oy = r.y;
    if (!r.drawing && r.path.length) {
      let move = speed * dt;
      while (move > 0 && r.path.length) {
        const p = r.path[0], dx = p.x - r.x, dy = p.y - r.y, d = Math.hypot(dx, dy);
        if (d <= move) { r.x = p.x; r.y = p.y; move -= d; r.path.shift(); }
        else { r.x += dx / d * move; r.y += dy / d * move; move = 0; }
      }
    }
    // akıntılar
    if (r.el !== 5) for (const c of L.currents) if (r.x > c.x && r.x < c.x + c.w && r.y > c.y && r.y < c.y + c.h) { r.x += c.dx * c.str * dh; r.y += c.dy * c.str * dh; if (Math.random() < .2) part(r.x, r.y, '#ffffff', 30, .4, 1.5); }
    r.x = clamp(r.x, 12, W - 12); r.y = clamp(r.y, 14, H - 12);
    const moved = dist(r.x, r.y, ox, oy);
    r.energy -= moved * L.drainPerPx * st.drain;
    if (r.started && !r.path.length && !r.drawing) r.energy -= 1.2 * dt;
    const vx = (r.x - ox) / Math.max(dt, 1e-4);
    if (Math.abs(vx) > 8) r.face = vx > 0 ? 1 : -1;
    r.tilt = lerp(r.tilt, clamp(vx / 600, -.25, .25), .15);
    if (moved > .5 && Math.random() < .7) part(r.x - r.face * 14, r.y + 4, ELEMENTS[r.el].color, 15, .7, 2);

    // tehlikeler
    const freezeR = 85;
    for (const sp of L.spirits) {
      if (sp.frozen > 0) sp.frozen -= dt; else sp.ph += sp.sp * dh * 2;
      if (r.el === 2 && sp.frozen <= 0 && dist(r.x, r.y, sp.x, sp.y) < freezeR) { sp.frozen = 2.8; Sound.fx.freeze(); for (let a = 0; a < 10; a++) part(sp.x, sp.y, '#cff4ff', 60, .6); }
      const k = (1 - Math.cos(sp.ph)) / 2; sp.x = lerp(sp.x0, sp.x1, k); sp.y = lerp(sp.y0, sp.y1, k);
      const d = dist(r.x, r.y, sp.x, sp.y);
      if (sp.frozen <= 0 && d < 13 + 10) crash(st.crashDmg + 2, (r.x - sp.x) / (d || 1), (r.y - sp.y) / (d || 1), '❄️ Buz ruhu! BUZ elementi onları dondurur.');
    }
    for (const w of L.wisps) {
      if (w.gone > 0) { w.gone = Math.min(1, w.gone + dt * 1.5); continue; }
      if (w.frozen > 0) w.frozen -= dt;
      else {
        const dS = dist(r.x, r.y, w.x, w.y), toShip = dS < 150 && r.started;
        const tx = toShip ? r.x : w.hx, ty = toShip ? r.y : w.hy, d = dist(tx, ty, w.x, w.y), sp = (toShip ? 34 : 22) * dh;
        if (d > 1) { w.x += (tx - w.x) / d * Math.min(sp, d); w.y += (ty - w.y) / d * Math.min(sp, d); }
      }
      if (r.el === 2 && w.frozen <= 0 && dist(r.x, r.y, w.x, w.y) < freezeR) { w.frozen = 2.8; Sound.fx.freeze(); }
      const d = dist(r.x, r.y, w.x, w.y);
      if (w.frozen <= 0 && d < 12 + 10 && r.inv <= 0) { crash(st.crashDmg + 2, (r.x - w.x) / (d || 1), (r.y - w.y) / (d || 1), '👻 Hayalet! YAŞAM kalkanı ya da BUZ işe yarar.'); w.gone = .01; }
    }
    for (const b of L.brambles) {
      if (b.burn) { if (b.burn < 1) { b.burn += dt * 1.4; if (Math.random() < .8) { const k = Math.random(); part(lerp(b.ax, b.bx, k), lerp(b.ay, b.by, k), Math.random() < .5 ? '#ff7a2a' : '#ffd24a', 50, .7, 3); } } continue; }
      const d = segDist(r.x, r.y, b.ax, b.ay, b.bx, b.by);
      if (d < 9 + 10) {
        if (r.el === 3) { b.burn = .01; Sound.fx.burn(); }
        else {
          const dx = b.bx - b.ax, dy = b.by - b.ay, l2 = dx * dx + dy * dy, tt = clamp(((r.x - b.ax) * dx + (r.y - b.ay) * dy) / l2, 0, 1);
          const cx = b.ax + dx * tt, cy = b.ay + dy * tt, nd = Math.hypot(r.x - cx, r.y - cy) || 1, nx = (r.x - cx) / nd, ny = (r.y - cy) / nd;
          r.x = cx + nx * 20; r.y = cy + ny * 20;
          crash(st.crashDmg, nx, ny, '🌿 Dikenler! ATEŞ elementiyle yakabilirsin.'); clearPath();
        }
      }
    }
    for (const b of L.bolts) {
      const per = b.per, loc = (r.t + b.off) % per, cyc = Math.floor((r.t + b.off) / per);
      b.state = loc < .35 ? 2 : loc > per - 1.3 ? (loc - (per - 1.3)) / 1.3 : 0;
      if (b.state === 2 && b.cyc !== cyc) { b.cyc = cyc; if (dist(b.x, b.y, r.x, r.y) < b.r + 30) Sound.fx.zap(); for (let a = 0; a < 10; a++) part(b.x, b.y, '#fffbd0', 80, .4); }
      if (b.state === 2 && b.hit !== cyc && r.el !== 5 && dist(b.x, b.y, r.x, r.y) < b.r + 6) { b.hit = cyc; crash(st.crashDmg + 4, undefined, undefined, '⚡ Yıldırım! FIRTINA elementi bağışıktır.'); }
    }
    const gd = L.guard;
    if (gd) {
      gd.fcd = Math.max(0, (gd.fcd || 0) - dt);
      if (gd.frozen > 0) gd.frozen -= dt;
      else {
        gd.ph += dh; gd.x = W / 2 + gd.ax * Math.sin(gd.ph * gd.fx * 1.4); gd.y = H / 2 - 10 + gd.ay * Math.sin(gd.ph * gd.fy * 1.4 + 1);
        gd.waveT -= dh;
        if (gd.waveT <= 0) { gd.waveT = 3.6 - L.i * .12; gd.waves.push({ x: gd.x, y: gd.y, r: gd.r }); Sound.fx.wave(); }
      }
      if (r.el === 2 && gd.frozen <= 0 && gd.fcd <= 0 && dist(r.x, r.y, gd.x, gd.y) < 100) { gd.frozen = 2.2; gd.fcd = 5; Sound.fx.freeze(); }
      gd.look = Math.atan2(r.y - gd.y, r.x - gd.x);
      for (const wv of gd.waves) {
        wv.r += 105 * dh;
        if (!wv.hit && Math.abs(dist(r.x, r.y, wv.x, wv.y) - wv.r) < 8) { wv.hit = 1; crash(st.crashDmg + 3, undefined, undefined, '💥 Şok dalgası! Halkalar arasındaki boşluktan geç.'); }
      }
      gd.waves = gd.waves.filter(w => w.r < 210);
      const d = dist(r.x, r.y, gd.x, gd.y);
      if (d < gd.r + 12) { const nx = (r.x - gd.x) / (d || 1), ny = (r.y - gd.y) / (d || 1); r.x = gd.x + nx * (gd.r + 13); r.y = gd.y + ny * (gd.r + 13); if (gd.frozen <= 0) crash(st.crashDmg + 4, nx, ny); clearPath(); }
    }
    // kayalar
    for (const o of L.rocks) {
      const d = dist(r.x, r.y, o.x, o.y);
      if (d < o.r + 10) {
        const nx = (r.x - o.x) / (d || 1), ny = (r.y - o.y) / (d || 1);
        r.x = o.x + nx * (o.r + 11); r.y = o.y + ny * (o.r + 11);
        crash(st.crashDmg, nx, ny, '🪨 Kayaya çarptın! Yeni bir yol çiz.'); clearPath();
      }
    }
    r.x = clamp(r.x, 12, W - 12); r.y = clamp(r.y, 14, H - 12);
    // tohumlar
    for (const sd of L.seeds) if (!sd.got && dist(r.x, r.y, sd.x, sd.y) < st.pickR) {
      sd.got = true; r.got++; s.stats.seeds++; Sound.fx.seed(r.got - 1); vibrate(20);
      for (let a = 0; a < 24; a++) part(sd.x, sd.y, a % 3 ? '#ffe27a' : '#ffffff', 110, .8, 2.5);
      if (r.got === L.seeds.length) { say('✨ Liman parladı! Şimdi limana uç.', 3); Sound.fx.harbor(); }
    }
    // liman
    r.harborMsgT = Math.max(0, r.harborMsgT - dt);
    if (dist(r.x, r.y, L.harbor.x, L.harbor.y + 6) < st.harborR) {
      if (r.got === L.seeds.length) return win();
      if (!r.harborMsgT) { say(`Önce tüm ışık tohumlarını topla (${r.got}/${L.seeds.length})`, 2); r.harborMsgT = 3; }
    }
    if (r.energy <= 0) { r.energy = 0; return lose(); }
    // parçacıklar
    for (const p of r.parts) { p.x += p.vx * dt; p.y += p.vy * dt; p.vx *= .94; p.vy *= .94; p.life -= dt; }
    r.parts = r.parts.filter(p => p.life > 0);
    // HUD
    const pct = clamp(r.energy / 100, 0, 1.5);
    const he = $('hE'); if (he) { he.style.width = Math.min(100, r.energy / r.maxE * 100) + '%'; he.classList.toggle('low', r.energy < 25); $('hEt').textContent = Math.ceil(r.energy); }
    const hs = $('hSeeds'); if (hs) hs.textContent = `✦ ${r.got}/${L.seeds.length}`;
    return pct;
  }

  /* --- çizim --- */
  function draw() {
    const r = run, L = r.L, t = r.t, i = L.i;
    g.setTransform(scale * dpr, 0, 0, scale * dpr, ox * scale * dpr, oy * scale * dpr);
    g.save();
    if (r.shake > 0) g.translate((Math.random() - .5) * r.shake, (Math.random() - .5) * r.shake);
    if (bg) g.drawImage(bg, -ox, -oy, EW, EH);
    g.save(); g.translate(-ox, -oy); Art.clouds(g, EW, EH, t, .28, 5, i + 11); g.restore();
    if (ox > 1 || oy > 1) { g.fillStyle = 'rgba(10,20,50,.16)'; g.beginPath(); g.rect(-ox, -oy, EW, EH); g.rect(0, 0, W, H); g.fill('evenodd'); }
    for (const c of L.currents) Art.current(g, c, t, r.el === 5);
    for (const v of L.vortex) Art.vortex(g, v, t, i);
    for (const b of L.bolts) Art.bolt(g, b, t, b.state, 'ground');
    Art.harbor(g, L.harbor, t, r.got === L.seeds.length, r.st.harborR, i);
    for (const o of L.rocks) Art.rock(g, o, i, t);
    for (const b of L.brambles) if (!b.burn || b.burn < 1) Art.bramble(g, b, t);
    for (const sd of L.seeds) if (!sd.got) Art.seed(g, sd, t, i);
    for (const sp of L.spirits) Art.spirit(g, sp, t);
    for (const w of L.wisps) Art.wisp(g, w, t);
    if (L.guard) Art.guardian(g, L.guard, t, i);
    // ipucu yolu
    if (r.hint) drawLine([{ x: r.x, y: r.y }, ...r.hint.slice(1)], `rgba(255,215,80,${Math.min(1, r.hintT) * .85})`, 4, [2, 9], -t * 40);
    // demo yolu (öğretici)
    if (r.demo) {
      drawLine(r.demo, 'rgba(255,255,255,.55)', 3, [2, 10], -t * 30);
      const len = pathLen(r.demo), k = (t * 160) % (len + 160), p = pointAt(r.demo, Math.min(k, len));
      hand(p.x, p.y, k > len ? .3 : 1);
    }
    // oyuncunun rüzgâr yolu
    if (r.path.length) {
      const col = ELEMENTS[r.el].color, pts = [{ x: r.x, y: r.y }, ...r.path];
      drawLine(pts, Art.rgba(col, .35), 10, null, 0);
      drawLine(pts, col, 3.5, [10, 7], -t * 60);
      const e = r.path[r.path.length - 1]; Art.circ(g, e.x, e.y, 5, col);
    }
    // parçacıklar
    for (const p of r.parts) { g.globalAlpha = clamp(p.life / p.max, 0, 1); Art.circ(g, p.x, p.y, p.r * (.5 + p.life / p.max * .5), p.c); }
    g.globalAlpha = 1;
    // gemi
    const blink = r.inv > 0 && Math.floor(t * 20) % 2;
    if (!blink) Art.ship(g, r.x, r.y - 4, r.face, r.tilt, t, s.sail, { gem: s.gear * .08, elColor: ELEMENTS[r.el].color });
    if (r.el === 4 && r.shieldT <= 0) { g.strokeStyle = `rgba(163,255,157,${.5 + Math.sin(t * 5) * .2})`; g.lineWidth = 2; g.beginPath(); g.arc(r.x, r.y - 6, 26, 0, TAU); g.stroke(); }
    if (r.el === 2) { g.strokeStyle = 'rgba(180,240,255,.18)'; g.lineWidth = 1; g.setLineDash([2, 6]); g.beginPath(); g.arc(r.x, r.y, 85, 0, TAU); g.stroke(); g.setLineDash([]); }
    // yıldırım bulutları üstte
    for (const b of L.bolts) Art.bolt(g, b, t, b.state, 'sky');
    // sis
    if (L.secret) {
      g.save(); g.fillStyle = 'rgba(15,10,35,.9)';
      g.beginPath(); g.rect(-ox - 10, -oy - 10, EW + 20, EH + 20);
      const holes = [[r.x, r.y, 95 + s.gear * 2], [L.harbor.x, L.harbor.y, 48]];
      for (const [hx, hy, hr] of holes) { g.moveTo(hx + hr, hy); g.arc(hx, hy, hr, 0, TAU, true); }
      g.fill('evenodd');
      for (const [hx, hy, hr] of holes) { const gr = g.createRadialGradient(hx, hy, hr * .6, hx, hy, hr); gr.addColorStop(0, 'rgba(15,10,35,0)'); gr.addColorStop(1, 'rgba(15,10,35,.9)'); g.fillStyle = gr; g.beginPath(); g.arc(hx, hy, hr, 0, TAU); g.fill(); }
      g.restore();
      for (const sd of L.seeds) if (!sd.got && dist(sd.x, sd.y, r.x, r.y) > 80) { const a = .35 + Math.sin(t * 4 + sd.ph) * .25; Art.circ(g, sd.x, sd.y, 3, `rgba(255,230,120,${a})`); }
    }
    g.restore();
    if (r.drawing) { g.fillStyle = 'rgba(160,220,255,.08)'; g.fillRect(-ox, -oy, EW, EH); }
  }
  function drawLine(pts, col, w, dash, off) {
    if (pts.length < 2) return;
    g.strokeStyle = col; g.lineWidth = w; g.lineCap = 'round'; g.lineJoin = 'round';
    if (dash) { g.setLineDash(dash); g.lineDashOffset = off; }
    g.beginPath(); g.moveTo(pts[0].x, pts[0].y); for (let k = 1; k < pts.length; k++) g.lineTo(pts[k].x, pts[k].y); g.stroke(); g.setLineDash([]);
  }
  function pathLen(p) { let l = 0; for (let k = 1; k < p.length; k++) l += dist(p[k].x, p[k].y, p[k - 1].x, p[k - 1].y); return l; }
  function pointAt(p, d) { for (let k = 1; k < p.length; k++) { const l = dist(p[k].x, p[k].y, p[k - 1].x, p[k - 1].y); if (d <= l) return { x: lerp(p[k - 1].x, p[k].x, d / l), y: lerp(p[k - 1].y, p[k].y, d / l) }; d -= l; } return p[p.length - 1]; }
  function hand(x, y, a) {
    g.save(); g.globalAlpha = a; g.translate(x, y);
    Art.circ(g, 0, 0, 9, 'rgba(255,255,255,.35)');
    g.fillStyle = '#ffe0c0'; g.strokeStyle = '#8a5a3a'; g.lineWidth = 1.5;
    g.beginPath(); g.roundRect ? g.roundRect(-4, 0, 8, 18, 4) : g.rect(-4, 0, 8, 18); g.fill(); g.stroke();
    g.beginPath(); g.roundRect ? g.roundRect(-8, 12, 18, 16, 6) : g.rect(-8, 12, 18, 16); g.fill(); g.stroke();
    g.restore();
  }

  function frame(ts) {
    if (!run) return;
    raf = requestAnimationFrame(frame);
    const dt = lastT ? Math.min(.05, (ts - lastT) / 1000) : 0; lastT = ts;
    if (!g) return;
    if (!paused && !run.over && dt > 0) update(dt);
    if (run && g) draw();
  }

  /* --- sonuç --- */
  function starsFor(r) { if (r.energy >= 40 && r.crashes === 0) return 3; if (r.energy >= 25) return 2; return 1; }
  function win() {
    const r = run; r.over = true; Sound.fx.win(); vibrate([30, 40, 30]);
    const n = r.n, prev = s.stars[n] || 0, st = starsFor(r), first = !prev;
    let gold, gems = 0, xp;
    if (first) {
      gold = 60 + n * 1.5 + (r.L.boss ? 150 : 0) + (r.L.secret ? 60 : 0); xp = 30 + n * .6 + (r.L.boss ? 60 : 0);
      gems = r.L.boss ? 5 : r.L.secret ? 3 : n % 5 === 0 ? 1 : 0;
    } else { gold = 15 + Math.max(0, st - prev) * 20; xp = 8; }
    gold *= 1 + s.build[0] * .04; xp *= 1 + s.build[4] * .06;
    if (st === 3) gold += s.build[8] * 5;
    s.stars[n] = Math.max(prev, st); s.stats.wins++;
    pruneOld(); for (const e of EVENTS) { const k = eventKey(e.d); s.events[k] = (s.events[k] || 0) + 1; }
    addReward(gold, gems, xp); checkAchievements(); save();
    for (let a = 0; a < 60; a++) part(r.L.harbor.x, r.L.harbor.y, ['#ffe27a', '#fff', '#9fe8ff', '#a3ff9d'][a % 4], 160, 1.2, 3);
    setTimeout(() => { if (run && run.n === n) UI.result(true, n, { stars: st, prev, gold: Math.round(gold), gems, xp: Math.round(xp), energy: Math.ceil(r.energy), crashes: r.crashes }); }, 700);
  }
  function lose() {
    const r = run; r.over = true; Sound.fx.fail(); vibrate(120); save();
    setTimeout(() => { if (run && run.n === r.n) UI.result(false, r.n, { got: r.got, total: r.L.seeds.length }); }, 500);
  }

  document.addEventListener('visibilitychange', () => { if (document.hidden) { Sound.suspend(true); if (run && !run.over && !paused) pause(); } else Sound.suspend(false); });

  // test/hata ayıklama kancası
  window.__wt = { get run() { return run; }, start, solveFor: () => run && solveRoute(buildGrid(run.L, true), { x: run.x, y: run.y }, run.L.seeds.filter(q => !q.got), run.L.harbor) };
  return { start, stop, exit, get active() { return !!run; }, setPaused: v => { paused = v; lastT = 0; } };
})();
