'use strict';
/* Rüzgârın İzi — çekirdek: sabitler, yardımcılar, kayıt, ekonomi */
const W = 360, H = 580;               // oyun alanı (mantıksal piksel)
const LEVELS_PER_WORLD = 30, MAIN_PER_WORLD = 25, TOTAL_LEVELS = 240;
const $ = id => document.getElementById(id);
const clamp = (v, a, b) => v < a ? a : v > b ? b : v;
const lerp = (a, b, t) => a + (b - a) * t;
const dist = (ax, ay, bx, by) => Math.hypot(ax - bx, ay - by);
const TAU = Math.PI * 2;
function mulberry32(a) { return function () { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
function esc(t) { return String(t).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c])); }
function fmt(n) { return Math.floor(n).toLocaleString('tr-TR'); }

const WORLDS = [
  { name: 'Yeşil Vadi', icon: '🌿', sky: ['#7cc8f0', '#dff5e6'], far: '#a7d3b4', land: '#7cc35a', land2: '#4f9a45', rock: '#8f86a0', rock2: '#5f5870', glow: '#fff3a0', hazard: null, el: 0,
    intro: 'Rüzgâr yollarını çizmeyi öğren. Kayalara çarpmak enerjini azaltır.' },
  { name: 'Kayıp Çöl', icon: '🏜️', sky: ['#f2b36a', '#fde9c4'], far: '#e3b47e', land: '#ecc87f', land2: '#c99a52', rock: '#b58058', rock2: '#86573a', glow: '#fff0b0', hazard: 'vortex', el: 1,
    intro: 'Kum girdapları gemini yavaşlatır ve enerji emer. HORTUM elementi girdaplardan etkilenmez ve daha hızlıdır.' },
  { name: 'Buz Krallığı', icon: '❄️', sky: ['#8db9ea', '#ebf7ff'], far: '#b9d5ee', land: '#f2fbff', land2: '#b9dcf2', rock: '#8399bb', rock2: '#566b8f', glow: '#e0fbff', hazard: 'spirit', el: 2,
    intro: 'Buz ruhları devriye gezer; onlara çarpma. BUZ elementi yakınındaki ruhları dondurup zararsız kılar.' },
  { name: 'Ateş Diyarı', icon: '🌋', sky: ['#4a2236', '#ea8a58'], far: '#7a3a3a', land: '#6a5050', land2: '#3c2d33', rock: '#5f4a55', rock2: '#3a2b35', glow: '#ffd27a', hazard: 'bramble', el: 3,
    intro: 'Dikenli sarmaşıklar yolları kapatır. ATEŞ elementi onları yakarak geçer.' },
  { name: 'Gizemli Orman', icon: '🍄', sky: ['#32285a', '#8f79c2'], far: '#4c3f78', land: '#5aa36a', land2: '#2f6b4a', rock: '#6f6390', rock2: '#463e62', glow: '#d8ffb0', hazard: 'wisp', el: 4,
    intro: 'Hayaletler gemini kovalar. YAŞAM elementi bir çarpışmayı emen kalkan verir; BUZ onları dondurur.' },
  { name: 'Sonsuz Okyanus', icon: '🌊', sky: ['#4fb8da', '#cdf3ff'], far: '#62b3cf', land: '#7fd6b9', land2: '#3c9a8c', rock: '#7393a7', rock2: '#4b6879', glow: '#e6fffb', hazard: 'current', el: 5,
    intro: 'Rüzgâr akıntıları gemini sürükler. FIRTINA elementi akıntılara bağışıktır.' },
  { name: 'Fırtına Ülkesi', icon: '⚡', sky: ['#252d4d', '#6f7fae'], far: '#3a4570', land: '#73909f', land2: '#465e72', rock: '#585f7e', rock2: '#363b57', glow: '#fffbb0', hazard: 'lightning', el: 5,
    intro: 'Kara bulutlar yıldırım düşürür: parlayan halkadan uzak dur. FIRTINA elementi yıldırımlara bağışıktır.' },
  { name: 'Gökyüzü Tapınağı', icon: '🌟', sky: ['#f0cf92', '#fff7e2'], far: '#ead3a2', land: '#f4e6bf', land2: '#c9ad6f', rock: '#c2b292', rock2: '#8f7d5e', glow: '#ffffff', hazard: 'mix', el: 0,
    intro: 'Tüm tehlikeler bir arada! Doğru anda doğru elemente geçmek zaferin anahtarı.' },
];
const ELEMENTS = [
  { name: 'Esinti', icon: '💨', color: '#e8ffff', desc: 'Dengeli rüzgâr. Enerjiyi %15 daha verimli kullanır.' },
  { name: 'Hortum', icon: '🌀', color: '#f6c98e', desc: '%40 daha hızlı; kum girdaplarından etkilenmez. Biraz fazla enerji harcar.' },
  { name: 'Buz', icon: '❄️', color: '#9fe8ff', desc: 'Yakındaki buz ruhlarını, hayaletleri ve muhafızı dondurur.' },
  { name: 'Ateş', icon: '🔥', color: '#ffad6d', desc: 'Dikenli sarmaşıkları yakarak geçer.' },
  { name: 'Yaşam', icon: '🌱', color: '#a3ff9d', desc: 'Kalkan: bir çarpışmayı emer, 5 saniyede yenilenir.' },
  { name: 'Fırtına', icon: '⚡', color: '#fff78a', desc: 'Rüzgâr akıntılarına ve yıldırımlara bağışıktır.' },
];
const ELEMENT_UNLOCK = [1, 31, 61, 91, 121, 151];   // bu bölüm açılınca element açılır
const SWITCH_COST = 4;
const BUILDINGS = [
  { name: 'Belediye', icon: '🏛️', eff: l => `Sefer altını +%${l * 4}` },
  { name: 'Değirmen', icon: '🌬️', eff: l => `En yüksek enerji +${l * 3}` },
  { name: 'Demirci', icon: '⚒️', eff: l => `Çarpışma hasarı −%${l * 5}` },
  { name: 'Kristal Madeni', icon: '💎', eff: l => l ? `Günde ${mineGems(l)} kristal` : 'Günlük kristal üretir' },
  { name: 'Akademi', icon: '📚', eff: l => `Deneyim +%${l * 6}` },
  { name: 'Çiftlik', icon: '🌾', eff: l => l ? `Günde ${l * 30} altın` : 'Günlük altın üretir' },
  { name: 'Liman', icon: '⚓', eff: l => `Liman alanı +${l * 2}` },
  { name: 'Yoldaş Evi', icon: '🐦', eff: l => `Tohum toplama alanı +${l * 2}` },
  { name: 'Müze', icon: '🏺', eff: l => `3 yıldızda +${l * 5} altın` },
  { name: 'Rüzgâr Tapınağı', icon: '✨', eff: l => `Gemi hızı +%${l * 2}` },
];
const MAX_BUILD = 10, MAX_GEAR = 20;
const buildCost = l => 100 + 75 * l + (l >= 5 ? (l - 4) * 60 : 0);
const gearCost = l => 150 + 100 * l;
const mineGems = l => l;
const SAILS = [
  { name: 'Klasik', a: '#f4efe2', b: '#d8573f', cost: 0 },
  { name: 'Gün Batımı', a: '#ffb36b', b: '#d9455f', cost: 10 },
  { name: 'Zümrüt', a: '#7fe0a6', b: '#1f7a5a', cost: 15 },
  { name: 'Gece', a: '#5468b8', b: '#f5d36a', cost: 20 },
  { name: 'Ejder', a: '#d94c4c', b: '#2b2b3a', cost: 30 },
  { name: 'Altın', a: '#ffe27a', b: '#b0721c', cost: 50 },
];
const SECRET_REQ = [40, 50, 58, 66];  // gizli bölümlerin dünya yıldızı şartı
const EVENTS = [
  { d: 1, name: 'Günlük Esinti', icon: '☀️', target: 3, gold: 150, gems: 2 },
  { d: 3, name: 'Üç Günlük Kervan', icon: '🌙', target: 9, gold: 450, gems: 6 },
  { d: 7, name: 'Haftalık Festival', icon: '🏆', target: 20, gold: 1050, gems: 14 },
];
const DAILY_GIFT = [[60, 0], [80, 0], [100, 1], [120, 0], [150, 1], [200, 1], [300, 3]];
const ACHIEVEMENTS = [
  { id: 'first', icon: '⛵', name: 'İlk Sefer', desc: 'İlk bölümü tamamla', gems: 2, test: () => doneCount() >= 1 },
  { id: 'w1', icon: '🌿', name: 'Vadinin Muhafızı', desc: 'Yeşil Vadi muhafızını yen', gems: 5, test: () => !!s.stars[30] },
  { id: 'stars50', icon: '⭐', name: 'Yıldız Avcısı', desc: '50 yıldız topla', gems: 5, test: () => totalStars() >= 50 },
  { id: 'build5', icon: '🏗️', name: 'Kasaba Kurucu', desc: 'Toplam 15 bina seviyesi', gems: 4, test: () => s.build.reduce((a, b) => a + b, 0) >= 15 },
  { id: 'secret', icon: '🌫️', name: 'Sisin Ardında', desc: 'Bir gizli bölüm bitir', gems: 6, test: () => Object.keys(s.stars).some(k => isSecret(+k) && s.stars[k]) },
  { id: 'w4', icon: '🔥', name: 'Alevlerin Efendisi', desc: 'Ateş Diyarı muhafızını yen', gems: 8, test: () => !!s.stars[120] },
  { id: 'stars200', icon: '🌠', name: 'Takımyıldız', desc: '200 yıldız topla', gems: 12, test: () => totalStars() >= 200 },
  { id: 'gear10', icon: '🪄', name: 'Usta Asa', desc: 'Asayı 10. seviyeye çıkar', gems: 6, test: () => s.gear >= 10 },
  { id: 'all', icon: '👑', name: 'Gökyüzünün Son Muhafızı', desc: 'Tapınak muhafızını yen', gems: 30, test: () => !!s.stars[240] },
];

