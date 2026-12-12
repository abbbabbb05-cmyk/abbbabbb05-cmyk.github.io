'use strict';
/* Bölüm üretimi: deterministik tohumlu rastgelelik + çözülebilirlik doğrulaması (ızgara BFS) */
const CELL = 10, GW = W / CELL, GH = H / CELL, SHIP_R = 10;

function segDist(px, py, ax, ay, bx, by) {
  const dx = bx - ax, dy = by - ay, l2 = dx * dx + dy * dy || 1;
  const t = clamp(((px - ax) * dx + (py - ay) * dy) / l2, 0, 1);
  return Math.hypot(px - (ax + dx * t), py - (ay + dy * t));
}

function genLevel(n) {
  for (let attempt = 0; attempt < 80; attempt++) {
    const L = tryGen(n, mulberry32(n * 7919 + attempt * 104729 + 13), attempt);
    if (L) return L;
  }
  // olası olmayan durum: engelsiz güvenli bölüm
  return tryGen(n, mulberry32(n), 999);
}

function tryGen(n, R, attempt) {
  const i = worldOf(n), j = idxOf(n), boss = isBoss(n), secret = isSecret(n);
  const rr = (a, b) => a + R() * (b - a), ri = (a, b) => Math.floor(rr(a, b + 1));
  const t = boss ? .55 : secret ? .85 : Math.min(1, j / 24);
  const ease = attempt > 40 ? .5 : attempt > 20 ? .75 : 1;
  const empty = attempt >= 999;
  const L = { n, i, j, boss, secret, rocks: [], vortex: [], spirits: [], brambles: [], wisps: [], currents: [], bolts: [], seeds: [], deco: [] };
  // başlangıç ve liman: genelde alttan yukarı, bazen çapraz
  const flip = R() < .5;
  L.start = { x: flip ? rr(40, 120) : rr(W - 120, W - 40), y: rr(H - 60, H - 42) };
  L.harbor = { x: flip ? rr(W - 110, W - 50) : rr(50, 110), y: rr(56, 80) };
  if (n <= 3) { L.start.x = 70; L.harbor.x = W - 80; }
  if (boss) { L.start.x = W / 2; L.harbor.x = W / 2; }
  const blocked = []; // {x,y,r} ya da {seg}
  const clearOf = (x, y, r) => {
    if (dist(x, y, L.start.x, L.start.y) < r + 48) return false;
    if (dist(x, y, L.harbor.x, L.harbor.y) < r + 52) return false;
    for (const sd of L.seeds) if (dist(x, y, sd.x, sd.y) < r + 26) return false;
    for (const b of blocked) {
      if (b.seg) { if (segDist(x, y, b.ax, b.ay, b.bx, b.by) < r + 18) return false; }
      else if (dist(x, y, b.x, b.y) < r + b.r + 12) return false;
    }
    return true;
  };
  // ışık tohumları
  const seedCount = boss ? 5 : 3;
  for (let k = 0; k < seedCount; k++) {
    let ok = false;
    for (let a = 0; a < 200 && !ok; a++) {
      const x = rr(36, W - 36), y = rr(120, H - 110);
      if (dist(x, y, L.start.x, L.start.y) < 90 || dist(x, y, L.harbor.x, L.harbor.y) < 70) continue;
      if (L.seeds.some(q => dist(x, y, q.x, q.y) < (boss ? 80 : 95))) continue;
      L.seeds.push({ x, y, got: false, ph: R() * 6 }); ok = true;
    }
    if (!ok) return null;
  }
  if (n === 1) { L.seeds = [{ x: 110, y: 400, ph: 0 }, { x: 250, y: 300, ph: 1 }, { x: 140, y: 190, ph: 2 }]; }
  const place = (r, tries = 60) => { for (let a = 0; a < tries; a++) { const x = rr(r + 6, W - r - 6), y = rr(110, H - 90); if (clearOf(x, y, r)) return { x, y }; } return null; };
  // kayalar
  let rocks = n === 1 ? 0 : n === 2 ? 1 : n === 3 ? 2 : Math.round((2 + t * 3.5 + (i ? 1 : 0) - (i && WORLDS[i].hazard ? 1 : 0)) * ease);
  if (boss) rocks = 2; if (empty) rocks = 0;
  for (let k = 0; k < rocks; k++) {
    const r = rr(16, 24 + t * 9), p = place(r); if (!p) continue;
    const rock = { x: p.x, y: p.y, r, ph: R() * 6, tree: R() < .6, kind: ri(0, 2) }; L.rocks.push(rock); blocked.push(rock);
  }
  // dünya tehlikeleri
  let hz = [];
  const h = WORLDS[i].hazard;
  if (h === 'mix') { const pool = ['vortex', 'spirit', 'bramble', 'wisp', 'current', 'lightning']; while (hz.length < 2 + (t > .6 ? 1 : 0)) { const p = pool[ri(0, 5)]; if (!hz.includes(p)) hz.push(p); } }
  else if (h) { hz.push(h); if (i >= 2 && j >= 8 && R() < .45) { const prev = ['vortex', 'spirit', 'bramble', 'wisp', 'current'][ri(0, Math.min(4, i - 1))]; if (prev !== h) hz.push(prev); } }
  if (i === 6 && !hz.includes('current') && R() < .5) hz.push('current');
  if (empty) hz = [];
  const amt = (main, base, extra) => Math.max(1, Math.round((main ? base + t * extra : 1 + t * .6) * ease));
  for (const z of hz) {
    const main = z === h || h === 'mix';
    if (z === 'vortex') for (let k = 0, c = amt(main, 1, 2.4); k < c; k++) {
      const r = rr(30, 44), p = place(r); if (p) L.vortex.push({ x: p.x, y: p.y, r, ph: R() * 6 });
    }
    if (z === 'spirit') for (let k = 0, c = amt(main, 1, 1.8); k < c; k++) {
      for (let a = 0; a < 40; a++) {
        const x0 = rr(30, W - 30), y0 = rr(130, H - 140), ang = R() * TAU, len = rr(70, 150);
        const x1 = clamp(x0 + Math.cos(ang) * len, 24, W - 24), y1 = clamp(y0 + Math.sin(ang) * len, 120, H - 120);
        if (segDist(L.start.x, L.start.y, x0, y0, x1, y1) < 110 || segDist(L.harbor.x, L.harbor.y, x0, y0, x1, y1) < 70) continue;
        if (L.seeds.some(q => segDist(q.x, q.y, x0, y0, x1, y1) < 30)) continue;
        L.spirits.push({ x0, y0, x1, y1, sp: rr(.35, .55) * (1 + t * .5), ph: R() * TAU, x: x0, y: y0, frozen: 0 }); break;
      }
    }
    if (z === 'bramble') for (let k = 0, c = amt(main, 1, 2.2); k < c; k++) {
      for (let a = 0; a < 50; a++) {
        let cx = rr(40, W - 40), cy = rr(130, H - 120), ang = R() * Math.PI, len = rr(70, 130);
        // bazen bir tohumun önünü kapat
        if (main && k === 0 && R() < .7) { const sd = L.seeds[ri(0, L.seeds.length - 1)]; const a2 = Math.atan2(L.start.y - sd.y, L.start.x - sd.x); cx = sd.x + Math.cos(a2) * 42; cy = sd.y + Math.sin(a2) * 42; ang = a2 + Math.PI / 2; len = rr(90, 130); }
        const b = { ax: cx - Math.cos(ang) * len / 2, ay: cy - Math.sin(ang) * len / 2, bx: cx + Math.cos(ang) * len / 2, by: cy + Math.sin(ang) * len / 2, seg: true, burn: 0, ph: R() * 6 };
        if (b.ax < 8 || b.bx < 8 || b.ax > W - 8 || b.bx > W - 8 || Math.min(b.ay, b.by) < 100 || Math.max(b.ay, b.by) > H - 70) continue;
        if (segDist(L.start.x, L.start.y, b.ax, b.ay, b.bx, b.by) < 60 || segDist(L.harbor.x, L.harbor.y, b.ax, b.ay, b.bx, b.by) < 60) continue;
        if (L.seeds.some(q => segDist(q.x, q.y, b.ax, b.ay, b.bx, b.by) < 26)) continue;
        if (L.rocks.some(o => segDist(o.x, o.y, b.ax, b.ay, b.bx, b.by) < o.r + 10)) continue;
        L.brambles.push(b); blocked.push(b); break;
      }
    }
    if (z === 'wisp') for (let k = 0, c = amt(main, 1, 1.6); k < c; k++) {
      const p = place(14); if (p && dist(p.x, p.y, L.start.x, L.start.y) > 150) L.wisps.push({ hx: p.x, hy: p.y, x: p.x, y: p.y, ph: R() * 6, frozen: 0, gone: 0 });
    }
    if (z === 'current') for (let k = 0, c = amt(main, 1, 1.2); k < c; k++) {
      const vert = R() < .35, w = vert ? rr(56, 80) : rr(120, 220), hh = vert ? rr(120, 200) : rr(48, 70);
      const x = rr(10, W - w - 10), y = rr(120, H - hh - 100);
      if (L.currents.some(c2 => !(x > c2.x + c2.w + 10 || x + w < c2.x - 10 || y > c2.y + c2.h + 10 || y + hh < c2.y - 10))) continue;
      if (dist(L.start.x, L.start.y, clamp(L.start.x, x, x + w), clamp(L.start.y, y, y + hh)) < 40) continue;
      const dir = R() < .5 ? -1 : 1;
      L.currents.push({ x, y, w, h: hh, dx: vert ? 0 : dir, dy: vert ? dir : 0, str: rr(48, 70) * (1 + t * .3) });
    }
    if (z === 'lightning') for (let k = 0, c = amt(main, 1, 2); k < c; k++) {
      const r = rr(32, 44); let p = null;
      for (let a = 0; a < 40; a++) { const x = rr(r, W - r), y = rr(130, H - 120); if (dist(x, y, L.start.x, L.start.y) > r + 50 && dist(x, y, L.harbor.x, L.harbor.y) > r + 40 && !L.bolts.some(b => dist(x, y, b.x, b.y) < b.r + r)) { p = { x, y }; break; } }
      if (p) L.bolts.push({ x: p.x, y: p.y, r, per: rr(3.2, 4.4) - t * .5, off: R() * 4, state: 0 });
    }
  }
  if (boss) L.guard = { x: W / 2, y: H / 2, r: 30, ph: R() * 6, waveT: 2.5, waves: [], frozen: 0, ax: rr(95, 120), ay: rr(90, 130), fx: rr(.35, .45), fy: rr(.5, .65) };
  // dekor (arka plan)
  for (let k = 0; k < 7; k++) L.deco.push({ x: rr(0, W), y: rr(40, H - 40), s: rr(.4, 1), ph: R() * 6 });
  // doğrulama: kayalara göre BFS; diken yalnız Ateş açılmadan önce engeldir
  const grid = buildGrid(L, false);
  const route = solveRoute(grid, L.start, L.seeds, L.harbor);
  if (!route) return null;
  if (n > 3 && !empty && route.len < 330) return null;         // çok kısa ve kolay olmasın
  L.optLen = route.len;
  const budget = route.len * (boss ? 2.0 : secret ? 2.0 : n <= 10 ? 2.2 : lerp(1.95, 1.65, t)) + 160 + (L.vortex.length * 50) + (L.currents.length * 40) + (L.wisps.length + L.spirits.length) * 25;
  L.drainPerPx = 100 / budget;
  return L;
}

