const CACHE_NAME = 'trrpg-story-assets-v1';
self.addEventListener('install', event => { self.skipWaiting(); });
self.addEventListener('activate', event => {
  event.waitUntil((async () => {
    const names = await caches.keys();
    await Promise.all(names.filter(name => name.startsWith('trrpg-story-assets-') && name !== CACHE_NAME).map(name => caches.delete(name)));
    await self.clients.claim();
  })());
});
self.addEventListener('fetch', event => {
  const request = event.request;
  if (request.method !== 'GET') return;
  const url = new URL(request.url);
  if (url.origin !== self.location.origin) return;
  const isLiveStoryData = /\\/(?:story_tree|story_scripts|audio_names)\\.json$/.test(url.pathname);
  event.respondWith((async () => {
    if (isLiveStoryData) {
      try {
        const fresh = await fetch(new Request(request, { cache: 'no-store' }));
        if (fresh.ok) {
          const cache = await caches.open(CACHE_NAME);
          await cache.put(request, fresh.clone());
        }
        return fresh;
      } catch (error) {
        const cached = await caches.match(request);
        if (cached) return cached;
        throw error;
      }
    }
    const cached = await caches.match(request);
    if (cached) return cached;
    return fetch(request);
  })());
});