/* ---------- Kayıt ---------- */
const SAVE_KEY = 'windbound-v2';
const defaults = () => ({ v: 2, gold: 250, gems: 15, xp: 0, stars: {}, build: Array(10).fill(0), gear: 0, sail: 0, sails: [0], hints: 3,
  claims: {}, events: {}, sound: true, music: true, vibe: true, tut: { draw: 0, rock: 0, hint: 0 }, seenWorld: {}, daily: { last: '', streak: 0 },
  collect: {}, ach: {}, stats: { runs: 0, wins: 0, crashes: 0, seeds: 0 }, lastWorld: 0 });
let s = load();
function load() {
  const d = defaults();
  try {
    const raw = localStorage.getItem(SAVE_KEY);
    if (raw) {
      const o = JSON.parse(raw);
      const r = Object.assign(d, o);
      r.build = Array.from({ length: 10 }, (_, i) => clamp(+(o.build || [])[i] || 0, 0, MAX_BUILD));
      r.tut = Object.assign(defaults().tut, o.tut || {}); r.stats = Object.assign(defaults().stats, o.stats || {});
      r.daily = Object.assign(defaults().daily, o.daily || {});
      if (!Array.isArray(r.sails) || !r.sails.includes(0)) r.sails = [0];
      sanitize(r); return r;
    }
    // eski prototip (v1) kaydını aktar
    const old = JSON.parse(localStorage.getItem('windbound-v1') || 'null');
    if (old && typeof old === 'object') {
      d.gold = +old.gold || d.gold; d.gems = +old.gems || d.gems; d.xp = +old.xp || 0; d.gear = clamp(+old.gear || 0, 0, MAX_GEAR);
      if (Array.isArray(old.build)) d.build = Array.from({ length: 10 }, (_, i) => clamp(+old.build[i] || 0, 0, MAX_BUILD));
      if (old.done) for (const k in old.done) if (old.done[k] && +k >= 1 && +k <= TOTAL_LEVELS) d.stars[k] = 1;
      d.sound = old.sound !== false; if (old.tutorial) d.tut.draw = 1;
    }
  } catch (e) { /* bozuk kayıt: varsayılanla devam */ }
  return d;
}
function sanitize(r) {
  for (const k of ['gold', 'gems', 'xp', 'hints', 'gear']) r[k] = Math.max(0, Math.floor(+r[k] || 0));
  r.gear = Math.min(r.gear, MAX_GEAR);
  if (!r.stars || typeof r.stars !== 'object') r.stars = {};
  for (const k in r.stars) { const v = +r.stars[k]; if (!(+k >= 1 && +k <= TOTAL_LEVELS) || !(v >= 1)) delete r.stars[k]; else r.stars[k] = Math.min(3, Math.floor(v)); }
  if (!r.sails.includes(r.sail)) r.sail = 0;
}
let saveTimer = 0;
function save() { try { localStorage.setItem(SAVE_KEY, JSON.stringify(s)); } catch (e) { } }
function saveSoon() { clearTimeout(saveTimer); saveTimer = setTimeout(save, 250); }
addEventListener('pagehide', save);

