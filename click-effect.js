/* 點擊特效(ParticleSystem 版)
 * 點擊:Glow01 / Pulse01 / Spin01Tile01 / RectangleStar / GlowRectangle / CuteStarGold + Click.wav
 * 按住拖曳:TrailerGold 拖尾 + CuteStarGold
 * 素材位於 ./Textures 與 ./Audio(相對於本檔案)。
 * 整體大小 ×0.5(SCALE)、效果速度 ×1.5(SPEED)。 */
(() => {
'use strict';
if (window.__clickFxLoaded) return;
window.__clickFxLoaded = true;

const SCALE = 0.5, SPEED = 1.5, RECT_EXTRA = 0.75, GOLD = '#ffd45a';
const BASE = new URL('./ClickEffect/', document.currentScript ? document.currentScript.src : location.href);
const TEX = { glow: 'Glow01', pulse: 'Pulse01', spin: 'Spin01Tile01', rect: 'RectangleStar', star: 'CuteStarGoldTile', rbit: 'GlowRectangle', trail: 'TrailerGold' };
const SOUND_URL = new URL('Audio/Click.wav', BASE).href;

// ── 畫布:全螢幕、不攔截點擊、永遠在最上層 ──
const style = document.createElement('style');
style.textContent = '#clickFxCanvas{position:fixed;left:0;top:0;width:100%;height:100%;pointer-events:none;z-index:2147483647}';
document.head.appendChild(style);
const cv = document.createElement('canvas');
cv.id = 'clickFxCanvas';
cv.setAttribute('aria-hidden', 'true');
document.body.appendChild(cv);
const ctx = cv.getContext('2d');
let W = 0, H = 0, dpr = 1;
function resize() {
  dpr = Math.min(window.devicePixelRatio || 1, 2);
  W = window.innerWidth; H = window.innerHeight;
  cv.width = Math.round(W * dpr); cv.height = Math.round(H * dpr);
}
window.addEventListener('resize', resize);
resize();

// ── 貼圖 ──
const img = {};
for (const k in TEX) {
  const i = new Image();
  i.decoding = 'async';
  i.src = new URL('Textures/' + TEX[k] + '.png', BASE).href;
  img[k] = i;
}
const usable = k => img[k] && img[k].complete && img[k].naturalWidth > 0;
const tc = {};
function tinted(k, c) {                       // 以乘色方式染色(保留貼圖明暗)
  const id = k + c;
  if (tc[id]) return tc[id];
  const s = img[k], o = document.createElement('canvas');
  o.width = s.naturalWidth; o.height = s.naturalHeight;
  const g = o.getContext('2d');
  g.drawImage(s, 0, 0);
  g.globalCompositeOperation = 'multiply'; g.fillStyle = c; g.fillRect(0, 0, o.width, o.height);
  g.globalCompositeOperation = 'destination-in'; g.drawImage(s, 0, 0);
  return (tc[id] = o);
}

// ── 音效(沿用頁面的整體音量 masterVolume)──
let ac = null, bufPromise = null;
const wavData = fetch(SOUND_URL).then(r => { if (!r.ok) throw Error('HTTP ' + r.status); return r.arrayBuffer(); });
wavData.catch(e => console.warn('Click sound unavailable:', e));
function playClick() {
  try {
    if (!ac) {
      const AC = window.AudioContext || window.webkitAudioContext;
      if (!AC) return;
      ac = new AC();
      bufPromise = wavData.then(d => new Promise((res, rej) => ac.decodeAudioData(d, res, rej)));
      bufPromise.catch(() => {});
    }
    if (ac.state === 'suspended') ac.resume();
    const master = (typeof masterVolume === 'number') ? masterVolume : 1;
    const effect = (typeof sfxVolume === 'number') ? sfxVolume : 1;
    const vol = master * effect;
    if (vol <= 0) return;
    bufPromise.then(buf => {
      const src = ac.createBufferSource(), gain = ac.createGain();
      gain.gain.value = vol;
      src.buffer = buf; src.connect(gain); gain.connect(ac.destination); src.start();
    }).catch(() => {});
  } catch (e) { /* 音效失敗不影響畫面 */ }
}

// ── ParticleSystem(仿 Unity:Burst、Lifetime、Size/Alpha over Lifetime、Texture Sheet Animation、Blend)──
const R = (a, b) => a + Math.random() * (b - a);
const rv = v => Array.isArray(v) ? R(v[0], v[1]) : v;
const eo = q => 1 - Math.pow(1 - q, 3);

class ParticleSystem {
  constructor(c) { this.c = c; this.a = []; }
  spawn(x, y, o = {}) {
    const c = this.c;
    this.a.push({
      t0: performance.now() + rv(c.delay || 0) * 1000 / SPEED,
      life: rv(c.life) * 1000 / SPEED,
      x, y,
      ang: o.ang != null ? o.ang : R(0, 6.2832),
      dist: rv(c.travel || 0), size: rv(c.size || 0),
      rot: o.rot != null ? o.rot : rv(c.rot || 0), spin: rv(c.spin || 0), seg: o.seg
    });
  }
  burst(x, y) {
    const c = this.c, n = rv(c.count || 1), b0 = R(0, 6.2832);
    for (let i = 0; i < n; i++) this.spawn(x, y, { ang: c.even ? b0 + i * 6.2832 / n + R(-.25, .25) : R(0, 6.2832) });
  }
  render(now) {
    const c = this.c, sh = c.sheet;
    if (!this.a.length) return;
    const ok = usable(c.tex), im = ok ? (c.color ? tinted(c.tex, c.color) : img[c.tex]) : null;
    for (let i = this.a.length - 1; i >= 0; i--) {
      const p = this.a[i], t = now - p.t0;
      if (t >= p.life) { this.a.splice(i, 1); continue; }
      if (t < 0 || !im) continue;
      const q = t / p.life, e = (c.ease || eo)(q);
      let px = p.x + Math.cos(p.ang) * p.dist * SCALE * e;
      let py = p.y + Math.sin(p.ang) * p.dist * SCALE * e + (c.fall || 0) * SCALE * q * q;
      let w, h, rot = p.rot + p.spin * q;
      if (p.seg) {                                   // 拖尾:沿移動方向拉伸,貼圖頭部在左側
        const L = Math.max(40, Math.min(150, p.seg.len * 2.4)) * (1 - .5 * q);
        w = L; h = c.thick * SCALE * (1 - .4 * q); rot = p.seg.ang + Math.PI;
        px = p.seg.x - Math.cos(p.seg.ang) * L * .4; py = p.seg.y - Math.sin(p.seg.ang) * L * .4;
      } else {
        const s = (typeof c.size === 'function' ? c.size(q) : p.size) * (c.scale ? c.scale(q) : 1) * SCALE;
        w = h = s;
      }
      ctx.save();
      ctx.globalAlpha = Math.max(0, Math.min(1, c.alpha ? c.alpha(q) : 1));
      ctx.globalCompositeOperation = c.add ? 'lighter' : 'source-over';
      ctx.translate(px, py); ctx.rotate(rot);
      if (sh) {
        const n = sh.frames, f = Math.min(n - 1, Math.floor(q * n)), fi = sh.rev ? n - 1 - f : f;
        ctx.drawImage(im, (fi % sh.cols) * sh.w, ((fi / sh.cols) | 0) * sh.h, sh.w, sh.h, -w / 2, -h / 2, w, h);
      } else ctx.drawImage(im, -w / 2, -h / 2, w, h);
      ctx.restore();
    }
  }
}

// 長度為設計像素(執行時 × SCALE),時間為秒(執行時 ÷ SPEED)
const glow  = new ParticleSystem({ tex: 'glow', add: 1, color: GOLD, life: .35, size: q => (60 + 170 * eo(q)) * .5, alpha: q => .9 * (1 - q) });
const pulse = new ParticleSystem({ tex: 'pulse', add: 1, life: .5, size: 100, sheet: { cols: 4, rows: 3, w: 64, h: 256 / 3, frames: 12, rev: 0 } });
const spin  = new ParticleSystem({ tex: 'spin', life: .55, size: 115, rot: [-.4, .4], spin: 1.6, sheet: { cols: 4, rows: 2, w: 128, h: 128, frames: 8, rev: 1 } });
const rect  = new ParticleSystem({ tex: 'rect', add: 1, life: .55, size: 125 * RECT_EXTRA, sheet: { cols: 4, rows: 2, w: 128, h: 128, frames: 8, rev: 1 } });
const bits  = new ParticleSystem({ tex: 'rbit', add: 1, count: 12, life: [.45, .8], size: [8, 16], scale: q => 1 - .5 * q, travel: [60, 150], fall: 60, rot: [0, 6.28], spin: 4, alpha: q => 1 - q * q });
const stars = new ParticleSystem({ tex: 'star', count: 6, even: 1, life: [.6, .85], size: [17, 30], scale: q => 1.15 - .3 * q, travel: [70, 130], fall: 26, rot: [-.6, .6], spin: [-1.2, 1.2], alpha: q => 1 - Math.pow(q, 4), sheet: { cols: 4, rows: 4, w: 64, h: 64, frames: 16, rev: 1 } });
const trail = new ParticleSystem({ tex: 'trail', add: 1, life: .35, thick: 46, alpha: q => 1 - q });
const dstars = new ParticleSystem({ tex: 'star', life: [.45, .7], size: [13, 22], scale: q => 1.1 - .4 * q, travel: [10, 34], fall: 34, rot: [-.6, .6], spin: [-1.5, 1.5], alpha: q => 1 - Math.pow(q, 3), sheet: { cols: 4, rows: 4, w: 64, h: 64, frames: 16, rev: 1 } });
const systems = [glow, pulse, spin, rect, bits, stars, trail, dstars];

// ── 繪製迴圈:只在有粒子時才跑 ──
let running = false;
function frame(now) {
  ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  ctx.clearRect(0, 0, W, H);
  let alive = false;
  for (const s of systems) { s.render(now); if (s.a.length) alive = true; }
  if (alive) requestAnimationFrame(frame);
  else { running = false; ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.clearRect(0, 0, cv.width, cv.height); }
}
function kick() { if (!running) { running = true; requestAnimationFrame(frame); } }

function clickFx(x, y) {
  glow.burst(x, y); pulse.burst(x, y); spin.burst(x, y); rect.burst(x, y); bits.burst(x, y); stars.burst(x, y);
  kick();
}

// ── 輸入:按下 = 點擊特效 + 音效;按住移動 = 拖尾 + 金星 ──
let down = null, acc = 0;
document.addEventListener('pointerdown', e => {
  if (!e.isPrimary || (e.pointerType === 'mouse' && e.button !== 0)) return;
  down = { x: e.clientX, y: e.clientY }; acc = 0;
  clickFx(e.clientX, e.clientY);
  playClick();
}, { capture: true, passive: true });
document.addEventListener('pointermove', e => {
  if (!down || !e.isPrimary) return;
  const dx = e.clientX - down.x, dy = e.clientY - down.y, len = Math.hypot(dx, dy);
  if (len < 6) return;
  trail.spawn(e.clientX, e.clientY, { seg: { x: e.clientX, y: e.clientY, ang: Math.atan2(dy, dx), len } });
  acc += len;
  if (acc >= 14) { acc = 0; dstars.spawn(e.clientX, e.clientY); }
  down = { x: e.clientX, y: e.clientY };
  kick();
}, { capture: true, passive: true });
const up = () => { down = null; };
document.addEventListener('pointerup', up, true);
document.addEventListener('pointercancel', up, true);
window.addEventListener('blur', up);
})();
