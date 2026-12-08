const CACHE_NAME = 'trrpg-story-assets-v1';
const ASSET_CACHE_BEHAVIOR_VERSION = 2;

self.addEventListener('message', event => {
  if (event.data?.type === 'ASSET_CACHE_PING') {
    event.ports?.[0]?.postMessage({ type: 'ASSET_CACHE_PONG', version: ASSET_CACHE_BEHAVIOR_VERSION });
  }
});

self.addEventListener('install', event => {
  event.waitUntil(self.skipWaiting());
});

self.addEventListener('activate', event => {
  event.waitUntil((async () => {
    const names = await caches.keys();
    await Promise.all(
      names
        .filter(name => name.startsWith('trrpg-story-assets-') && name !== CACHE_NAME)
        .map(name => caches.delete(name))
    );
    await self.clients.claim();
  })());
});

self.addEventListener('fetch', event => {
  const request = event.request;
  if (request.method !== 'GET') return;

  const url = new URL(request.url);
  if (url.origin !== self.location.origin) return;

  // Keep the page shell and manifest fresh. All actual story/media resources
  // use the shared preloaded cache first, including TextAsset and story JSON.
  const isAppShell =
    request.mode === 'navigate' ||
    /\/(?:index\.html|service-worker\.js|asset_manifest\.json)$/.test(url.pathname);
  if (isAppShell) return;

  event.respondWith((async () => {
    const cache = await caches.open(CACHE_NAME);
    const cached = await cache.match(request, { ignoreSearch: true });
    if (cached) return cached;

    // No preloaded copy exists: fetch it once, then keep a local copy for
    // subsequent use. A failed cache write must not prevent the response.
    const response = await fetch(request);
    if (response.ok && response.type !== 'opaque') {
      try {
        await cache.put(request, response.clone());
      } catch (error) {
        console.warn('Asset cache write failed:', url.pathname, error);
      }
    }
    return response;
  })());
});
