/* Çevrimdışı oynanış için basit önbellek */
const CACHE = 'ruzgarin-izi-v1';
const FILES = ['./', 'index.html', 'style.css', 'js/core.js', 'js/audio.js', 'js/level.js', 'js/art.js', 'js/play.js', 'js/ui.js', 'manifest.webmanifest', 'icon.svg', 'icon-192.png', 'icon-512.png', 'gizlilik.html'];
self.addEventListener('install', e => { e.waitUntil(caches.open(CACHE).then(c => c.addAll(FILES)).then(() => self.skipWaiting())); });
self.addEventListener('activate', e => { e.waitUntil(caches.keys().then(ks => Promise.all(ks.filter(k => k !== CACHE).map(k => caches.delete(k)))).then(() => self.clients.claim())); });
self.addEventListener('fetch', e => {
  if (e.request.method !== 'GET') return;
  // önce ağ, olmazsa önbellek: güncellemeler hemen gelir, çevrimdışı da çalışır
  e.respondWith(fetch(e.request).then(r => { const copy = r.clone(); if (r.ok) caches.open(CACHE).then(c => c.put(e.request, copy)); return r; }).catch(() => caches.match(e.request, { ignoreSearch: true })));
});
