'use strict';
/* Görseller: tamamen kodla çizilmiş özgün sanat (harici dosya gerekmez) */
const Art = (() => {
  function ell(g, x, y, a, b, c, rot = 0) { g.fillStyle = c; g.beginPath(); g.ellipse(x, y, Math.max(.1, a), Math.max(.1, b), rot, 0, TAU); g.fill(); }
  function circ(g, x, y, r, c) { g.fillStyle = c; g.beginPath(); g.arc(x, y, Math.max(.1, r), 0, TAU); g.fill(); }
  function shade(hex, f) { // f<0 koyulaştır, f>0 açıklaştır
    const n = parseInt(hex.slice(1), 16); let r = n >> 16, gg = n >> 8 & 255, b = n & 255;
    const t = f < 0 ? 0 : 255, p = Math.abs(f);
    r = Math.round((t - r) * p + r); gg = Math.round((t - gg) * p + gg); b = Math.round((t - b) * p + b);
    return '#' + ((1 << 24) + (r << 16) + (gg << 8) + b).toString(16).slice(1);
  }
  function rgba(hex, a) { const n = parseInt(hex.slice(1), 16); return `rgba(${n >> 16},${n >> 8 & 255},${n & 255},${a})`; }

  /* Gökyüzü + uzak adalar (statik katman) */
  function sky(g, w, h, wi, seed = 1) {
    const Wd = WORLDS[wi], R = mulberry32(seed * 31 + wi);
    const gr = g.createLinearGradient(0, 0, 0, h); gr.addColorStop(0, Wd.sky[0]); gr.addColorStop(1, Wd.sky[1]);
    g.fillStyle = gr; g.fillRect(0, 0, w, h);
    // güneş/ay
    const dark = [3, 4, 6].includes(wi);
    const sx = w * (.15 + R() * .7), sy = h * .12;
    const sg = g.createRadialGradient(sx, sy, 0, sx, sy, w * .35); sg.addColorStop(0, rgba(dark ? '#fff2d0' : '#fffbe6', dark ? .35 : .7)); sg.addColorStop(1, rgba('#ffffff', 0));
    g.fillStyle = sg; g.fillRect(0, 0, w, h);
    circ(g, sx, sy, w * .055, dark ? '#fff4d6' : '#fffdf0');
    if (dark) for (let k = 0; k < 40; k++) circ(g, R() * w, R() * h * .6, R() * 1.2 + .3, rgba('#ffffff', .3 + R() * .5));
    // uzak dağ/ada silüetleri
    // uzak adalar: küçük, soluk ve gökyüzü rengine karışık (engellerle karışmasın)
    const skyMid = Wd.sky[1];
    for (let k = 0; k < 5; k++) {
      const x = R() * w, y = h * (.08 + R() * .85), s = w * (.025 + R() * .035);
      g.globalAlpha = .13 + R() * .08; island(g, x, y, s, Wd.far, shade(Wd.far, -.1));
    }
    g.globalAlpha = 1;
    const haze = g.createLinearGradient(0, 0, 0, h); haze.addColorStop(0, rgba(skyMid, 0)); haze.addColorStop(1, rgba(skyMid, .25)); g.fillStyle = haze; g.fillRect(0, 0, w, h);
    // dünyaya özgü atmosfer
    if (wi === 3) { const lg = g.createLinearGradient(0, h * .7, 0, h); lg.addColorStop(0, 'rgba(255,90,40,0)'); lg.addColorStop(1, 'rgba(255,90,40,.35)'); g.fillStyle = lg; g.fillRect(0, 0, w, h); }
    if (wi === 5) { for (let k = 0; k < 6; k++) { g.strokeStyle = 'rgba(255,255,255,.25)'; g.lineWidth = 2; g.beginPath(); const y = h * (.75 + k * .045); for (let x = 0; x <= w; x += 10) g.lineTo(x, y + Math.sin(x * .05 + k) * 3); g.stroke(); } }
    if (wi === 7) { for (let k = 0; k < 14; k++) { const x = R() * w, y = R() * h; g.strokeStyle = 'rgba(255,255,255,.18)'; g.lineWidth = 1; g.beginPath(); g.moveTo(x, y - 6); g.lineTo(x, y + 6); g.moveTo(x - 6, y); g.lineTo(x + 6, y); g.stroke(); } }
  }

  /* Yüzen ada: üst yüzey + kayalık alt kısım */
  function island(g, x, y, s, top, side, wi, R, opts = {}) {
    const under = side || shade(top, -.35);
    g.fillStyle = under; g.beginPath();
    g.moveTo(x - s, y); g.quadraticCurveTo(x - s * .7, y + s * .7, x - s * .15, y + s * 1.25);
    g.lineTo(x, y + s * 1.45); g.lineTo(x + s * .2, y + s * 1.15); g.quadraticCurveTo(x + s * .75, y + s * .6, x + s, y); g.closePath(); g.fill();
    g.fillStyle = shade(under, -.2); g.beginPath(); g.moveTo(x - s * .15, y + s * .2); g.lineTo(x, y + s * 1.45); g.lineTo(x + s * .25, y + s * .25); g.fill();
    ell(g, x, y, s, s * .38, top);
    ell(g, x - s * .15, y - s * .08, s * .7, s * .2, shade(top, .18));
  }

  /* Oyundaki kaya adacığı */
  function rock(g, o, wi, t) {
    const Wd = WORLDS[wi], bob = Math.sin(t * 1.3 + o.ph) * 1.5, x = o.x, y = o.y + bob, r = o.r;
    ell(g, x + 3, o.y + r * .9 + 6, r * .9, r * .25, 'rgba(0,0,0,.15)');
    // gövde
    const gr = g.createLinearGradient(x - r, y - r, x + r, y + r); gr.addColorStop(0, shade(Wd.rock, .15)); gr.addColorStop(1, Wd.rock2);
    g.fillStyle = gr; g.beginPath();
    g.moveTo(x - r, y - r * .15); g.quadraticCurveTo(x - r * .9, y + r * .7, x - r * .2, y + r * 1.05); g.lineTo(x + r * .05, y + r * 1.25);
    g.lineTo(x + r * .3, y + r * .95); g.quadraticCurveTo(x + r * .95, y + r * .6, x + r, y - r * .15); g.quadraticCurveTo(x, y - r * .55, x - r, y - r * .15); g.fill();
    g.strokeStyle = rgba('#000000', .15); g.lineWidth = 1.5; g.beginPath(); g.moveTo(x - r * .4, y + r * .1); g.lineTo(x - r * .1, y + r * .6); g.moveTo(x + r * .4, y); g.lineTo(x + r * .2, y + r * .5); g.stroke();
    // üst örtü
    ell(g, x, y - r * .2, r * 1.02, r * .42, Wd.land2);
    ell(g, x - r * .08, y - r * .28, r * .85, r * .3, Wd.land);
    if (o.tree) {
      if (wi === 1) { g.fillStyle = '#5c8f3a'; g.fillRect(x + r * .2 - 2, y - r * .9, 4, r * .6); ell(g, x + r * .2 - 5, y - r * .9, 6, 3, '#6fb04a'); ell(g, x + r * .2 + 5, y - r * .95, 6, 3, '#6fb04a'); }
      else if (wi === 2) { g.fillStyle = '#cfefff'; g.beginPath(); g.moveTo(x + r * .2, y - r * 1.1); g.lineTo(x + r * .2 + 6, y - r * .3); g.lineTo(x + r * .2 - 6, y - r * .3); g.fill(); }
      else if (wi === 3) { g.fillStyle = '#ffb34a'; g.beginPath(); g.moveTo(x + r * .1, y - r * .9 - Math.sin(t * 8 + o.ph) * 2); g.quadraticCurveTo(x + r * .1 + 7, y - r * .35, x + r * .1, y - r * .3); g.quadraticCurveTo(x + r * .1 - 7, y - r * .35, x + r * .1, y - r * .9); g.fill(); }
      else if (wi === 4) { g.fillStyle = '#f3e7d0'; g.fillRect(x + r * .2 - 1.5, y - r * .6, 3, r * .35); ell(g, x + r * .2, y - r * .62, 7, 4.5, '#e05a6a'); circ(g, x + r * .2 - 2, y - r * .66, 1.2, '#fff'); }
      else if (wi === 7) { g.fillStyle = '#fff6dc'; g.fillRect(x + r * .1 - 3, y - r * 1.0, 6, r * .75); g.fillStyle = '#e8d3a0'; g.fillRect(x + r * .1 - 5, y - r * 1.05, 10, 3); }
      else { g.fillStyle = '#7a5434'; g.fillRect(x + r * .2 - 1.5, y - r * .75, 3, r * .45); circ(g, x + r * .2, y - r * .85, r * .32, shade(Wd.land2, -.05)); circ(g, x + r * .2 - r * .12, y - r * .92, r * .2, shade(Wd.land, .05)); }
    }
  }

  /* Işık tohumu */
  function seed(g, sd, t, wi) {
    const p = Math.sin(t * 3 + sd.ph), x = sd.x, y = sd.y + p * 2.5;
    const gl = g.createRadialGradient(x, y, 0, x, y, 24); gl.addColorStop(0, 'rgba(255,245,170,.9)'); gl.addColorStop(.4, 'rgba(255,220,110,.35)'); gl.addColorStop(1, 'rgba(255,220,110,0)');
    g.fillStyle = gl; g.beginPath(); g.arc(x, y, 24, 0, TAU); g.fill();
    g.save(); g.translate(x, y); g.rotate(t * .8 + sd.ph);
    g.fillStyle = 'rgba(255,255,255,.75)';
    for (let k = 0; k < 4; k++) { g.rotate(TAU / 4); g.beginPath(); g.moveTo(0, -15 - p * 2); g.lineTo(2, -6); g.lineTo(-2, -6); g.fill(); }
    g.restore();
    g.fillStyle = '#fff1a0'; g.beginPath(); g.moveTo(x, y - 9); g.quadraticCurveTo(x + 8, y - 1, x, y + 9); g.quadraticCurveTo(x - 8, y - 1, x, y - 9); g.fill();
    g.fillStyle = '#ffd54a'; g.beginPath(); g.moveTo(x, y - 6); g.quadraticCurveTo(x + 4, y, x, y + 6); g.quadraticCurveTo(x - 1, y, x, y - 6); g.fill();
    circ(g, x - 2, y - 3, 1.6, '#fff');
  }

  /* Liman: yüzen iskele + deniz feneri */
  function harbor(g, hb, t, ready, rad, wi) {
    const x = hb.x, y = hb.y;
    if (ready) {
      const pr = rad + 6 + Math.sin(t * 4) * 4; g.strokeStyle = 'rgba(255,230,120,.8)'; g.lineWidth = 3; g.setLineDash([6, 6]); g.lineDashOffset = -t * 30;
      g.beginPath(); g.arc(x, y + 6, pr, 0, TAU); g.stroke(); g.setLineDash([]);
    } else { g.strokeStyle = 'rgba(255,255,255,.35)'; g.lineWidth = 2; g.setLineDash([4, 6]); g.beginPath(); g.arc(x, y + 6, rad, 0, TAU); g.stroke(); g.setLineDash([]); }
    island(g, x, y + 10, 30, WORLDS[wi].land, WORLDS[wi].rock2);
    // iskele
    g.fillStyle = '#9a6a3c'; g.fillRect(x - 34, y + 5, 22, 5); g.fillStyle = '#6f4a28'; g.fillRect(x - 32, y + 10, 3, 9); g.fillRect(x - 17, y + 10, 3, 9);
    // fener
    g.fillStyle = '#f4efe2'; g.beginPath(); g.moveTo(x + 2, y + 6); g.lineTo(x + 6, y - 26); g.lineTo(x + 14, y - 26); g.lineTo(x + 18, y + 6); g.fill();
    g.fillStyle = '#d8573f'; g.fillRect(x + 4, y - 14, 12, 5); g.fillRect(x + 3, y - 2, 14, 5);
    g.fillStyle = '#3a3a4a'; g.fillRect(x + 4, y - 33, 12, 8);
    g.fillStyle = ready ? '#fff4a0' : '#8a8a9a'; g.fillRect(x + 6, y - 32, 8, 6);
    g.fillStyle = '#d8573f'; g.beginPath(); g.moveTo(x + 3, y - 33); g.lineTo(x + 10, y - 40); g.lineTo(x + 17, y - 33); g.fill();
    if (ready) {
      g.save(); g.globalCompositeOperation = 'lighter'; const a = t * 1.6;
      for (const s of [1, -1]) { g.fillStyle = 'rgba(255,240,150,.18)'; g.beginPath(); g.moveTo(x + 10, y - 29); g.lineTo(x + 10 + Math.cos(a) * 90 * s, y - 29 - 14); g.lineTo(x + 10 + Math.cos(a) * 90 * s, y - 29 + 14); g.fill(); }
      const gl = g.createRadialGradient(x + 10, y - 29, 0, x + 10, y - 29, 30); gl.addColorStop(0, 'rgba(255,240,150,.8)'); gl.addColorStop(1, 'rgba(255,240,150,0)'); g.fillStyle = gl; g.beginPath(); g.arc(x + 10, y - 29, 30, 0, TAU); g.fill();
      g.restore();
    }
  }

  /* Uçan gemi + kahraman */
  function ship(g, x, y, face, tilt, t, sail, extra = {}) {
    const S = SAILS[sail] || SAILS[0], sc = extra.scale || 1;
    g.save(); g.translate(x, y); g.scale(face * sc, sc); g.rotate(tilt);
    if (!extra.noShadow) ell(g, 0, 22, 14, 3.5, 'rgba(0,0,0,.18)');
    // ipler
    g.strokeStyle = '#5a3d22'; g.lineWidth = 1; g.beginPath(); g.moveTo(-9, -9); g.lineTo(-11, 1); g.moveTo(9, -9); g.lineTo(10, 1); g.moveTo(0, -6); g.lineTo(0, 1); g.stroke();
    // balon
    const bg = g.createLinearGradient(0, -30, 0, -6); bg.addColorStop(0, shade(S.a, .25)); bg.addColorStop(1, shade(S.a, -.15));
    g.fillStyle = bg; g.beginPath(); g.ellipse(0, -18, 17, 12, 0, 0, TAU); g.fill();
    g.save(); g.beginPath(); g.ellipse(0, -18, 17, 12, 0, 0, TAU); g.clip();
    g.fillStyle = S.b; for (const sx of [-10, 0, 10]) { g.beginPath(); g.ellipse(sx, -18, 2.6, 13, 0, 0, TAU); g.fill(); }
    g.restore();
    ell(g, -5, -24, 6, 3, 'rgba(255,255,255,.45)');
    // pervane (arkada)
    g.fillStyle = '#7a5434'; g.fillRect(-19, 3, 4, 3);
    const pr = Math.abs(Math.sin(t * 30)) * 6 + 1; ell(g, -20, 4.5, 1.5, pr, '#cfd6e0');
    // gövde
    const hg = g.createLinearGradient(0, 0, 0, 12); hg.addColorStop(0, '#c58a4e'); hg.addColorStop(1, '#7a4c26');
    g.fillStyle = hg; g.beginPath(); g.moveTo(-16, 1); g.lineTo(17, 1); g.quadraticCurveTo(14, 12, 5, 12); g.lineTo(-9, 12); g.quadraticCurveTo(-15, 10, -16, 1); g.fill();
    g.fillStyle = '#e8c08a'; g.fillRect(-16, 0, 33, 2.5);
    g.strokeStyle = 'rgba(0,0,0,.25)'; g.beginPath(); g.moveTo(-13, 6); g.lineTo(14, 6); g.stroke();
    circ(g, -3, 7.5, 1.8, '#3a2a1a'); circ(g, 6, 7.5, 1.8, '#3a2a1a');
    // kahraman
    circ(g, 4, -3, 4.2, '#ffd9b0');
    g.fillStyle = S.b; g.beginPath(); g.moveTo(-1, -4); g.lineTo(9, -4); g.lineTo(3, -14); g.fill();
    circ(g, 3, -14, 1.4, '#ffe27a');
    circ(g, 6, -3, .9, '#2a1a10');
    g.fillStyle = S.b; g.fillRect(0, 0, 8, 1.5);
    // asa
    g.strokeStyle = '#6b4424'; g.lineWidth = 1.6; g.beginPath(); g.moveTo(11, 1); g.lineTo(13, -11); g.stroke();
    circ(g, 13, -12, 2.4 + (extra.gem || 0), extra.elColor || '#9fe8ff');
    g.restore();
  }

  /* Tehlikeler */
  function vortex(g, v, t, wi) {
    g.save(); g.translate(v.x, v.y);
    const gr = g.createRadialGradient(0, 0, 0, 0, 0, v.r); gr.addColorStop(0, 'rgba(150,100,50,.55)'); gr.addColorStop(1, 'rgba(230,190,120,.05)');
    g.fillStyle = gr; g.beginPath(); g.arc(0, 0, v.r, 0, TAU); g.fill();
    g.rotate(-t * 2.2 + v.ph); g.strokeStyle = 'rgba(120,80,40,.55)'; g.lineWidth = 2.5;
    for (let a = 0; a < 3; a++) { g.rotate(TAU / 3); g.beginPath(); for (let k = 0; k < 24; k++) { const rr = v.r * (1 - k / 24), an = k * .28; g.lineTo(Math.cos(an) * rr, Math.sin(an) * rr); } g.stroke(); }
    g.restore();
    for (let k = 0; k < 5; k++) { const a = t * 3 + k * 1.3 + v.ph, rr = (k * 7 + t * 20) % v.r; circ(g, v.x + Math.cos(a) * rr, v.y + Math.sin(a) * rr, 1.5, 'rgba(255,230,180,.8)'); }
  }
  function spirit(g, sp, t) {
    const x = sp.x, y = sp.y + Math.sin(t * 4 + sp.ph) * 2, fr = sp.frozen > 0;
    if (fr) { g.fillStyle = 'rgba(180,235,255,.85)'; g.strokeStyle = '#fff'; g.lineWidth = 1.5; g.beginPath(); g.rect(x - 14, y - 15, 28, 30); g.fill(); g.stroke(); }
    const gl = g.createRadialGradient(x, y, 0, x, y, 26); gl.addColorStop(0, fr ? 'rgba(200,240,255,.4)' : 'rgba(130,220,255,.6)'); gl.addColorStop(1, 'rgba(130,220,255,0)');
    g.fillStyle = gl; g.beginPath(); g.arc(x, y, 26, 0, TAU); g.fill();
    g.fillStyle = fr ? '#bfe6f5' : '#7fd8ff'; g.beginPath(); g.moveTo(x, y - 15); g.lineTo(x + 11, y); g.lineTo(x, y + 15); g.lineTo(x - 11, y); g.closePath(); g.fill();
    g.fillStyle = 'rgba(255,255,255,.55)'; g.beginPath(); g.moveTo(x, y - 15); g.lineTo(x - 11, y); g.lineTo(x, y - 2); g.fill();
    if (!fr) { circ(g, x - 3.5, y, 2.2, '#0c2f50'); circ(g, x + 3.5, y, 2.2, '#0c2f50'); circ(g, x - 3, y - .7, .8, '#fff'); circ(g, x + 4, y - .7, .8, '#fff'); }
    else { g.strokeStyle = '#0c2f50'; g.lineWidth = 1.2; g.beginPath(); g.moveTo(x - 5, y); g.lineTo(x - 2, y); g.moveTo(x + 2, y); g.lineTo(x + 5, y); g.stroke(); }
  }
  function bramble(g, b, t) {
    const len = dist(b.ax, b.ay, b.bx, b.by), ang = Math.atan2(b.by - b.ay, b.bx - b.ax);
    g.save(); g.translate(b.ax, b.ay); g.rotate(ang);
    const al = b.burn ? Math.max(0, 1 - b.burn) : 1; g.globalAlpha = al;
    for (let s2 = 0; s2 < 2; s2++) {
      g.strokeStyle = s2 ? '#6b2a4a' : '#3d1a2e'; g.lineWidth = s2 ? 4 : 8; g.lineCap = 'round'; g.beginPath();
      for (let x = 0; x <= len; x += 6) g.lineTo(x, Math.sin(x * .12 + b.ph + s2 * 2) * 5); g.stroke();
    }
    g.fillStyle = '#d9a3b8';
    for (let x = 8; x < len; x += 13) { const yy = Math.sin(x * .12 + b.ph) * 5, d = (x / 13 | 0) % 2 ? 1 : -1; g.beginPath(); g.moveTo(x - 3, yy); g.lineTo(x, yy + 9 * d); g.lineTo(x + 3, yy); g.fill(); }
    for (let x = 20; x < len; x += 34) circ(g, x, Math.sin(x * .12 + b.ph) * 5, 3, '#c0435f');
    g.restore(); g.globalAlpha = 1;
  }
  function wisp(g, w, t) {
    if (w.gone >= 1) return;
    const fr = w.frozen > 0, x = w.x, y = w.y + Math.sin(t * 3 + w.ph) * 3, a = 1 - w.gone;
    g.globalAlpha = a;
    const gl = g.createRadialGradient(x, y, 0, x, y, 28); gl.addColorStop(0, fr ? 'rgba(170,230,255,.5)' : 'rgba(200,255,170,.55)'); gl.addColorStop(1, 'rgba(160,255,190,0)');
    g.fillStyle = gl; g.beginPath(); g.arc(x, y, 28, 0, TAU); g.fill();
    g.fillStyle = fr ? '#cdefff' : 'rgba(235,255,225,.92)'; g.beginPath(); g.arc(x, y - 2, 11, Math.PI, 0);
    for (let k = 0; k <= 4; k++) g.lineTo(x + 11 - k * 5.5, y + 10 + (k % 2 ? -3 : 2) + Math.sin(t * 8 + k) * (fr ? 0 : 1.5));
    g.fill();
    circ(g, x - 4, y - 3, 2.3, '#3b2f63'); circ(g, x + 4, y - 3, 2.3, '#3b2f63'); ell(g, x, y + 3, 2, fr ? .8 : 2.2, '#3b2f63');
    g.globalAlpha = 1;
  }
  function current(g, c, t, immune) {
    g.save(); g.beginPath(); g.rect(c.x, c.y, c.w, c.h); g.clip();
    g.fillStyle = immune ? 'rgba(255,250,170,.08)' : 'rgba(255,255,255,.13)'; g.fillRect(c.x, c.y, c.w, c.h);
    g.strokeStyle = immune ? 'rgba(255,250,170,.35)' : 'rgba(255,255,255,.6)'; g.lineWidth = 2.5; g.lineCap = 'round';
    const along = c.dx ? c.w : c.h, across = c.dx ? c.h : c.w, off = (t * c.str * .6) % 34;
    for (let a = 10; a < across; a += 20) for (let b = -34; b < along + 34; b += 34) {
      const p = b + off * 1 + (a % 40 ? 12 : 0);
      g.beginPath();
      if (c.dx) { const x = c.dx > 0 ? c.x + p : c.x + c.w - p, y = c.y + a; g.moveTo(x - 6 * c.dx, y - 5); g.lineTo(x, y); g.lineTo(x - 6 * c.dx, y + 5); }
      else { const y = c.dy > 0 ? c.y + p : c.y + c.h - p, x = c.x + a; g.moveTo(x - 5, y - 6 * c.dy); g.lineTo(x, y); g.lineTo(x + 5, y - 6 * c.dy); }
      g.stroke();
    }
    g.restore();
    g.strokeStyle = 'rgba(255,255,255,.25)'; g.lineWidth = 1; g.setLineDash([3, 5]); g.strokeRect(c.x + .5, c.y + .5, c.w - 1, c.h - 1); g.setLineDash([]);
  }
  function cloud(g, x, y, s, col) { ell(g, x, y, s, s * .45, col); ell(g, x - s * .5, y + s * .08, s * .55, s * .35, col); ell(g, x + s * .55, y + s * .1, s * .5, s * .3, col); ell(g, x + s * .1, y - s * .25, s * .5, s * .4, col); }
  function bolt(g, b, t, phase, layer) {
    // phase: 0 sakin, 0-1 şarj, 2 çakma · layer: 'ground' | 'sky' | undefined (ikisi)
    if (layer !== 'sky') {
      if (phase > 0 && phase <= 1) {
        g.fillStyle = `rgba(255,240,120,${.08 + phase * .25 * (Math.sin(t * 30) * .3 + .7)})`; g.beginPath(); g.arc(b.x, b.y, b.r, 0, TAU); g.fill();
        g.strokeStyle = `rgba(255,240,120,${.4 + phase * .5})`; g.lineWidth = 2; g.setLineDash([5, 4]); g.beginPath(); g.arc(b.x, b.y, b.r * (1.3 - phase * .3), 0, TAU); g.stroke(); g.setLineDash([]);
      } else if (phase === 2) {
        g.fillStyle = 'rgba(255,255,220,.55)'; g.beginPath(); g.arc(b.x, b.y, b.r, 0, TAU); g.fill();
      } else { g.strokeStyle = 'rgba(255,255,255,.18)'; g.lineWidth = 1.5; g.setLineDash([3, 6]); g.beginPath(); g.arc(b.x, b.y, b.r, 0, TAU); g.stroke(); g.setLineDash([]); }
    }
    if (layer === 'ground') return;
    if (phase === 2) {
      g.strokeStyle = '#fffbd0'; g.lineWidth = 3.5; g.beginPath(); let yy = b.y - 66, xx = b.x; g.moveTo(xx, yy);
      while (yy < b.y) { yy += 10; xx = b.x + (Math.random() - .5) * 18; g.lineTo(xx, yy); } g.stroke();
      g.strokeStyle = '#fff'; g.lineWidth = 1.2; g.stroke();
    }
    cloud(g, b.x, b.y - 66 + Math.sin(t + b.off) * 2, 22, phase === 2 ? '#8890b8' : '#3c4468');
    cloud(g, b.x + 2, b.y - 70 + Math.sin(t + b.off) * 2, 17, phase === 2 ? '#aab0d0' : '#4b5580');
  }
  function guardian(g, gd, t, wi) {
    const Wd = WORLDS[wi], fr = gd.frozen > 0, x = gd.x, y = gd.y;
    for (const wv of gd.waves) { g.strokeStyle = `rgba(255,${fr ? 255 : 120},${fr ? 255 : 90},${Math.max(0, 1 - wv.r / 210)})`; g.lineWidth = 7; g.beginPath(); g.arc(wv.x, wv.y, wv.r, 0, TAU); g.stroke(); g.strokeStyle = 'rgba(255,255,255,.6)'; g.lineWidth = 2; g.stroke(); }
    const gl = g.createRadialGradient(x, y, 0, x, y, 60); gl.addColorStop(0, rgba(Wd.glow, .5)); gl.addColorStop(1, rgba(Wd.glow, 0)); g.fillStyle = gl; g.beginPath(); g.arc(x, y, 60, 0, TAU); g.fill();
    // yörüngedeki taşlar
    for (let k = 0; k < 5; k++) { const a = t * (fr ? 0 : 1.6) + k * TAU / 5; const rx = x + Math.cos(a) * 44, ry = y + Math.sin(a) * 18; ell(g, rx, ry, 6, 5, Wd.rock2); ell(g, rx - 1, ry - 2, 4, 2.5, Wd.rock); }
    // gövde
    const bg = g.createRadialGradient(x - 8, y - 10, 4, x, y, 34); bg.addColorStop(0, fr ? '#e0f7ff' : shade(Wd.rock, .3)); bg.addColorStop(1, fr ? '#8cc8e8' : Wd.rock2);
    g.fillStyle = bg; g.beginPath(); for (let k = 0; k < 8; k++) { const a = k * TAU / 8 + .2, rr = gd.r + (k % 2 ? 4 : -2); g.lineTo(x + Math.cos(a) * rr, y + Math.sin(a) * rr); } g.closePath(); g.fill();
    ell(g, x, y - gd.r * .55, gd.r * .9, gd.r * .3, fr ? '#f4fcff' : Wd.land);
    // göz
    ell(g, x, y + 2, 13, 10, '#fff8e8');
    const ang = gd.look || 0; circ(g, x + Math.cos(ang) * 4, y + 2 + Math.sin(ang) * 3, 6, fr ? '#5aa8d0' : '#d8392f'); circ(g, x + Math.cos(ang) * 4, y + 2 + Math.sin(ang) * 3, 2.8, '#1a0a0a');
    g.strokeStyle = '#2a1a1a'; g.lineWidth = 2.5; g.beginPath(); g.moveTo(x - 14, y - 9); g.lineTo(x - 4, y - 5); g.moveTo(x + 14, y - 9); g.lineTo(x + 4, y - 5); g.stroke();
  }

  /* Hareketli bulutlar (ön plan/arka plan) */
  function clouds(g, w, h, t, alpha = .35, n = 6, seed = 3) {
    const R = mulberry32(seed);
    for (let k = 0; k < n; k++) {
      const sp = 6 + R() * 10, s2 = 18 + R() * 26, y = R() * h, x = ((R() * (w + 160) + t * sp) % (w + 160)) - 80;
      cloud(g, x, y, s2, `rgba(255,255,255,${alpha * (.6 + R() * .4)})`);
    }
  }

  /* Kasaba binası */
  function building(g, k, lvl, x, y, t, sel) {
    const s2 = .75 + lvl * .045;
    g.save(); g.translate(x, y); g.scale(s2, s2);
    if (lvl === 0) {
      g.strokeStyle = 'rgba(255,255,255,.65)'; g.lineWidth = 2; g.setLineDash([4, 4]); g.strokeRect(-16, -22, 32, 22); g.setLineDash([]);
      g.fillStyle = '#8b6a43'; g.fillRect(-18, -2, 36, 4); g.fillStyle = 'rgba(255,255,255,.8)'; g.font = 'bold 18px system-ui'; g.textAlign = 'center'; g.fillText('+', 0, -6);
      g.restore(); return;
    }
    const walls = ['#f2e6cf', '#f4ead8', '#9b8e86', '#bfe8ff', '#f0d9b5', '#f3e2b6', '#e7dccb', '#d9c39b', '#efe7d6', '#fff6df'];
    const roofs = ['#3f6fb5', '#c0563e', '#4a4a58', '#7a5ad0', '#8d3d6d', '#c98b2f', '#2f7a9a', '#d8573f', '#9a7a3a', '#e0b23a'];
    ell(g, 0, 2, 24, 5, 'rgba(0,0,0,.2)');
    const tall = lvl >= 5 ? 1 : 0, wh = 22 + tall * 12;
    g.fillStyle = walls[k]; g.fillRect(-16, -wh, 32, wh);
    g.fillStyle = 'rgba(0,0,0,.08)'; g.fillRect(6, -wh, 10, wh);
    // pencere & kapı
    g.fillStyle = '#5a3a22'; g.fillRect(-4, -11, 8, 11);
    const lit = Math.sin(t * 2 + k) > -.3 ? '#ffe9a0' : '#ffd36e';
    g.fillStyle = lit; g.fillRect(-12, -17, 6, 6); g.fillRect(6, -17, 6, 6); if (tall) { g.fillRect(-12, -30, 6, 6); g.fillRect(6, -30, 6, 6); }
    // çatı
    g.fillStyle = roofs[k]; g.beginPath(); g.moveTo(-20, -wh); g.lineTo(0, -wh - 16); g.lineTo(20, -wh); g.fill();
    g.fillStyle = shade(roofs[k], .2); g.beginPath(); g.moveTo(-20, -wh); g.lineTo(0, -wh - 16); g.lineTo(-2, -wh); g.fill();
    const top = -wh - 16;
    // özel süs
    if (k === 0) { g.fillStyle = '#6b4a2a'; g.fillRect(-1, top - 12, 2, 12); g.fillStyle = '#d8392f'; g.beginPath(); g.moveTo(1, top - 12); g.lineTo(10 + Math.sin(t * 5) * 1.5, top - 9); g.lineTo(1, top - 6); g.fill(); }
    if (k === 1) { g.save(); g.translate(0, top + 4); g.rotate(t * 1.5); g.fillStyle = '#f4efe2'; for (let b = 0; b < 4; b++) { g.rotate(TAU / 4); g.fillRect(-2, 0, 4, 18); } g.restore(); circ(g, 0, top + 4, 2.5, '#6b4a2a'); }
    if (k === 2) { for (let p = 0; p < 3; p++) { const ph = (t * .6 + p / 3) % 1; circ(g, 10 + ph * 6, top + 4 - ph * 22, 3 + ph * 4, `rgba(200,200,210,${.6 - ph * .6})`); } g.fillStyle = '#555'; g.fillRect(8, top + 2, 5, 10); }
    if (k === 3) { g.fillStyle = '#9fe8ff'; g.beginPath(); g.moveTo(0, top - 14 + Math.sin(t * 2) * 2); g.lineTo(6, top - 2); g.lineTo(0, top + 4); g.lineTo(-6, top - 2); g.fill(); }
    if (k === 4) { g.fillStyle = '#fff'; g.fillRect(-7, top - 6, 14, 8); g.strokeStyle = '#8d3d6d'; g.beginPath(); g.moveTo(0, top - 6); g.lineTo(0, top + 2); g.stroke(); }
    if (k === 5) { for (let c = -1; c <= 1; c++) { g.fillStyle = '#e8c23a'; g.fillRect(22 + c * 6, -10, 3, 10); ell(g, 23.5 + c * 6, -11, 2.5, 4, '#f4d44a'); } }
    if (k === 6) { g.fillStyle = '#9a6a3c'; g.fillRect(16, -3, 16, 3); ship(g, 30, -12 + Math.sin(t * 2) * 1.5, 1, 0, t, s.sail, { scale: .45, noShadow: true }); }
    if (k === 7) { const bx = Math.cos(t * 1.4) * 16, by = top - 10 + Math.sin(t * 2.8) * 4; g.fillStyle = '#4fb3e8'; g.beginPath(); g.ellipse(bx, by, 4, 2.5, 0, 0, TAU); g.fill(); g.fillStyle = '#2f80b8'; g.beginPath(); g.moveTo(bx - 1, by); g.lineTo(bx - 4, by - 4 - Math.sin(t * 20) * 3); g.lineTo(bx + 2, by); g.fill(); }
    if (k === 8) { g.fillStyle = '#fff'; for (const c of [-14, -5, 4, 13]) g.fillRect(c - 1.5, -wh + 2, 3, wh - 2); }
    if (k === 9) { const gl = g.createRadialGradient(0, top - 8, 0, 0, top - 8, 18); gl.addColorStop(0, 'rgba(255,240,150,.9)'); gl.addColorStop(1, 'rgba(255,240,150,0)'); g.fillStyle = gl; g.beginPath(); g.arc(0, top - 8, 18, 0, TAU); g.fill(); circ(g, 0, top - 8, 4, '#fff8c0'); }
    if (lvl >= MAX_BUILD) { g.fillStyle = '#ffd84a'; g.font = 'bold 12px system-ui'; g.textAlign = 'center'; g.fillText('★', 0, top - 20); }
    if (sel) { g.strokeStyle = '#ffe27a'; g.lineWidth = 2; g.strokeRect(-22, -wh - 20, 44, wh + 24); }
    g.restore();
  }

  /* Kahraman portresi */
  function hero(g, x, y, sc, t, sail, gear, elColor) {
    const S = SAILS[sail] || SAILS[0];
    g.save(); g.translate(x, y + Math.sin(t * 2) * 2); g.scale(sc, sc);
    ell(g, 0, 58, 30, 6, 'rgba(0,0,0,.25)');
    // pelerin
    g.fillStyle = shade(S.b, -.2); g.beginPath(); g.moveTo(-12, -10); g.quadraticCurveTo(-30 + Math.sin(t * 3) * 3, 30, -24, 54); g.lineTo(20, 54); g.quadraticCurveTo(26, 20, 12, -10); g.fill();
    // cübbe
    const rg = g.createLinearGradient(0, -10, 0, 55); rg.addColorStop(0, S.a); rg.addColorStop(1, shade(S.a, -.3));
    g.fillStyle = rg; g.beginPath(); g.moveTo(-12, -8); g.lineTo(12, -8); g.lineTo(18, 54); g.lineTo(-18, 54); g.fill();
    g.fillStyle = S.b; g.fillRect(-15, 20, 30, 5);
    circ(g, 0, 22.5, 3, '#ffe27a');
    // kafa
    circ(g, 0, -20, 13, '#ffd9b0');
    g.fillStyle = '#6b3f22'; g.beginPath(); g.arc(0, -22, 13.5, Math.PI * 1.05, Math.PI * 1.95); g.fill();
    circ(g, -4.5, -19, 1.8, '#2a1a10'); circ(g, 4.5, -19, 1.8, '#2a1a10'); circ(g, -4, -19.6, .6, '#fff'); circ(g, 5, -19.6, .6, '#fff');
    g.strokeStyle = '#a0522d'; g.lineWidth = 1.2; g.beginPath(); g.arc(0, -15, 4, .2, Math.PI - .2); g.stroke();
    ell(g, -8, -15, 2.5, 1.5, 'rgba(255,120,120,.4)'); ell(g, 8, -15, 2.5, 1.5, 'rgba(255,120,120,.4)');
    // şapka
    g.fillStyle = S.b; g.beginPath(); g.moveTo(-18, -27); g.lineTo(18, -27); g.lineTo(4, -60 + Math.sin(t * 2) * 2); g.lineTo(6, -50); g.closePath(); g.fill();
    ell(g, 0, -27, 19, 4, shade(S.b, -.2)); circ(g, 4, -58 + Math.sin(t * 2) * 2, 3, '#ffe27a');
    // asa
    g.strokeStyle = '#6b4424'; g.lineWidth = 3; g.beginPath(); g.moveTo(22, 54); g.lineTo(26, -22); g.stroke();
    const gs = 4 + gear * .35, gl = g.createRadialGradient(26, -26, 0, 26, -26, gs * 4); gl.addColorStop(0, rgba(elColor, .9)); gl.addColorStop(1, rgba(elColor, 0));
    g.fillStyle = gl; g.beginPath(); g.arc(26, -26, gs * 4, 0, TAU); g.fill();
    g.fillStyle = elColor; g.beginPath(); g.moveTo(26, -26 - gs * 1.4); g.lineTo(26 + gs, -26); g.lineTo(26, -26 + gs * 1.4); g.lineTo(26 - gs, -26); g.fill();
    circ(g, 20, 4, 4.5, '#ffd9b0');
    g.restore();
  }

  /* Dünya kartı küçük resmi */
  function worldThumb(cv, wi) {
    const g = cv.getContext('2d'), w = cv.width, h = cv.height, R = mulberry32(wi * 77 + 5);
    sky(g, w, h, wi, 9);
    clouds(g, w, h, 40, .45, 5, wi + 2);
    const Wd = WORLDS[wi];
    island(g, w * .5, h * .55, w * .2, Wd.land, Wd.rock2);
    island(g, w * .18, h * .4, w * .08, Wd.land, Wd.rock2);
    island(g, w * .83, h * .45, w * .1, Wd.land, Wd.rock2);
    const fake = (x, y, r) => rock(g, { x, y, r, ph: 0, tree: true }, wi, 0);
    fake(w * .5 - 20, h * .5, 16); fake(w * .5 + 24, h * .52, 12);
    const tt = 1.3;
    if (wi === 1) vortex(g, { x: w * .78, y: h * .75, r: 26, ph: 0 }, tt, wi);
    if (wi === 2) spirit(g, { x: w * .78, y: h * .3, ph: 0, frozen: 0 }, tt);
    if (wi === 3) bramble(g, { ax: w * .62, ay: h * .82, bx: w * .92, by: h * .7, ph: 1 }, tt);
    if (wi === 4) wisp(g, { x: w * .8, y: h * .28, ph: 0, frozen: 0, gone: 0 }, tt);
    if (wi === 5) current(g, { x: w * .58, y: h * .72, w: w * .38, h: 30, dx: 1, dy: 0, str: 50 }, tt, false);
    if (wi === 6) bolt(g, { x: w * .8, y: h * .82, r: 22, off: 0 }, tt, 2);
    if (wi === 7) guardian(g, { x: w * .8, y: h * .3, r: 20, waves: [], frozen: 0, look: 2 }, tt, wi);
    ship(g, w * .3, h * .68, 1, -.08, 0, s.sail, { scale: 1.4 });
    for (let k = 0; k < 3; k++) seed(g, { x: w * (.15 + k * .08), y: h * (.85 - k * .05), ph: k }, k, wi);
  }

  return { ell, circ, shade, rgba, sky, island, rock, seed, harbor, ship, vortex, spirit, bramble, wisp, current, bolt, guardian, clouds, cloud, building, hero, worldThumb };
})();
