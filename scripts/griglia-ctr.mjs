// Griglia a settori Tomb Raider dai dati CTR Regione Puglia (CC-BY 4.0) + costa OpenStreetMap (ODbL).
// Quote assolute sul livello del mare: 1 settore = 2 m, 1 click = 0,5 m.
// Uso: node scripts/griglia-ctr.mjs <cartella CTR estratta> [lato in settori] [lat] [lon]
import { readFileSync, writeFileSync, mkdirSync, readdirSync } from 'node:fs';
import { join } from 'node:path';

const [CARTELLA, LATO_ = '120', LAT_ = '40.6411', LON_ = '17.9468'] = process.argv.slice(2);
const LATO = +LATO_, LAT = +LAT_, LON = +LON_;
const M_SETTORE = 2, M_CLICK = 0.5, STANZA = 20, FONDO_MARE = -8;

// ---------- UTM 33N (WGS84) ----------
function utm(lat, lon) {
  const a = 6378137, f = 1 / 298.257223563, e2 = f * (2 - f), k0 = 0.9996, ep2 = e2 / (1 - e2);
  const phi = (lat * Math.PI) / 180, A = Math.cos(phi) * (((lon - 15) * Math.PI) / 180);
  const N = a / Math.sqrt(1 - e2 * Math.sin(phi) ** 2), T = Math.tan(phi) ** 2, C = ep2 * Math.cos(phi) ** 2;
  const e4 = e2 * e2, e6 = e4 * e2;
  const M = a * ((1 - e2 / 4 - (3 * e4) / 64 - (5 * e6) / 256) * phi - ((3 * e2) / 8 + (3 * e4) / 32 + (45 * e6) / 1024) * Math.sin(2 * phi)
    + ((15 * e4) / 256 + (45 * e6) / 1024) * Math.sin(4 * phi) - ((35 * e6) / 3072) * Math.sin(6 * phi));
  return [
    k0 * N * (A + ((1 - T + C) * A ** 3) / 6 + ((5 - 18 * T + T * T + 72 * C - 58 * ep2) * A ** 5) / 120) + 500000,
    k0 * (M + N * Math.tan(phi) * ((A * A) / 2 + ((5 - T + 9 * C + 4 * C * C) * A ** 4) / 24 + ((61 - 58 * T + T * T + 600 * C - 330 * ep2) * A ** 6) / 720)),
  ];
}

// ---------- lettura shapefile + dbf (senza dipendenze) ----------
function leggiDbf(p) {
  const b = readFileSync(p), n = b.readUInt32LE(4), hl = b.readUInt16LE(8), rl = b.readUInt16LE(10);
  const campi = [];
  for (let o = 32; b[o] !== 0x0d; o += 32) campi.push([b.toString('latin1', o, o + 11).replace(/\0.*$/, ''), b[o + 16]]);
  const out = [];
  for (let i = 0; i < n; i++) {
    let pos = hl + i * rl + 1; const r = {};
    for (const [nome, l] of campi) { r[nome] = b.toString('latin1', pos, pos + l).trim(); pos += l; }
    out.push(r);
  }
  return out;
}
function leggiShp(p) {
  const b = readFileSync(p), tipo = b.readInt32LE(32), rec = [];
  for (let o = 100; o < b.length;) {
    const lung = b.readInt32BE(o + 4) * 2, s = o + 8, t = b.readInt32LE(s);
    if (t === 11 || t === 1) rec.push({ x: b.readDoubleLE(s + 4), y: b.readDoubleLE(s + 12), z: t === 11 ? b.readDoubleLE(s + 20) : 0 });
    else if (t === 15 || t === 5) {
      const np = b.readInt32LE(s + 36), nv = b.readInt32LE(s + 40), parti = [];
      for (let i = 0; i < np; i++) parti.push(b.readInt32LE(s + 44 + i * 4));
      const pv = s + 44 + np * 4, pts = [];
      for (let i = 0; i < nv; i++) pts.push([b.readDoubleLE(pv + i * 16), b.readDoubleLE(pv + i * 16 + 8)]);
      let zs = [];
      if (t === 15) { const pz = pv + nv * 16 + 16; for (let i = 0; i < nv; i++) zs.push(b.readDoubleLE(pz + i * 8)); }
      const anelli = parti.map((st, i) => pts.slice(st, i + 1 < np ? parti[i + 1] : nv));
      const xs = pts.map((q) => q[0]), ys = pts.map((q) => q[1]);
      rec.push({ anelli, zMax: zs.length ? Math.max(...zs) : 0, minX: Math.min(...xs), maxX: Math.max(...xs), minY: Math.min(...ys), maxY: Math.max(...ys) });
    } else rec.push(null);
    o = s + lung;
  }
  return { tipo, rec };
}
function dentro(x, y, anelli) {
  let c = false;
  for (const p of anelli)
    for (let i = 0, j = p.length - 1; i < p.length; j = i++) {
      const [xi, yi] = p[i], [xj, yj] = p[j];
      if ((yi > y) !== (yj > y) && x < ((xj - xi) * (y - yi)) / (yj - yi) + xi) c = !c;
    }
  return c;
}