/* --- ızgara ve yol bulma --- */
function buildGrid(L, ignoreBrambles) {
  const g = new Uint8Array(GW * GH);
  for (let y = 0; y < GH; y++) for (let x = 0; x < GW; x++) {
    const px = x * CELL + CELL / 2, py = y * CELL + CELL / 2;
    let b = px < 12 || px > W - 12 || py < 12 || py > H - 12;
    for (const o of L.rocks) if (!b && dist(px, py, o.x, o.y) < o.r + SHIP_R + 4) b = true;
    if (!ignoreBrambles) for (const o of L.brambles) if (!b && !o.burn && segDist(px, py, o.ax, o.ay, o.bx, o.by) < 9 + SHIP_R + 3) b = true;
    g[y * GW + x] = b ? 1 : 0;
  }
  return g;
}
const cellOf = p => clamp(Math.floor(p.y / CELL), 0, GH - 1) * GW + clamp(Math.floor(p.x / CELL), 0, GW - 1);
function bfs(grid, from) {
  const d = new Float64Array(GW * GH).fill(Infinity), par = new Int32Array(GW * GH).fill(-1);
  const heap = [[0, from]]; d[from] = 0;
  const push = (it) => { heap.push(it); let c = heap.length - 1; while (c > 0) { const p = (c - 1) >> 1; if (heap[p][0] <= heap[c][0]) break; [heap[p], heap[c]] = [heap[c], heap[p]]; c = p; } };
  const pop = () => { const top = heap[0], last = heap.pop(); if (heap.length) { heap[0] = last; let c = 0; for (; ;) { const l = 2 * c + 1, r = l + 1; let m = c; if (l < heap.length && heap[l][0] < heap[m][0]) m = l; if (r < heap.length && heap[r][0] < heap[m][0]) m = r; if (m === c) break; [heap[m], heap[c]] = [heap[c], heap[m]]; c = m; } } return top; };
  while (heap.length) {
    const [dd, c] = pop(); if (dd > d[c]) continue;
    const cx = c % GW, cy = (c / GW) | 0;
    for (let oy = -1; oy <= 1; oy++) for (let ox = -1; ox <= 1; ox++) {
      if (!ox && !oy) continue; const nx = cx + ox, ny = cy + oy; if (nx < 0 || ny < 0 || nx >= GW || ny >= GH) continue;
      const nc = ny * GW + nx; if (grid[nc]) continue;
      if (ox && oy && (grid[cy * GW + nx] || grid[ny * GW + cx])) continue;
      const nd = dd + (ox && oy ? 1.4142 : 1) * CELL; if (nd < d[nc]) { d[nc] = nd; par[nc] = c; push([nd, nc]); }
    }
  }
  return { d, par };
}
function permutations(a) { if (a.length <= 1) return [a]; const out = []; a.forEach((x, k) => permutations(a.slice(0, k).concat(a.slice(k + 1))).forEach(p => out.push([x, ...p]))); return out; }
function solveRoute(grid, from, seeds, harbor) {
  const pts = [from, ...seeds, harbor];
  const cells = pts.map(cellOf);
  for (const c of cells) grid[c] = 0;   // hedef hücreleri açık say (merkez noktaları zaten engelden uzak)
  const fields = cells.slice(0, -1).map(c => bfs(grid, c));
  const ids = seeds.map((_, k) => k + 1);
  let best = null;
  for (const p of permutations(ids)) {
    let len = 0, cur = 0, ok = true;
    for (const k of [...p, pts.length - 1]) { const dd = fields[cur].d[cells[k]]; if (!isFinite(dd)) { ok = false; break; } len += dd; cur = k; }
    if (ok && (!best || len < best.len)) best = { len, order: p };
  }
  if (!best) return null;
  // yolu oluştur
  const path = [{ x: from.x, y: from.y }]; let cur = 0;
  for (const k of [...best.order, pts.length - 1]) {
    const seg = []; let c = cells[k]; const par = fields[cur].par;
    while (c !== -1 && c !== cells[cur]) { seg.push(c); c = par[c]; }
    seg.reverse();
    const raw = [path[path.length - 1], ...seg.slice(0, -1).map(c2 => ({ x: (c2 % GW) * CELL + CELL / 2, y: ((c2 / GW) | 0) * CELL + CELL / 2 })), { x: pts[k].x, y: pts[k].y }];
    path.push(...smoothPath(grid, raw).slice(1));
    cur = k;
  }
  best.path = path;
  return best;
}
function lineFree(grid, a, b) {
  const steps = Math.ceil(dist(a.x, a.y, b.x, b.y) / 4);
  for (let k = 0; k <= steps; k++) { const x = lerp(a.x, b.x, k / steps), y = lerp(a.y, b.y, k / steps); if (grid[cellOf({ x, y })]) return false; }
  return true;
}
function smoothPath(grid, p) {
  if (p.length < 3) return p;
  const out = [p[0]]; let k = 0;
  while (k < p.length - 1) {
    let m = Math.min(p.length - 1, k + 18);
    while (m > k + 1 && !lineFree(grid, p[k], p[m])) m--;
    out.push(p[m]); k = m;
  }
  return out;
}