/* ---------- Zaman (yerel takvim) ---------- */
function dayNum(d = new Date()) { return Math.floor((Date.UTC(d.getFullYear(), d.getMonth(), d.getDate())) / 86400000); }
function dayKey(d = new Date()) { return d.getFullYear() + '-' + String(d.getMonth() + 1).padStart(2, '0') + '-' + String(d.getDate()).padStart(2, '0'); }
function periodIndex(days) { const n = dayNum(); return days === 7 ? Math.floor((n + 3) / 7) : Math.floor(n / days); } // 7: Pazartesi başlangıçlı hafta (1970-01-01 Perşembe)
function eventKey(days) { return days + ':' + periodIndex(days); }
function msLeft(days) {
  const n = dayNum(); const endDay = days === 7 ? (Math.floor((n + 3) / 7) + 1) * 7 - 3 : (Math.floor(n / days) + 1) * days;
  const now = new Date(); const midnight = new Date(now.getFullYear(), now.getMonth(), now.getDate() + 1);
  return (endDay - n - 1) * 86400000 + (midnight - now);
}
function leftText(ms) { const h = Math.floor(ms / 3600000), m = Math.floor(ms % 3600000 / 60000); return h >= 24 ? `${Math.floor(h / 24)} gün ${h % 24} sa` : `${h} sa ${m} dk`; }
function pruneOld() {
  const keep = new Set(EVENTS.map(e => eventKey(e.d)));
  for (const k in s.events) if (!keep.has(k)) delete s.events[k];
  for (const k in s.claims) if (!keep.has(k)) delete s.claims[k];
}