// ---------- area di lavoro ----------
const [cE, cN] = utm(LAT, LON);
const M_LAT = 110540, M_LON = 111320 * Math.cos((LAT * Math.PI) / 180);
const metà = (LATO * M_SETTORE) / 2;
const daLocale = (x, z) => utm(LAT - z / M_LAT, LON + x / M_LON); // x est, z sud (m dal centro)
const margine = metà * 1.5 + 30;

const poligoni = [], quotePiede = [], quoteGronda = [];
for (const dir of readdirSync(CARTELLA)) {
  const base = join(CARTELLA, dir, `CTR_${dir}`);
  let pol, attr, poi, attrPoi;
  try { pol = leggiShp(base + '_pol.shp'); attr = leggiDbf(base + '_pol.dbf'); poi = leggiShp(base + '_poi.shp'); attrPoi = leggiDbf(base + '_poi.dbf'); }
  catch { continue; }
  pol.rec.forEach((r, i) => {
    if (!r || r.maxX < cE - margine || r.minX > cE + margine || r.maxY < cN - margine || r.minY > cN + margine) return;
    poligoni.push({ ...r, descr: attr[i].DESCR });
  });
  poi.rec.forEach((r, i) => {
    if (!r || Math.abs(r.x - cE) > margine || Math.abs(r.y - cN) > margine) return;
    const d = attrPoi[i].DESCR;
    if (d === 'quota piede fabbricato' || d === 'quota al suolo') quotePiede.push(r);
    else if (d === 'quota gronda edificio') quoteGronda.push(r);
  });
}

// ---------- terreno: media pesata delle quote vicine ----------
function terreno(x, y) {
  let s = 0, w = 0;
  for (const q of quotePiede) {
    const d2 = (q.x - x) ** 2 + (q.y - y) ** 2;
    if (d2 > 60 * 60) continue;
    const pw = 1 / (d2 + 4) ** 1.5; s += q.z * pw; w += pw;
  }
  return w > 0 ? s / w : 1;
}

// ---------- edifici: quota del tetto ----------
const TIPI = {
  'edificio civile': 10, chiesa: 16, castello: 14, 'monumento rappresentabile': 18, capannone: 7,
  'edificio in costruzione': 6, 'edificio diroccato': 4, tettoia: 3, baracca: 3, 'Area portico': 4,
  'cappella cimitero': 3.5, 'scala chiusa': 3, pensilina: 3, 'tribuna campo sportivo': 5, trullo: 4,
};
const edifici = [], cortili = [];
for (const p of poligoni) {
  if (p.descr === 'atrio (cavedio)') { cortili.push(p); continue; }
  if (!(p.descr in TIPI)) continue;
  const gronde = quoteGronda.filter((q) => q.x >= p.minX && q.x <= p.maxX && q.y >= p.minY && q.y <= p.maxY && dentro(q.x, q.y, p.anelli)).map((q) => q.z);
  const cx = (p.minX + p.maxX) / 2, cy = (p.minY + p.maxY) / 2, piede = terreno(cx, cy);
  let tetto = gronde.length ? Math.max(...gronde) : (p.zMax > piede + 2 ? p.zMax : piede + TIPI[p.descr]);
  tetto = Math.min(Math.max(tetto, piede + 2.5), piede + 45);
  edifici.push({ ...p, tetto, piede, misurato: gronde.length > 0 });
}

