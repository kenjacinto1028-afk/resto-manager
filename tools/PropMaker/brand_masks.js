// The game's brand masks (6.10), with exactly the geometry of logo.js:  node brand_masks.js [node_modules folder]
// Needs `npm i @phosphor-icons/core @fontsource/fredoka` (not committed) and Playwright's Chromium.
// Writes Assets/_Game/Resources/UI/Brand/:
//   shape_<id>.bytes, ring_<id>.bytes (512), pic_<id>.bytes (256): greyscale PNG files, grey = how much is covered
//   glyphs.bytes: a Fredoka SemiBold atlas as a distance field (sharp at any size); glyph_table.json: where each letter is
//   outlines.json: each shape as a closed polygon in the logo's 200 x 200 space, for the 3D badge
// PNG files are saved as .bytes so Unity hands them over untouched (a TextAsset); BrandArt reads them with Texture2D.LoadImage.
const fs = require('fs'), path = require('path'), zlib = require('zlib');
const { SH } = require('./logo.js');
const modules = process.argv[2] || path.join(__dirname, 'node_modules');
const repo = path.join(__dirname, '..', '..'), out = path.join(repo, 'Assets/_Game/Resources/UI/Brand');
const catalog = fs.readFileSync(path.join(repo, 'Assets/_Game/Scripts/Core/Brand/BrandCatalog.cs'), 'utf8');
const pictures = [...catalog.matchAll(/new BrandGroup\("\w+", ([^)]*)\)/g)].flatMap(m => [...m[1].matchAll(/"([^"]+)"/g)].map(q => q[1]));
if (pictures.length !== 40) throw new Error('expected 40 pictures, got ' + pictures.length);
const ttf = fs.readFileSync(path.join(repo, 'Assets/_Game/Resources/UI/Fonts/Fredoka-SemiBold.ttf'));
const EM = 72, SPREAD = 8, HI = 4, ATLAS = 1024;

// ---- a small greyscale PNG writer
const CRC = Array.from({ length: 256 }, (_, n) => { for (let k = 0; k < 8; k++) n = n & 1 ? 0xEDB88320 ^ (n >>> 1) : n >>> 1; return n >>> 0; });
const crc = b => { let c = 0xFFFFFFFF; for (const v of b) c = CRC[(c ^ v) & 255] ^ (c >>> 8); return (c ^ 0xFFFFFFFF) >>> 0; };
const chunk = (type, data) => { const b = Buffer.alloc(data.length + 12); b.writeUInt32BE(data.length, 0); b.write(type, 4); data.copy(b, 8); b.writeUInt32BE(crc(b.subarray(4, data.length + 8)), data.length + 8); return b; };
function png(grey, w, h) {
  const raw = Buffer.alloc((w + 1) * h), row = Buffer.alloc(w);
  for (let y = 0; y < h; y++) {
    let best = Infinity;
    for (let f = 0; f < 5; f++) {
      let sum = 0;
      for (let x = 0; x < w; x++) {
        const a = x ? grey[y * w + x - 1] : 0, b = y ? grey[(y - 1) * w + x] : 0, c = x && y ? grey[(y - 1) * w + x - 1] : 0;
        const p = a + b - c, pa = Math.abs(p - a), pb = Math.abs(p - b), pc = Math.abs(p - c);
        const pred = [0, a, b, (a + b) >> 1, pa <= pb && pa <= pc ? a : pb <= pc ? b : c][f];
        row[x] = (grey[y * w + x] - pred) & 255; sum += row[x] < 128 ? row[x] : 256 - row[x];
      }
      if (sum < best) { best = sum; raw[y * (w + 1)] = f; row.copy(raw, y * (w + 1) + 1); }
    }
  }
  const head = Buffer.alloc(13); head.writeUInt32BE(w, 0); head.writeUInt32BE(h, 4); head[8] = 8;   // 8 bit, greyscale
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}

// ---- which characters the font really has (the cmap table, format 4)
function fontHas() {
  const has = new Set(), tables = ttf.readUInt16BE(4);
  for (let i = 0; i < tables; i++) {
    if (ttf.toString('ascii', 12 + i * 16, 16 + i * 16) !== 'cmap') continue;
    const cmap = ttf.readUInt32BE(20 + i * 16);
    for (let j = 0; j < ttf.readUInt16BE(cmap + 2); j++) {
      const t = cmap + ttf.readUInt32BE(cmap + 8 + j * 8);
      if (ttf.readUInt16BE(t) !== 4) continue;
      const n = ttf.readUInt16BE(t + 6) / 2;
      for (let s = 0; s < n; s++) {
        const end = ttf.readUInt16BE(t + 14 + s * 2), start = ttf.readUInt16BE(t + 16 + n * 2 + s * 2);
        const delta = ttf.readUInt16BE(t + 16 + n * 4 + s * 2), at = t + 16 + n * 6 + s * 2, off = ttf.readUInt16BE(at);
        for (let c = start; c <= end && c < 0xFFFF; c++) {
          const g = off === 0 ? (c + delta) & 0xFFFF : ttf.readUInt16BE(at + off + (c - start) * 2);
          if (g !== 0) has.add(c);
        }
      }
    }
  }
  return has;
}

// the same rule as BrandCatalog.NameChar, plus what the menu board and prices need
const wanted = [];
for (let c = 32; c <= 0x17F; c++) {
  const s = String.fromCharCode(c);
  if (/[A-Za-z0-9 &'\-.!$,:()\/]/.test(s) || c >= 0xC0 && c !== 0xD7 && c !== 0xF7) wanted.push(s);
}
const has = fontHas(), BASE = { 'Ø': 'O', 'ø': 'o', 'Đ': 'D', 'đ': 'd', 'Ł': 'L', 'ł': 'l', 'Ħ': 'H', 'ħ': 'h', 'Ŧ': 'T', 'ŧ': 't', 'ß': 's', 'Æ': 'A', 'æ': 'a', 'Œ': 'O', 'œ': 'o', 'Þ': 'P', 'þ': 'p', 'Ð': 'D', 'ð': 'd', 'ı': 'i', 'ſ': 's', 'ĸ': 'k', 'Ŋ': 'N', 'ŋ': 'n' };
const base = c => BASE[c] || (/[A-Za-z]/.test(c.normalize('NFD')[0]) ? c.normalize('NFD')[0] : 'n');

// ---- the outlines as polygons (M L H V C S Q A Z, absolute, as logo.js writes them)
function outline(d) {
  const t = d.match(/[A-Za-z]|-?\d*\.?\d+/g), pts = [];
  let i = 0, cmd = '', x = 0, y = 0, cx = 0, cy = 0;
  const num = () => +t[i++];
  const add = (px, py) => pts.push([+px.toFixed(2), +py.toFixed(2)]);
  const curve = (f, n) => { for (let k = 1; k <= n; k++) { const p = f(k / n); add(p[0], p[1]); } };
  while (i < t.length) {
    if (/[A-Za-z]/.test(t[i])) cmd = t[i++];
    const x0 = x, y0 = y;
    if (cmd === 'M' || cmd === 'L') { x = num(); y = num(); add(x, y); }
    else if (cmd === 'H') { x = num(); add(x, y); }
    else if (cmd === 'V') { y = num(); add(x, y); }
    else if (cmd === 'C' || cmd === 'S') {
      const x1 = cmd === 'C' ? num() : 2 * x0 - cx, y1 = cmd === 'C' ? num() : 2 * y0 - cy, x2 = num(), y2 = num(); x = num(); y = num(); cx = x2; cy = y2;
      curve(u => { const v = 1 - u; return [v * v * v * x0 + 3 * v * v * u * x1 + 3 * v * u * u * x2 + u * u * u * x, v * v * v * y0 + 3 * v * v * u * y1 + 3 * v * u * u * y2 + u * u * u * y]; }, 20);
    } else if (cmd === 'Q') {
      const x1 = num(), y1 = num(); x = num(); y = num();
      curve(u => { const v = 1 - u; return [v * v * x0 + 2 * v * u * x1 + u * u * x, v * v * y0 + 2 * v * u * y1 + u * u * y]; }, 8);
    } else if (cmd === 'A') {   // circular arcs only: find the centre (SVG's end point to centre form)
      let r = num(); num(); num(); const large = num(), sweep = num(); x = num(); y = num();
      const hx = (x0 - x) / 2, hy = (y0 - y) / 2, q = hx * hx + hy * hy; r = Math.max(r, Math.sqrt(q));
      const k = (large === sweep ? -1 : 1) * Math.sqrt(Math.max(0, r * r - q) / q), mx = k * hy + (x0 + x) / 2, my = -k * hx + (y0 + y) / 2;
      const a0 = Math.atan2(y0 - my, x0 - mx); let da = Math.atan2(y - my, x - mx) - a0;
      if (sweep && da < 0) da += 2 * Math.PI; if (!sweep && da > 0) da -= 2 * Math.PI;
      curve(u => [mx + r * Math.cos(a0 + da * u), my + r * Math.sin(a0 + da * u)], Math.max(6, Math.ceil(Math.abs(da) * 12)));
    } else if (cmd === 'Z') { cmd = ''; }
    else throw new Error('path command ' + cmd);
  }
  return pts.filter((p, k) => { const q = pts[(k + pts.length - 1) % pts.length]; return Math.hypot(p[0] - q[0], p[1] - q[1]) > 0.3; });
}

(async () => {
  const { chromium } = require('playwright');
  const browser = await chromium.launch(), page = await browser.newPage();
  await page.setContent('<meta charset=utf8>');
  await page.evaluate(async url => { const f = new FontFace('F', url, { weight: '600' }); document.fonts.add(await f.load()); }, 'url(data:font/ttf;base64,' + ttf.toString('base64') + ')');
  await page.evaluate(() => {
    window.cv = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c.getContext('2d', { willReadFrequently: true }); };
    window.alpha = g => { const d = g.getImageData(0, 0, g.canvas.width, g.canvas.height).data, a = new Uint8Array(d.length / 4); for (let i = 0; i < a.length; i++) a[i] = d[i * 4 + 3]; let s = ''; for (let i = 0; i < a.length; i += 8192) s += String.fromCharCode.apply(null, a.subarray(i, i + 8192)); return btoa(s); };
  });
  fs.mkdirSync(out, { recursive: true });
  const save = (name, b64, w, h) => fs.writeFileSync(path.join(out, name + '.bytes'), png(Buffer.from(b64, 'base64'), w, h));

  const outlines = {};
  for (const [name, d] of Object.entries(SH)) {
    const id = name.toLowerCase();
    for (const ring of [false, true]) {
      const a = await page.evaluate(([d, ring]) => {
        const g = cv(512, 512); g.scale(2.56, 2.56); g.fillStyle = g.strokeStyle = '#fff';
        if (ring) { g.translate(100, 100); g.scale(.86, .86); g.translate(-100, -100); g.lineWidth = 7; g.miterLimit = 4; g.stroke(new Path2D(d)); } else g.fill(new Path2D(d));
        return alpha(g);
      }, [d, ring]);
      save((ring ? 'ring_' : 'shape_') + id, a, 512, 512);
    }
    outlines[id] = outline(d).flat();
  }
  fs.writeFileSync(path.join(out, 'outlines.json'), JSON.stringify(outlines));

  for (const id of pictures) {
    const svg = fs.readFileSync(path.join(modules, '@phosphor-icons/core/assets/fill', id + '-fill.svg'), 'utf8').replace('<svg ', '<svg width="256" height="256" ').replace('fill="currentColor"', 'fill="#fff"');
    const a = await page.evaluate(async url => { const im = new Image(); im.src = url; await im.decode(); const g = cv(256, 256); g.drawImage(im, 0, 0, 256, 256); return alpha(g); }, 'data:image/svg+xml;base64,' + Buffer.from(svg).toString('base64'));
    save('pic_' + id, a, 256, 256);
  }

  // ---- letters: drawn 4 times too big, turned into a distance field, shrunk
  const drawn = wanted.filter(c => has.has(c.charCodeAt(0)));
  const glyphs = [];
  for (const c of drawn) {
    glyphs.push(await page.evaluate(([c, EM, SPREAD, HI]) => {
      const m0 = cv(8, 8); m0.font = `600 ${EM * HI}px F`; const m = m0.measureText(c);
      const adv = +(m.width / HI).toFixed(2);
      if (c === ' ') return { c, adv, w: 0, h: 0, bx: 0, by: 0 };
      const bx = Math.floor(-m.actualBoundingBoxLeft / HI) - SPREAD, by = Math.floor(-m.actualBoundingBoxAscent / HI) - SPREAD;
      const w = Math.ceil(m.actualBoundingBoxRight / HI) + SPREAD - bx, h = Math.ceil(m.actualBoundingBoxDescent / HI) + SPREAD - by;
      const W = w * HI, H = h * HI, g = cv(W, H); g.font = m0.font; g.fillStyle = '#fff'; g.fillText(c, -bx * HI, -by * HI);
      const d = g.getImageData(0, 0, W, H).data;
      // Felzenszwalb's exact distance transform
      const line = (f, n, res, v, z) => { let k = 0; v[0] = 0; z[0] = -1e20; z[1] = 1e20; for (let q = 1; q < n; q++) { let s = ((f[q] + q * q) - (f[v[k]] + v[k] * v[k])) / (2 * q - 2 * v[k]); while (s <= z[k]) { k--; s = ((f[q] + q * q) - (f[v[k]] + v[k] * v[k])) / (2 * q - 2 * v[k]); } k++; v[k] = q; z[k] = s; z[k + 1] = 1e20; } k = 0; for (let q = 0; q < n; q++) { while (z[k + 1] < q) k++; res[q] = (q - v[k]) * (q - v[k]) + f[v[k]]; } };
      const edt = inside => {
        const a = new Float64Array(W * H), n = Math.max(W, H), f = new Float64Array(n), r = new Float64Array(n), v = new Int32Array(n), z = new Float64Array(n + 1);
        for (let i = 0; i < W * H; i++) a[i] = (d[i * 4 + 3] >= 128) === inside ? 0 : 1e12;
        for (let x = 0; x < W; x++) { for (let y = 0; y < H; y++) f[y] = a[y * W + x]; line(f, H, r, v, z); for (let y = 0; y < H; y++) a[y * W + x] = r[y]; }
        for (let y = 0; y < H; y++) { for (let x = 0; x < W; x++) f[x] = a[y * W + x]; line(f, W, r, v, z); for (let x = 0; x < W; x++) a[y * W + x] = r[x]; }
        return a;
      };
      const to = edt(true), from = edt(false), px = [];
      const signed = (x, y) => { const i = y * W + x; return d[i * 4 + 3] >= 128 ? Math.sqrt(from[i]) - .5 : .5 - Math.sqrt(to[i]); };
      for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
        const X = x * HI + HI / 2, Y = y * HI + HI / 2, s = (signed(X - 1, Y - 1) + signed(X, Y - 1) + signed(X - 1, Y) + signed(X, Y)) / 4 / HI;
        px.push(Math.max(0, Math.min(255, Math.round((.5 + s / (2 * SPREAD)) * 255))));
      }
      return { c, adv, w, h, bx, by, px };
    }, [c, EM, SPREAD, HI]));
  }

  // shelf packing, tallest first
  let x = 0, y = 0, row = 0;
  for (const g of [...glyphs].filter(g => g.w).sort((a, b) => b.h - a.h)) {
    if (x + g.w > ATLAS) { x = 0; y += row + 1; row = 0; }
    g.x = x; g.y = y; x += g.w + 1; row = Math.max(row, g.h);
  }
  const height = y + row, atlas = Buffer.alloc(ATLAS * height);
  const table = {};
  for (const g of glyphs) {
    for (let j = 0; j < g.h; j++) for (let i = 0; i < g.w; i++) atlas[(g.y + j) * ATLAS + g.x + i] = g.px[j * g.w + i];
    table[g.c] = [g.x || 0, g.y || 0, g.w, g.h, g.bx, g.by, g.adv];   // x, y (from the top), width, height, left and top from the pen on the base line, advance
  }
  const missing = wanted.filter(c => !has.has(c.charCodeAt(0)));
  for (const c of missing) table[c] = table[base(c)];
  fs.writeFileSync(path.join(out, 'glyphs.bytes'), png(atlas, ATLAS, height));

  const kern = await page.evaluate(([chars, EM, HI]) => {
    const g = cv(8, 8); g.font = `600 ${EM * HI}px F`; const one = {}, k = {};
    for (const c of chars) one[c] = g.measureText(c).width;
    for (const a of chars) for (const b of chars) { const d = (g.measureText(a + b).width - one[a] - one[b]) / HI; if (Math.abs(d) >= .5) k[a + b] = +d.toFixed(2); }
    return k;
  }, [drawn.filter(c => /[A-Za-z0-9&'.\-]/.test(c)), EM, HI]);
  const cap = -(table['H'][5] + SPREAD);
  fs.writeFileSync(path.join(out, 'glyph_table.json'), JSON.stringify({ em: EM, spread: SPREAD, cap, glyphs: table, kern }));
  fs.copyFileSync(path.join(modules, '@phosphor-icons/core/LICENSE'), path.join(out, 'Phosphor-LICENSE.txt'));
  await browser.close();
  const size = fs.readdirSync(out).reduce((s, f) => s + fs.statSync(path.join(out, f)).size, 0);
  console.log(`atlas ${ATLAS} x ${height}, ${Object.keys(table).length} characters (${missing.length} mapped to a base letter: ${missing.join('')}), ${Object.keys(kern).length} kern pairs, folder ${(size / 1e6).toFixed(2)} MB`);
})();
