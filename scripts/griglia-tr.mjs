// Converte un'area di Brindisi nella griglia a settori dei motori Tomb Raider.
// 1 settore = 1024 unità, 1 click = 256 unità. Scala scelta: 512 unità = 1 m
// (un settore = 2 m, un click = 0,5 m; Lara alta ~3,5 click).
// Uso: npm run griglia                 (80×80 settori attorno alle Colonne Romane)
//      npm run griglia -- 60 40.6408 17.9465
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import * as THREE from 'three';
import { mergeGeometries } from 'three/examples/jsm/utils/BufferGeometryUtils.js';
import { OBJExporter } from 'three/examples/jsm/exporters/OBJExporter.js';

const [LATO = 80, LAT = 40.6408, LON = 17.9465] = process.argv.slice(2).map(Number);
const M_SETTORE = 2;          // metri per settore
const UNITA_M = 512;          // unità TR per metro
const M_CLICK = 0.5;          // metri per click
const STANZA = 20;            // settori per lato di ogni stanza (prudente per i limiti di Tomb Editor)
const FONDO_MARE = -4;        // click sotto il livello del suolo

const dati = JSON.parse(readFileSync('public/data/brindisi.json', 'utf8'));
const o = dati.origine;
const cx = (LON - o.lon) * 111320 * Math.cos((o.lat * Math.PI) / 180);
const cz = -(LAT - o.lat) * 110540;
const x0 = cx - (LATO * M_SETTORE) / 2;
const z0 = cz - (LATO * M_SETTORE) / 2;

// ---- edifici con riquadro per filtrare in fretta ----
const edifici = dati.edifici.map((e) => {
  const xs = e.p.map((p) => p[0]), zs = e.p.map((p) => p[1]);
  return { ...e, minX: Math.min(...xs), maxX: Math.max(...xs), minZ: Math.min(...zs), maxZ: Math.max(...zs) };
}).filter((e) => e.maxX > x0 && e.minX < x0 + LATO * M_SETTORE && e.maxZ > z0 && e.minZ < z0 + LATO * M_SETTORE);

function dentro(x, z, p) {
  let c = false;
  for (let i = 0, j = p.length - 1; i < p.length; j = i++) {
    const [xi, zi] = p[i], [xj, zj] = p[j];
    if ((zi > z) !== (zj > z) && x < ((xj - xi) * (z - zi)) / (zj - zi) + xi) c = !c;
  }
  return c;
}

// ---- mare: in OSM la terra sta a sinistra della linea di costa ----
const segmenti = [];
for (const linea of dati.costa) for (let i = 0; i < linea.length - 1; i++) segmenti.push([linea[i], linea[i + 1]]);
function inMare(x, z) {
  let migliore = Infinity, lato = 1;
  for (const [[ax, az], [bx, bz]] of segmenti) {
    const dx = bx - ax, dz = bz - az;
    const t = Math.max(0, Math.min(1, ((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz || 1)));
    const d = Math.hypot(x - (ax + t * dx), z - (az + t * dz));
    if (d < migliore) (migliore = d), (lato = -dx * (z - az) + dz * (x - ax));
  }
  return segmenti.length > 0 && lato < 0;
}

// ---- campionamento: un valore per settore ----
const settori = [];
let conteggio = { mare: 0, edificio: 0, strada: 0 };
for (let r = 0; r < LATO; r++) {
  const riga = [];
  for (let c = 0; c < LATO; c++) {
    const x = x0 + (c + 0.5) * M_SETTORE, z = z0 + (r + 0.5) * M_SETTORE;
    let h = 0, nome;
    for (const e of edifici) {
      if (x < e.minX || x > e.maxX || z < e.minZ || z > e.maxZ) continue;
      if (dentro(x, z, e.p) && e.h > h) (h = e.h), (nome = e.nome);
    }
    if (h > 0) {
      riga.push({ t: 'e', k: Math.round(h / M_CLICK), n: nome });
      conteggio.edificio++;
    } else if (inMare(x, z)) {
      riga.push({ t: 'm', k: FONDO_MARE });
      conteggio.mare++;
    } else {
      riga.push({ t: 's', k: 0 });
      conteggio.strada++;
    }
  }
  settori.push(riga);
}

// ---- stanze ----
const stanze = [];
const lettere = 'ABCDEFGHIJKLMNOP';
for (let sr = 0; sr < Math.ceil(LATO / STANZA); sr++)
  for (let sc = 0; sc < Math.ceil(LATO / STANZA); sc++) {
    const nome = `${lettere[sr]}${sc + 1}`;
    let max = 0, mare = 0;
    for (let r = sr * STANZA; r < Math.min((sr + 1) * STANZA, LATO); r++)
      for (let c = sc * STANZA; c < Math.min((sc + 1) * STANZA, LATO); c++) {
        max = Math.max(max, settori[r][c].k);
        if (settori[r][c].t === 'm') mare++;
      }
    stanze.push({ nome, riga: sr, colonna: sc, maxClick: max, soffittoClick: max + 8, settoriMare: mare });
  }

mkdirSync('public/griglia', { recursive: true });
writeFileSync('public/griglia/griglia.json', JSON.stringify({
  centro: { lat: LAT, lon: LON }, lato: LATO, metriSettore: M_SETTORE, metriClick: M_CLICK,
  settoriPerStanza: STANZA, stanze, settori, conteggio,
}));

// ---- OBJ allineato alla griglia, in unità TR (angolo nord-ovest = 0,0) ----
const pezzi = [];
for (const e of edifici) {
  const forma = new THREE.Shape(e.p.map(([x, z]) => new THREE.Vector2(x - x0, -(z - z0))));
  const g = new THREE.ExtrudeGeometry(forma, { depth: e.h, bevelEnabled: false });
  g.rotateX(-Math.PI / 2);
  pezzi.push(g);
}
const geo = mergeGeometries(pezzi);
geo.scale(UNITA_M, UNITA_M, UNITA_M);
writeFileSync(`public/griglia/brindisi_griglia_${LATO}.obj`, new OBJExporter().parse(new THREE.Mesh(geo)));

console.log(`Griglia ${LATO}×${LATO} settori (${LATO * M_SETTORE} m), ${stanze.length} stanze da ${STANZA}×${STANZA}.`);
console.log(`Settori: ${conteggio.edificio} edificio, ${conteggio.strada} suolo, ${conteggio.mare} mare. Edifici: ${edifici.length}.`);