// ---------- mare dalla costa OSM ----------
const osm = JSON.parse(readFileSync('public/data/brindisi.json', 'utf8'));
const oO = osm.origine;
const segmenti = [];
for (const l of osm.costa) for (let i = 0; i < l.length - 1; i++) segmenti.push([l[i], l[i + 1]]);
// centro griglia nel sistema locale OSM
const ox = (LON - oO.lon) * 111320 * Math.cos((oO.lat * Math.PI) / 180), oz = -(LAT - oO.lat) * 110540;
function inMare(x, z) {
  x += ox; z += oz;
  let best = Infinity, lato = 1;
  for (const [[ax, az], [bx, bz]] of segmenti) {
    const dx = bx - ax, dz = bz - az, t = Math.max(0, Math.min(1, ((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz || 1)));
    const d = Math.hypot(x - (ax + t * dx), z - (az + t * dz));
    if (d < best) (best = d), (lato = -dx * (z - az) + dz * (x - ax));
  }
  return segmenti.length > 0 && lato < 0;
}

// ---------- campionamento ----------
const click = (m) => Math.round(m / M_CLICK);
const angoli = []; // quota del terreno agli angoli dei settori, in click
for (let r = 0; r <= LATO; r++) {
  const riga = [];
  for (let c = 0; c <= LATO; c++) { const [E, N] = daLocale(-metà + c * M_SETTORE, -metà + r * M_SETTORE); riga.push(Math.max(click(terreno(E, N)), 1)); }
  angoli.push(riga);
}
const settori = []; const conta = { e: 0, s: 0, m: 0, misurati: 0 };
for (let r = 0; r < LATO; r++) {
  const riga = [];
  for (let c = 0; c < LATO; c++) {
    const x = -metà + (c + 0.5) * M_SETTORE, z = -metà + (r + 0.5) * M_SETTORE;
    const [E, N] = daLocale(x, z);
    let ed = null;
    for (const e of edifici) {
      if (E < e.minX || E > e.maxX || N < e.minY || N > e.maxY || !dentro(E, N, e.anelli)) continue;
      if (!ed || e.tetto > ed.tetto) ed = e;
    }
    if (ed && cortili.some((k) => E >= k.minX && E <= k.maxX && N >= k.minY && N <= k.maxY && dentro(E, N, k.anelli))) ed = null;
    if (ed) { riga.push({ t: 'e', k: click(ed.tetto), n: ed.descr }); conta.e++; if (ed.misurato) conta.misurati++; }
    else if (inMare(x, z)) { riga.push({ t: 'm', k: FONDO_MARE }); conta.m++; }
    else {
      const a = [angoli[r][c], angoli[r][c + 1], angoli[r + 1][c + 1], angoli[r + 1][c]];
      const piatto = Math.max(...a) - Math.min(...a) > 1;
      const k = Math.round(a.reduce((s, v) => s + v, 0) / 4);
      riga.push({ t: 's', k, a: piatto ? [k, k, k, k] : a }); conta.s++;
    }
  }
  settori.push(riga);
}

const lettere = 'ABCDEFGHIJKLMNOP', stanze = [];
for (let sr = 0; sr < Math.ceil(LATO / STANZA); sr++)
  for (let sc = 0; sc < Math.ceil(LATO / STANZA); sc++) {
    let max = 0;
    for (let r = sr * STANZA; r < Math.min((sr + 1) * STANZA, LATO); r++)
      for (let c = sc * STANZA; c < Math.min((sc + 1) * STANZA, LATO); c++) max = Math.max(max, settori[r][c].k);
    stanze.push({ nome: `${lettere[sr]}${sc + 1}`, riga: sr, colonna: sc, maxClick: max, soffittoClick: max + 12 });
  }

mkdirSync('public/griglia', { recursive: true });
writeFileSync('public/griglia/griglia.json', JSON.stringify({
  fonte: 'CTR Regione Puglia (CC-BY 4.0) + © OpenStreetMap contributors (ODbL)',
  centro: { lat: LAT, lon: LON }, lato: LATO, metriSettore: M_SETTORE, metriClick: M_CLICK, settoriPerStanza: STANZA,
  quoteAssolute: true, stanze, settori,
}));
const tutteK = settori.flat().filter((s) => s.t !== 'm').map((s) => s.k);
console.log(`Edifici CTR nell'area: ${edifici.length} (cortili ${cortili.length}); quote piede ${quotePiede.length}, gronda ${quoteGronda.length}.`);
console.log(`Settori: ${conta.e} edificio (${conta.misurati} con altezza misurata), ${conta.s} suolo, ${conta.m} mare. Quote da ${Math.min(...tutteK) * M_CLICK} a ${Math.max(...tutteK) * M_CLICK} m.`);
