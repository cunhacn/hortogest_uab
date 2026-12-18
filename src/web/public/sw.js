/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Service worker do HortoGest (PWA de registo rápido de despesas — EMS-RN-001).
// Estratégia: o "shell" (HTML, JS, CSS, ícones) é servido da cache quando não há rede; a API nunca é guardada em cache
// (as despesas por enviar ficam na fila local da página e são reenviadas quando a ligação volta).
const CACHE = "hortogest-shell-v4";
const SHELL = ["/", "/m/despesa", "/manifest.json", "/logo.svg", "/icon-192.png"];

self.addEventListener("install", (e) => {
  e.waitUntil(caches.open(CACHE).then((c) => c.addAll(SHELL)).then(() => self.skipWaiting()));
});

self.addEventListener("activate", (e) => {
  e.waitUntil(caches.keys().then((ks) => Promise.all(ks.filter((k) => k !== CACHE).map((k) => caches.delete(k)))).then(() => self.clients.claim()));
});

self.addEventListener("fetch", (e) => {
  const url = new URL(e.request.url);
  if (e.request.method !== "GET" || url.origin !== location.origin) return;
  if (url.pathname.startsWith("/api/") || url.pathname.startsWith("/auth/") || url.pathname.startsWith("/health")) return;
  if (e.request.mode === "navigate") {
    // rede primeiro; sem rede, a aplicação (SPA) a partir da cache
    e.respondWith(fetch(e.request).then((r) => { const copy = r.clone(); caches.open(CACHE).then((c) => c.put("/", copy)); return r; })
      .catch(() => caches.match("/").then((r) => r ?? caches.match("/m/despesa"))));
    return;
  }
  if (url.pathname.startsWith("/assets/") || SHELL.includes(url.pathname)) {
    // ficheiros com hash no nome: cache primeiro
    e.respondWith(caches.match(e.request).then((hit) => hit ?? fetch(e.request).then((r) => { const copy = r.clone(); caches.open(CACHE).then((c) => c.put(e.request, copy)); return r; })));
  }
});