/* ---------- İlerleme ---------- */
const worldOf = n => Math.floor((n - 1) / LEVELS_PER_WORLD);
const idxOf = n => (n - 1) % LEVELS_PER_WORLD;
const isBoss = n => idxOf(n) === 29;
const isSecret = n => { const j = idxOf(n); return j >= 25 && j <= 28; };
const isDone = n => !!s.stars[n];
function worldStars(i) { let t = 0; for (let n = i * 30 + 1; n <= i * 30 + 30; n++) t += s.stars[n] || 0; return t; }
function totalStars() { let t = 0; for (const k in s.stars) t += s.stars[k]; return t; }
function doneCount() { return Object.keys(s.stars).length; }
function avail(n) {
  if (n < 1 || n > TOTAL_LEVELS) return false;
  const i = worldOf(n), j = idxOf(n);
  if (j === 0) return i === 0 || isDone(i * 30);
  if (j < 25) return isDone(n - 1);
  if (j === 29) return isDone(i * 30 + 25);
  return isDone(i * 30 + 25) && worldStars(i) >= SECRET_REQ[j - 25];
}
function worldOpen(i) { return avail(i * 30 + 1); }
function currentLevel() {
  for (let n = 1; n <= TOTAL_LEVELS; n++) if (!isSecret(n) && avail(n) && !isDone(n)) return n;
  return TOTAL_LEVELS;
}
function nextLevel(n) {
  const i = worldOf(n), j = idxOf(n);
  if (n >= TOTAL_LEVELS) return 0;
  if (j < 24) return n + 1;
  if (j === 24 || j >= 25 && j < 29) { if (j >= 25 && avail(n + 1) && !isDone(n + 1)) return n + 1; return i * 30 + 30; }
  return n + 1;
}
function elementUnlocked(k) { return avail(ELEMENT_UNLOCK[k]) || isDone(ELEMENT_UNLOCK[k]); }
function playerLevel() { return 1 + Math.floor(Math.sqrt(s.xp / 60)); }
function xpFor(l) { return (l - 1) * (l - 1) * 60; }

/* ---------- Ekonomi ---------- */
function addReward(g = 0, gem = 0, xp = 0) {
  const before = playerLevel();
  s.gold += Math.round(g); s.gems += gem; s.xp += Math.round(xp);
  const after = playerLevel();
  if (after > before) { const bonus = (after - before) * 2; s.gems += bonus; setTimeout(() => toast(`⬆️ Seviye ${after}! +${bonus} 💎`), 600); }
  saveSoon(); updateTop();
}
function checkAchievements() {
  for (const a of ACHIEVEMENTS) if (!s.ach[a.id] && a.test()) { s.ach[a.id] = 1; s.gems += a.gems; toast(`🏅 Başarım: ${a.name} · +${a.gems} 💎`); }
  saveSoon(); updateTop();
}
