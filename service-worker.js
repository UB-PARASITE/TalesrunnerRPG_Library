const CACHE_NAME = 'trrpg-story-assets-v1';
const ASSET_CACHE_BEHAVIOR_VERSION = 5;
const FORCE_REFRESH_HEADER = 'x-trrpg-force-asset-refresh';

self.addEventListener('message', event => {
  if (event.data?.type === 'ASSET_CACHE_PING') {
    event.ports?.[0]?.postMessage({ type: 'ASSET_CACHE_PONG', version: ASSET_CACHE_BEHAVIOR_VERSION });
  }
});

self.addEventListener('install', event => {
  event.waitUntil(self.skipWaiting());
});

self.addEventListener('activate', event => {
  // Keep previously cached story assets across service-worker updates.
  // Cache cleanup is intentionally not automatic; users may clear site data
  // through browser settings if they explicitly want to reclaim storage.
  event.waitUntil(self.clients.claim());
});

self.addEventListener('fetch', event => {
  const request = event.request;
  if (request.method !== 'GET') return;

  const url = new URL(request.url);
  if (url.origin !== self.location.origin) return;

  // Keep the page shell and manifest fresh.
  const isAppShell =
    request.mode === 'navigate' ||
    url.pathname.endsWith('/index.html') ||
    url.pathname.endsWith('/service-worker.js') ||
    url.pathname.endsWith('/asset_manifest.json');
  if (isAppShell) return;

  const forceRefresh = request.headers.get(FORCE_REFRESH_HEADER) === '1';
  const isTextAsset = url.pathname.toLowerCase().includes('/textasset/');
  event.respondWith((async () => {
    const cache = await caches.open(CACHE_NAME);

    // TextAsset files are required by the app at startup. Revalidate them
    // against the server on each entry, then retain the successful response
    // for offline fallback. They are intentionally excluded from manual preload.
    if (isTextAsset && !forceRefresh) {
      try {
        const response = await fetch(request, { cache: 'no-cache' });
        if (response.ok && response.type !== 'opaque') {
          try {
            const cacheKey = new Request(url.href, { method: 'GET' });
            await cache.put(cacheKey, response.clone());
          } catch (error) {
            console.warn('TextAsset cache write failed:', url.pathname, error);
          }
        }
        return response;
      } catch (error) {
        const cached = await cache.match(request, { ignoreSearch: true });
        if (cached) return cached;
        throw error;
      }
    }

    if (!forceRefresh) {
      const cached = await cache.match(request, { ignoreSearch: true });
      if (cached) return cached;
    }

    // Forced refreshes bypass Cache Storage and the browser HTTP cache, then
    // replace the existing entry under its canonical URL.
    const networkRequest = forceRefresh
      ? new Request(url.href, { method: 'GET', credentials: 'same-origin', cache: 'no-store' })
      : request;
    const response = await fetch(networkRequest);
    if (response.ok && response.type !== 'opaque') {
      try {
        const cacheKey = new Request(url.href, { method: 'GET' });
        await cache.put(cacheKey, response.clone());
      } catch (error) {
        console.warn('Asset cache write failed:', url.pathname, error);
      }
    }
    return response;
  })());
});
