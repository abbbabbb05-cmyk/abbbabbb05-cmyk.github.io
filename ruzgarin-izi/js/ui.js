'use strict';
/* Arayüz: ekranlar, pencereler, menüler */
let toastTimer = 0;
function toast(t) { const el = $('toast'); el.textContent = t; el.classList.add('show'); clearTimeout(toastTimer); toastTimer = setTimeout(() => el.classList.remove('show'), 2600); }
function updateTop() {
  $('pgold').textContent = '🪙 ' + fmt(s.gold); $('pgem').textContent = '💎 ' + fmt(s.gems);
  const l = playerLevel(); $('plv').textContent = l;
  $('pxp').style.width = clamp((s.xp - xpFor(l)) / (xpFor(l + 1) - xpFor(l)) * 100, 0, 100) + '%';
  UI.badges && UI.badges();
}

const UI = (() => {
  let screen = 'map', animRaf = 0, worldView = -1;
  const NAV = [['map', '🗺️', 'Harita'], ['town', '🏝️', 'Kasaba'], ['hero', '🧙', 'Kahraman'], ['events', '🎪', 'Etkinlik'], ['shop', '🎁', 'Pazar'], ['settings', '⚙️', 'Ayarlar']];
  const thumbCache = new Map();

  function anim(fn) { cancelAnimationFrame(animRaf); const loop = ts => { if (fn(ts / 1000) !== false) animRaf = requestAnimationFrame(loop); }; animRaf = requestAnimationFrame(loop); }
  function stopAnim() { cancelAnimationFrame(animRaf); animRaf = 0; }
  function hiCanvas(cv, w, h) { const d = Math.min(devicePixelRatio || 1, 2); cv.width = w * d; cv.height = h * d; const g = cv.getContext('2d'); g.setTransform(d, 0, 0, d, 0, 0); return g; }

  function buildNav() {
    $('nav').innerHTML = NAV.map(([id, ic, t]) => `<button data-s="${id}" aria-label="${t}"><span>${ic}</span>${t}</button>`).join('');
    $('nav').onclick = e => { const b = e.target.closest('button'); if (b) { Sound.init(); Sound.fx.click(); worldView = -1; show(b.dataset.s); } };
  }
  function badges() {
    const nb = $('nav'); if (!nb) return;
    const dot = (id, on) => { const b = nb.querySelector(`[data-s="${id}"]`); if (!b) return; let d = b.querySelector('.dot'); if (on && !d) { d = document.createElement('i'); d.className = 'dot'; b.appendChild(d); } if (!on && d) d.remove(); };
    dot('events', EVENTS.some(e => canClaim(e)) || s.daily.last !== dayKey());
    dot('town', canCollect(3) || canCollect(5) || s.build.some(l => l < MAX_BUILD && s.gold >= buildCost(l)));
    dot('hero', s.gear < MAX_GEAR && s.gold >= gearCost(s.gear));
  }
  function show(name) {
    stopAnim(); if (Game.active) Game.stop();
    screen = name; const v = $('view'); v.className = ''; v.scrollTop = 0;
    $('nav').querySelectorAll('button').forEach(b => b.classList.toggle('on', b.dataset.s === name));
    ({ map: worldView >= 0 ? () => worldScreen(worldView) : mapScreen, town: townScreen, hero: heroScreen, events: eventsScreen, shop: shopScreen, settings: settingsScreen })[name]();
    updateTop();
  }

  /* ---------- Başlık ---------- */
  function title() {
    const wrap = document.createElement('div'); wrap.className = 'title-wrap';
    wrap.innerHTML = `<canvas></canvas><div class="logo"><h1>RÜZGÂRIN<br>İZİ</h1><p>GÖKYÜZÜNÜN SON MUHAFIZI</p></div><button class="btn gold">▶ OYNA</button>`;
    $('app').appendChild(wrap);
    const cv = wrap.querySelector('canvas');
    let g, w, h, bgc;
    const size = () => { const r = wrap.getBoundingClientRect(); w = r.width; h = r.height; g = hiCanvas(cv, w, h); bgc = document.createElement('canvas'); const bg2 = hiCanvas(bgc, w, h); Art.sky(bg2, w, h, 0, 4); };
    size(); addEventListener('resize', size);
    let alive = true;
    const loop = ts => {
      if (!alive) return; const t = ts / 1000;
      g.drawImage(bgc, 0, 0, w, h);
      Art.clouds(g, w, h, t, .5, 7, 5);
      const Wd = WORLDS[0];
      Art.island(g, w * .2, h * .62 + Math.sin(t) * 3, w * .14, Wd.land, Wd.rock2);
      Art.island(g, w * .82, h * .5 + Math.sin(t + 1) * 3, w * .11, Wd.land, Wd.rock2);
      Art.island(g, w * .55, h * .78 + Math.sin(t + 2) * 3, w * .2, Wd.land, Wd.rock2);
      for (let k = 0; k < 3; k++) Art.seed(g, { x: w * (.3 + k * .2), y: h * (.42 + Math.sin(k * 2) * .05), ph: k }, t, 0);
      const sx = (t * 40) % (w + 120) - 60; Art.ship(g, sx, h * .35 + Math.sin(t * 1.5) * 12, 1, Math.sin(t * 1.5) * .06, t, s.sail, { scale: 2.2, noShadow: true });
      requestAnimationFrame(loop);
    };
    requestAnimationFrame(loop);
    wrap.querySelector('.btn').onclick = () => {
      Sound.init(); Sound.fx.click(); Sound.music(true, s.lastWorld || 0);
      alive = false; removeEventListener('resize', size); wrap.remove();
      if (!s.tut.draw) Game.start(1); else show('map');
      dailyPrompt();
    };
  }
  function dailyPrompt() { if (s.tut.draw && s.daily.last !== dayKey()) setTimeout(() => { if (!Game.active && $('modal').classList.contains('hide')) toast('🎁 Günlük hediyen seni bekliyor (Etkinlik)'); }, 1200); }

  /* ---------- Harita ---------- */
  function mapScreen() {
    const cur = currentLevel(), cw = worldOf(cur);
    const allDone = isDone(TOTAL_LEVELS);
    $('view').innerHTML = `<div class="panel row"><div class="grow"><h2>☁️ Gökyüzü Atlası</h2><p class="muted">Rüzgâr yolları çiz, ışık tohumlarını topla, limana ulaş. ⭐ ${totalStars()}/${TOTAL_LEVELS * 3}</p></div>
      <button class="btn gold" id="goCur">${allDone ? '👑 Tamamlandı' : '▶ ' + cur}</button></div>
      <div id="worlds"></div>`;
    $('goCur').onclick = () => { Sound.fx.click(); Game.start(cur); };
    const box = $('worlds');
    WORLDS.forEach((Wd, i) => {
      const open = worldOpen(i), b = document.createElement('button');
      b.className = 'world' + (open ? '' : ' locked');
      const cv = document.createElement('canvas'); cv.width = 720; cv.height = 300;
      const key = i + ':' + s.sail;
      if (!thumbCache.has(key)) { const c2 = document.createElement('canvas'); c2.width = 360; c2.height = 150; Art.worldThumb(c2, i); thumbCache.set(key, c2); }
      cv.getContext('2d').drawImage(thumbCache.get(key), 0, 0, 720, 300);
      b.appendChild(cv);
      b.insertAdjacentHTML('beforeend', `<span class="num">Dünya ${i + 1} · ${i * 30 + 1}–${i * 30 + 30}</span><div class="info"><b>${Wd.icon} ${esc(Wd.name)}</b><span>⭐ ${worldStars(i)}/90 ${isDone(i * 30 + 30) ? '👑' : ''}</span></div>${open ? '' : `<div class="lock">🔒 ${i ? esc(WORLDS[i - 1].name) + ' muhafızını yen' : ''}</div>`}`);
      b.onclick = () => { if (!open) { toast('🔒 Önce önceki dünyanın muhafızını yen'); return; } Sound.fx.click(); worldView = i; worldScreen(i); };
      box.appendChild(b);
      if (i === cw) setTimeout(() => { if (screen === 'map' && i > 0) b.scrollIntoView({ block: 'center' }); }, 30);
    });
  }
  function worldScreen(i) {
    const Wd = WORLDS[i], cur = currentLevel();
    const grad = `linear-gradient(160deg,${Art.shade(Wd.land2, .1)},${Art.shade(Wd.rock2, -.2)})`;
    let html = `<div class="panel row"><button class="btn ghost sm" id="back">◀</button><div class="grow"><h2>${Wd.icon} ${esc(Wd.name)}</h2><p class="muted">⭐ ${worldStars(i)}/90 · ${esc(Wd.intro)}</p></div></div><div class="panel"><div class="levels">`;
    for (let j = 0; j < 30; j++) {
      const n = i * 30 + j + 1, ok = avail(n) || isDone(n), st = s.stars[n] || 0;
      const tag = isBoss(n) ? '👑' : isSecret(n) ? '🌫️' : '';
      const label = isBoss(n) ? '👑' : isSecret(n) ? (ok ? j - 24 : `${SECRET_REQ[j - 25]}★`) : j + 1;
      html += `<button class="lv ${ok ? '' : 'locked'} ${n === cur ? 'cur' : ''}" data-n="${n}" style="background:${isBoss(n) ? 'linear-gradient(160deg,#d8573f,#7a2230)' : isSecret(n) ? 'linear-gradient(160deg,#4b3f78,#1d1838)' : grad}">
        ${tag && !isBoss(n) ? `<span class="tag">${tag}</span>` : ''}<span style="${isSecret(n) && !ok ? 'font-size:12px' : ''}">${label}</span><small>${ok ? '★'.repeat(st) + '☆'.repeat(3 - st) : '🔒'}</small></button>`;
    }
    html += `</div><div class="legend"><span>👑 Muhafız (25. bölümden sonra)</span><span>🌫️ Gizli: dünya yıldızı şartı</span></div></div>`;
    $('view').innerHTML = html;
    $('back').onclick = () => { Sound.fx.click(); worldView = -1; mapScreen(); };
    $('view').querySelector('.levels').onclick = e => {
      const b = e.target.closest('.lv'); if (!b) return; const n = +b.dataset.n;
      if (b.classList.contains('locked')) { toast(isSecret(n) ? `🌫️ ${SECRET_REQ[idxOf(n) - 25]} dünya yıldızı ve 25. bölüm gerekir` : '🔒 Önceki bölümü tamamla'); return; }
      Sound.fx.click(); Game.start(n);
    };
  }

  /* ---------- Kasaba ---------- */
  const SPOTS = [[180, 92], [70, 112], [292, 110], [128, 140], [236, 140], [46, 160], [318, 158], [92, 186], [270, 186], [180, 175]];
  function canCollect(k) { return s.build[k] > 0 && s.collect[k] !== dayKey(); }
  function townScreen() {
    const lv = s.build.reduce((a, b) => a + b, 0);
    $('view').innerHTML = `<canvas class="scene" id="town"></canvas>
      <div class="panel"><div class="row"><div class="grow"><h2>🏝️ Yaşayan Kasaba</h2><p class="muted">Binalar seferlerine kalıcı güç verir. Kasaba seviyesi ${lv}/100</p></div></div>
      <div class="row" style="margin-top:6px"><button class="btn green sm grow" id="cMine" ${canCollect(3) ? '' : 'disabled'}>💎 Maden: ${s.build[3] ? (canCollect(3) ? '+' + mineGems(s.build[3]) + ' topla' : 'yarın') : 'kurulmadı'}</button>
      <button class="btn green sm grow" id="cFarm" ${canCollect(5) ? '' : 'disabled'}>🌾 Çiftlik: ${s.build[5] ? (canCollect(5) ? '+' + s.build[5] * 30 + ' topla' : 'yarın') : 'kurulmadı'}</button></div></div>
      <div id="blist"></div>`;
    $('cMine').onclick = () => { if (!canCollect(3)) return; s.collect[3] = dayKey(); addReward(0, mineGems(s.build[3])); Sound.fx.coin(); townScreen(); };
    $('cFarm').onclick = () => { if (!canCollect(5)) return; s.collect[5] = dayKey(); addReward(s.build[5] * 30); Sound.fx.coin(); townScreen(); };
    $('blist').innerHTML = BUILDINGS.map((b, k) => {
      const l = s.build[k], max = l >= MAX_BUILD, c = buildCost(l);
      return `<div class="bld"><div class="ic">${b.icon}</div><div class="grow"><b>${esc(b.name)}</b> <span class="muted">Sv ${l}/${MAX_BUILD}</span>
        <div class="muted">${esc(b.eff(l))}${max ? '' : ' → ' + esc(b.eff(l + 1))}</div><div class="lvdots">${Array.from({ length: MAX_BUILD }, (_, q) => `<i class="${q < l ? 'on' : ''}"></i>`).join('')}</div></div>
        <button class="btn ${max ? 'ghost' : 'gold'} sm" data-k="${k}" ${max ? 'disabled' : ''}>${max ? '★ Tam' : (l ? '⬆ ' : '🔨 ') + fmt(c) + ' 🪙'}</button></div>`;
    }).join('');
    $('blist').onclick = e => { const b = e.target.closest('button[data-k]'); if (b) upgrade(+b.dataset.k); };
    const cv = $('town'), g = hiCanvas(cv, 360, 220); cv.style.aspectRatio = '360/220';
    const bgc = document.createElement('canvas'); const bg = hiCanvas(bgc, 360, 220); Art.sky(bg, 360, 220, 0, 2);
    anim(t => {
      g.drawImage(bgc, 0, 0, 360, 220);
      Art.clouds(g, 360, 220, t, .45, 4, 8);
      const W0 = WORLDS[0];
      Art.island(g, 180, 150 + Math.sin(t) * 2, 172, W0.land, W0.rock2);
      // yollar
      g.strokeStyle = '#e8d3a0'; g.lineWidth = 5; g.lineCap = 'round'; g.beginPath(); g.moveTo(40, 170); g.quadraticCurveTo(180, 130, 320, 170); g.stroke();
      const order = SPOTS.map((p, k) => [p, k]).sort((a, b) => a[0][1] - b[0][1]);
      for (const [[x, y], k] of order) Art.building(g, k, s.build[k], x, y + Math.sin(t) * 2, t, false);
      if (s.build[7] > 0) { const bx = 180 + Math.cos(t * .7) * 120, by = 50 + Math.sin(t * 1.4) * 15; g.fillStyle = '#4fb3e8'; g.beginPath(); g.ellipse(bx, by, 5, 3, 0, 0, TAU); g.fill(); g.fillStyle = '#2f80b8'; g.beginPath(); g.moveTo(bx, by); g.lineTo(bx - 3, by - 5 - Math.sin(t * 20) * 3); g.lineTo(bx + 3, by); g.fill(); }
    });
  }
  function upgrade(k) {
    const l = s.build[k], c = buildCost(l);
    if (l >= MAX_BUILD) return;
    if (s.gold < c) { toast(`🪙 ${fmt(c - s.gold)} altın daha gerekli — bölüm oyna!`); return; }
    s.gold -= c; s.build[k]++; Sound.fx.up(); vibrate(15); toast(`${BUILDINGS[k].icon} ${BUILDINGS[k].name} seviye ${s.build[k]}!`);
    checkAchievements(); save(); const y = $('view').scrollTop; townScreen(); $('view').scrollTop = y; updateTop();
  }

  /* ---------- Kahraman ---------- */
  function heroScreen() {
    const g0 = s.gear, max = g0 >= MAX_GEAR;
    $('view').innerHTML = `<canvas class="scene" id="heroCv"></canvas>
      <div class="panel"><div class="row"><div class="grow"><h2>🪄 Rüzgâr Asası · Sv ${g0}/${MAX_GEAR}</h2>
      <p class="muted">Hız +%${g0} · Enerji verimi +%${(g0 * 1.5).toFixed(1).replace('.0', '')}${max ? '' : ` → +%${g0 + 1} / +%${((g0 + 1) * 1.5).toFixed(1).replace('.0', '')}`}</p></div>
      <button class="btn gold" id="gearUp" ${max ? 'disabled' : ''}>${max ? '★ Tam' : '⬆ ' + fmt(gearCost(g0)) + ' 🪙'}</button></div><div class="bar"><i style="width:${g0 / MAX_GEAR * 100}%"></i></div></div>
      <div class="panel"><h2>⛵ Yelken Görünümleri</h2><div class="grid3" id="sails"></div></div>
      <div class="panel"><h2>✨ Elementler</h2>${ELEMENTS.map((e, k) => `<div class="ach ${elementUnlocked(k) ? '' : 'done'}"><div class="ic">${elementUnlocked(k) ? e.icon : '🔒'}</div><div class="grow"><b>${e.name}</b><div class="muted">${elementUnlocked(k) ? esc(e.desc) : `${WORLDS[worldOf(ELEMENT_UNLOCK[k])].name} dünyasında açılır`}</div></div></div>`).join('')}
      <p class="muted">Oyunda element değiştirmek ${SWITCH_COST} enerji harcar (ilk hareketten önce ücretsiz).</p></div>
      <div class="panel"><h2>🏅 Başarımlar</h2>${ACHIEVEMENTS.map(a => `<div class="ach ${s.ach[a.id] ? 'done' : ''}"><div class="ic">${a.icon}</div><div class="grow"><b>${esc(a.name)}</b><div class="muted">${esc(a.desc)}</div></div><div>${s.ach[a.id] ? '✅' : '+' + a.gems + ' 💎'}</div></div>`).join('')}</div>
      <div class="panel"><h2>📜 Seyir Defteri</h2><p class="muted">Sefer: ${s.stats.runs} · Zafer: ${s.stats.wins} · Toplanan tohum: ${s.stats.seeds} · Çarpışma: ${s.stats.crashes} · Yıldız: ${totalStars()}</p></div>`;
    $('gearUp').onclick = () => {
      const c = gearCost(s.gear); if (s.gear >= MAX_GEAR) return;
      if (s.gold < c) { toast(`🪙 ${fmt(c - s.gold)} altın daha gerekli`); return; }
      s.gold -= c; s.gear++; Sound.fx.up(); checkAchievements(); save(); heroScreen();
    };
    const box = $('sails');
    SAILS.forEach((sl, k) => {
      const own = s.sails.includes(k), b = document.createElement('button'); b.className = 'skin' + (s.sail === k ? ' on' : '');
      const c = document.createElement('canvas'); const g = hiCanvas(c, 100, 70); c.style.aspectRatio = '100/70';
      g.fillStyle = '#7cc8f0'; g.fillRect(0, 0, 100, 70); Art.clouds(g, 100, 70, 0, .5, 2, k); Art.ship(g, 50, 44, 1, 0, 0, k, { scale: 1.5, noShadow: true });
      b.appendChild(c); b.insertAdjacentHTML('beforeend', `${esc(sl.name)}<br>${own ? (s.sail === k ? '✅ Seçili' : 'Seç') : sl.cost + ' 💎'}`);
      b.onclick = () => {
        const pick = () => { s.sail = k; thumbCache.clear(); Sound.fx.click(); save(); updateTop(); const y = $('view').scrollTop; heroScreen(); $('view').scrollTop = y; };
        if (own) return pick();
        if (s.gems < sl.cost) { toast(`💎 ${sl.cost - s.gems} kristal daha gerekli`); return; }
        confirmBox(`${sl.name} yelkeni ${sl.cost} 💎 karşılığında alınsın mı?`, () => { if (s.gems < sl.cost) return; s.gems -= sl.cost; s.sails.push(k); Sound.fx.coin(); pick(); });
      };
      box.appendChild(b);
    });
    const cv = $('heroCv'), g = hiCanvas(cv, 360, 200); cv.style.aspectRatio = '360/200';
    const bgc = document.createElement('canvas'); const bg = hiCanvas(bgc, 360, 200); Art.sky(bg, 360, 200, Math.min(7, s.lastWorld || 0), 6);
    let ei = 0;
    anim(t => {
      g.drawImage(bgc, 0, 0, 360, 200); Art.clouds(g, 360, 200, t, .4, 4, 3);
      const W0 = WORLDS[s.lastWorld || 0]; Art.island(g, 120, 160, 80, W0.land, W0.rock2);
      const un = ELEMENTS.map((_, k) => k).filter(elementUnlocked); ei = un[Math.floor(t / 2.5) % un.length];
      Art.hero(g, 118, 92, 1.15, t, s.sail, s.gear, ELEMENTS[ei].color);
      Art.ship(g, 270, 100 + Math.sin(t * 1.3) * 8, -1, Math.sin(t) * .05, t, s.sail, { scale: 2.3, noShadow: true });
    });
  }

  /* ---------- Etkinlikler ---------- */
  function canClaim(e) { const k = eventKey(e.d); return (s.events[k] || 0) >= e.target && !s.claims[k]; }
  function eventsScreen() {
    pruneOld();
    const today = dayKey(), got = s.daily.last === today;
    const yest = dayKey(new Date(Date.now() - 86400000));
    const streak = got ? s.daily.streak : (s.daily.last === yest ? s.daily.streak : 0);
    const dayIdx = got ? (streak - 1) % 7 : streak % 7;
    $('view').innerHTML = `<div class="panel"><h2>🎁 Günlük Hediye</h2><p class="muted">Her gün gel, seriyi büyüt! Seri: ${streak} gün</p>
      <div class="cal">${DAILY_GIFT.map((d, k) => `<div class="${k < dayIdx || (got && k === dayIdx) ? 'done' : ''} ${k === dayIdx ? 'today' : ''}">${k + 1}. gün<br>🪙${d[0]}${d[1] ? '<br>💎' + d[1] : ''}</div>`).join('')}</div>
      <button class="btn gold wide" id="gift" ${got ? 'disabled' : ''}>${got ? '✅ Yarın yine gel' : '🎁 Hediyeyi al'}</button></div>
      <div class="panel"><h2>🎪 Gökyüzü Festivalleri</h2><p class="muted">Her başarılı sefer üç etkinliğe de sayılır. Süreler cihazının yerel takvimine göredir.</p></div>
      ${EVENTS.map(e => { const k = eventKey(e.d), n = s.events[k] || 0, done = s.claims[k]; return `<div class="panel"><div class="row"><div class="grow"><h3>${e.icon} ${e.name}</h3><p class="muted">${Math.min(n, e.target)}/${e.target} sefer · ⏳ ${leftText(msLeft(e.d))}</p></div>
        <button class="btn ${canClaim(e) ? 'gold' : 'ghost'} sm" data-d="${e.d}" ${canClaim(e) ? '' : 'disabled'}>${done ? '✅ Alındı' : `${e.gold}🪙 + ${e.gems}💎`}</button></div>
        <div class="bar"><i style="width:${Math.min(100, n / e.target * 100)}%"></i></div></div>`; }).join('')}`;
    $('gift').onclick = () => {
      if (s.daily.last === today) return;
      const ns = streak + 1, d = DAILY_GIFT[(ns - 1) % 7];
      s.daily = { last: today, streak: ns }; addReward(d[0], d[1]); Sound.fx.coin(); toast(`🎁 +${d[0]} 🪙${d[1] ? ' +' + d[1] + ' 💎' : ''}`); save(); eventsScreen();
    };
    $('view').querySelectorAll('[data-d]').forEach(b => b.onclick = () => {
      const e = EVENTS.find(x => x.d === +b.dataset.d); if (!canClaim(e)) return;
      s.claims[eventKey(e.d)] = 1; addReward(e.gold, e.gems); Sound.fx.win(); toast(`${e.icon} +${e.gold} 🪙 +${e.gems} 💎`); save(); eventsScreen();
    });
  }

  /* ---------- Pazar ---------- */
  function shopScreen() {
    const items = [
      { id: 'h1', icon: '💡', name: '1 İpucu', desc: 'En iyi rotayı gösterir', price: 120, cur: 'gold', act: () => { s.hints += 1; } },
      { id: 'h5', icon: '💡', name: '5 İpucu', desc: '%20 indirimli paket', price: 480, cur: 'gold', act: () => { s.hints += 5; } },
      { id: 'g1', icon: '🪙', name: '600 Altın', desc: 'Kristali altına çevir', price: 10, cur: 'gems', act: () => { s.gold += 600; } },
      { id: 'g2', icon: '💰', name: '2.000 Altın', desc: 'Büyük kese', price: 30, cur: 'gems', act: () => { s.gold += 2000; } },
    ];
    $('view').innerHTML = `<div class="panel"><h2>🎁 Gökyüzü Pazarı</h2><p class="muted">Tüm ürünler oyun içi altın 🪙 ve kristal 💎 ile alınır. Gerçek para ve reklam yoktur.</p><p>Elindeki ipucu: <b>💡 ${s.hints}</b></p></div>
      <div class="grid2">${items.map(it => `<div class="panel" style="text-align:center;margin:0"><div style="font-size:34px">${it.icon}</div><b>${it.name}</b><p class="muted">${it.desc}</p>
        <button class="btn ${it.cur === 'gold' ? 'gold' : ''} wide sm" data-id="${it.id}">${fmt(it.price)} ${it.cur === 'gold' ? '🪙' : '💎'}</button></div>`).join('')}</div>
      <div class="panel" style="margin-top:10px"><h3>💡 Nasıl daha çok kazanırım?</h3><p class="muted">• İlk kez bitirilen bölümler en çok altını verir.<br>• Her 5. bölüm, muhafızlar ve gizli bölümler kristal verir.<br>• Kristal Madeni ve Çiftlik her gün üretim yapar.<br>• Etkinlik ödülleri ve günlük hediye serisini kaçırma!</p></div>`;
    $('view').querySelectorAll('[data-id]').forEach(b => b.onclick = () => {
      const it = items.find(x => x.id === b.dataset.id), have = it.cur === 'gold' ? s.gold : s.gems;
      if (have < it.price) { toast(it.cur === 'gold' ? '🪙 Yetersiz altın' : '💎 Yetersiz kristal'); return; }
      if (it.cur === 'gold') s.gold -= it.price; else s.gems -= it.price;
      it.act(); Sound.fx.coin(); toast(`✅ ${it.name} alındı`); save(); shopScreen();
    });
  }

  /* ---------- Ayarlar ---------- */
  function settingsScreen() {
    const sw = (id, on, label) => `<div class="toggle"><span>${label}</span><button class="sw ${on ? 'on' : ''}" id="${id}" role="switch" aria-checked="${on}" aria-label="${label}"></button></div>`;
    $('view').innerHTML = `<div class="panel"><h2>⚙️ Ayarlar</h2>${sw('tSound', s.sound, '🔊 Ses efektleri')}${sw('tMusic', s.music, '🎵 Müzik')}${sw('tVibe', s.vibe, '📳 Titreşim')}</div>
      <div class="panel"><h3>📖 Nasıl oynanır?</h3><p class="muted">1. Parmağınla ekranda bir yol çiz; gemi bu rüzgâr yolunu izler. Çizerken zaman yavaşlar.<br>2. Tüm ışık tohumlarını topla, sonra parlayan limana ulaş.<br>3. Kayalara ve tehlikelere çarpmak enerji kaybettirir. Enerji biterse sefer biter.<br>4. Alttaki elementlerle tehlikelere karşı koy. Yeşil nokta önerilen elementtir.<br>5. ⭐⭐⭐ için çarpışmadan ve en az 40 enerjiyle bitir.</p>
      <button class="btn wide" id="tut">🎓 Öğreticiyi tekrar oyna</button></div>
      <div class="panel"><h3>💾 Kayıt</h3><p class="muted">İlerleme bu cihazdaki tarayıcıda saklanır. Tarayıcı verilerini silersen ilerleme de silinir.</p>
      <button class="btn red wide" id="reset">🗑️ İlerlemeyi sıfırla</button></div>
      <p class="muted" style="text-align:center">Rüzgârın İzi · sürüm 1.0 · <a href="gizlilik.html" style="color:#9fe8ff">Gizlilik</a></p>`;
    $('tSound').onclick = () => { s.sound = !s.sound; save(); Sound.init(); Sound.fx.click(); settingsScreen(); };
    $('tMusic').onclick = () => { s.music = !s.music; save(); Sound.init(); Sound.music(s.music, s.lastWorld); settingsScreen(); };
    $('tVibe').onclick = () => { s.vibe = !s.vibe; save(); vibrate(30); settingsScreen(); };
    $('tut').onclick = () => { s.tut.draw = 0; s.tut.rock = 0; s.tut.hint = 0; save(); Game.start(1); };
    $('reset').onclick = () => confirmBox('Tüm ilerleme, altın ve binalar silinecek. Emin misin?', () => {
      try { localStorage.removeItem(SAVE_KEY); localStorage.removeItem('windbound-v1'); } catch (e) { }
      s = defaults(); save(); thumbCache.clear(); worldView = -1; toast('İlerleme sıfırlandı'); show('map');
    });
  }

  /* ---------- Pencereler ---------- */
  function modal(html, onClose) {
    const m = $('modal'); m.innerHTML = `<div class="card">${html}</div>`; m.classList.remove('hide');
    m.onclick = null; UI._onClose = onClose;
    return m.firstChild;
  }
  function close() { const m = $('modal'); m.classList.add('hide'); m.innerHTML = ''; const f = UI._onClose; UI._onClose = null; if (f) f(); }
  function confirmBox(text, yes) {
    const c = modal(`<h2>Onay</h2><p>${esc(text)}</p><div class="btns"><button class="btn ghost" id="mNo">Vazgeç</button><button class="btn red" id="mYes">Evet</button></div>`);
    c.querySelector('#mNo').onclick = close; c.querySelector('#mYes').onclick = () => { close(); yes(); };
  }
  function result(ok, n, d) {
    const i = worldOf(n), nx = nextLevel(n);
    if (ok) {
      const better = d.prev && d.stars > d.prev;
      const c = modal(`<h2>${isBoss(n) ? '👑 Muhafız yenildi!' : '✨ Sefer tamamlandı!'}</h2><p class="muted">${esc(WORLDS[i].name)} · Bölüm ${n}</p>
        <div class="stars">${[1, 2, 3].map(k => `<span class="${k <= d.stars ? 'on' : ''}" style="animation-delay:${k * .18}s">★</span>`).join('')}</div>
        ${better ? '<p>🎉 Yeni rekor!</p>' : ''}
        <p class="muted">Kalan enerji ${d.energy} · Çarpışma ${d.crashes}${d.stars < 3 ? ` · ${d.crashes ? 'Çarpışmadan' : 'Daha az enerjiyle'} bitirirsen ★★★` : ''}</p>
        <div class="rew"><div>🪙 +${d.gold}</div>${d.gems ? `<div>💎 +${d.gems}</div>` : ''}<div>✨ +${d.xp} XP</div></div>
        <div class="btns"><button class="btn ghost" id="rMap">🗺️</button><button class="btn" id="rAgain">↻ Tekrar</button>${nx && (avail(nx) || isDone(nx)) ? '<button class="btn gold" id="rNext">Sonraki ▶</button>' : ''}</div>
        ${isBoss(n) && n < TOTAL_LEVELS ? `<p>🔓 Yeni dünya açıldı: <b>${esc(WORLDS[i + 1].name)}</b></p>` : ''}${n === TOTAL_LEVELS ? '<p>👑 Gökyüzünün son muhafızı sensin! Tebrikler!</p>' : ''}`);
      c.querySelector('#rMap').onclick = () => { close(); worldView = i; show('map'); };
      c.querySelector('#rAgain').onclick = () => { close(); Game.start(n); };
      const rn = c.querySelector('#rNext'); if (rn) rn.onclick = () => { close(); Game.start(nx); };
    } else {
      const c = modal(`<h2>💨 Rüzgâr tükendi</h2><p class="muted">${esc(WORLDS[i].name)} · Bölüm ${n}</p><div class="stars"><span>★</span><span>★</span><span>★</span></div>
        <p>Toplanan tohum: ${d.got}/${d.total}</p><p class="muted">İpucu: Daha kısa yollar çiz, çarpışmalardan kaçın ve doğru elementi seç. Takılırsan 💡 ipucunu dene.</p>
        <div class="btns"><button class="btn ghost" id="rMap">🗺️ Harita</button><button class="btn gold" id="rAgain">↻ Tekrar dene</button></div>`);
      c.querySelector('#rMap').onclick = () => { close(); worldView = i; show('map'); };
      c.querySelector('#rAgain').onclick = () => { close(); Game.start(n); };
    }
  }
  function pauseMenu(n, resume) {
    const c = modal(`<h2>⏸ Duraklatıldı</h2><p class="muted">${esc(WORLDS[worldOf(n)].name)} · Bölüm ${n}</p>
      <div class="toggle"><span>🔊 Ses</span><button class="sw ${s.sound ? 'on' : ''}" id="pS"></button></div>
      <div class="toggle"><span>🎵 Müzik</span><button class="sw ${s.music ? 'on' : ''}" id="pM"></button></div>
      <button class="btn gold wide" id="pRes" style="margin-top:10px">▶ Devam et</button>
      <div class="btns"><button class="btn" id="pRe">↻ Yeniden</button><button class="btn ghost" id="pMap">🗺️ Harita</button></div>`, resume);
    c.querySelector('#pS').onclick = e => { s.sound = !s.sound; e.target.classList.toggle('on', s.sound); save(); };
    c.querySelector('#pM').onclick = e => { s.music = !s.music; e.target.classList.toggle('on', s.music); Sound.music(s.music); save(); };
    c.querySelector('#pRes').onclick = close;
    c.querySelector('#pRe').onclick = () => { UI._onClose = null; close(); Game.start(n); };
    c.querySelector('#pMap').onclick = () => { UI._onClose = null; close(); worldView = worldOf(n); show('map'); };
  }
  function worldIntro(i, done) {
    const Wd = WORLDS[i], el = ELEMENTS[Wd.el];
    const c = modal(`<p class="muted">Yeni dünya</p><h2>${Wd.icon} ${esc(Wd.name)}</h2><canvas width="720" height="300"></canvas>
      <p>${esc(Wd.intro)}</p>${Wd.el && ELEMENT_UNLOCK[Wd.el] === i * 30 + 1 ? `<p><b>Yeni element açıldı: ${el.icon} ${el.name}</b><br><span class="muted">${esc(el.desc)}</span></p>` : ''}
      <button class="btn gold wide" id="go">Keşfe çık!</button>`, done);
    const th = document.createElement('canvas'); th.width = 360; th.height = 150; Art.worldThumb(th, i);
    c.querySelector('canvas').getContext('2d').drawImage(th, 0, 0, 720, 300);
    c.querySelector('#go').onclick = () => { Sound.fx.click(); close(); };
  }

  function boot() {
    buildNav(); pruneOld(); updateTop(); show('map'); title();
    document.addEventListener('contextmenu', e => { if (e.target.tagName === 'CANVAS') e.preventDefault(); });
    if ('serviceWorker' in navigator && location.protocol === 'https:') navigator.serviceWorker.register('sw.js').catch(() => { });
  }
  return { show, stopAnim, toast, result, pauseMenu, worldIntro, boot, badges, close, get screen() { return screen; } };
})();
UI.boot();
