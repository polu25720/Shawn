// 今夜观星：离线缓存。更新软件后把下面的版本号加 1，旧缓存会被清掉。
const VERSION = "stargaze-v1";
const FILES = ["./", "./index.html", "./manifest.webmanifest", "./icon-192.png", "./icon-512.png", "./apple-touch-icon.png"];

self.addEventListener("install", e => {
  e.waitUntil(caches.open(VERSION).then(c => c.addAll(FILES)).then(() => self.skipWaiting()));
});
self.addEventListener("activate", e => {
  e.waitUntil(caches.keys().then(ks => Promise.all(ks.filter(k => k !== VERSION).map(k => caches.delete(k)))).then(() => self.clients.claim()));
});
// 本站文件：先联网取最新的，4 秒内取不到（或没有网络）就用缓存。天气等外部接口不经过这里。
self.addEventListener("fetch", e => {
  const url = new URL(e.request.url);
  if (e.request.method !== "GET" || url.origin !== self.location.origin) return;
  e.respondWith(new Promise(resolve => {
    let done = false;
    const fromCache = () => caches.match(e.request, {ignoreSearch: true}).then(r => r || caches.match("./index.html"));
    const timer = setTimeout(() => { if (!done) { done = true; resolve(fromCache()); } }, 4000);
    fetch(e.request).then(res => {
      if (res && res.ok) { const copy = res.clone(); caches.open(VERSION).then(c => c.put(e.request, copy)); }
      clearTimeout(timer); if (!done) { done = true; resolve(res); }
    }).catch(() => { clearTimeout(timer); if (!done) { done = true; resolve(fromCache()); } });
  }));
});
