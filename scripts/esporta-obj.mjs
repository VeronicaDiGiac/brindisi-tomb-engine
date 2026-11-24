// Esporta in OBJ gli edifici entro un raggio da un punto, da importare in Tomb Editor
// (Level settings → Imported geometry). Unità: metri.
// Uso: npm run obj            (default: 120 m dalle Colonne Romane)
//      npm run obj -- 200 40.6408 17.9465
import { readFileSync, writeFileSync } from 'node:fs';
import * as THREE from 'three';
import { mergeGeometries } from 'three/examples/jsm/utils/BufferGeometryUtils.js';
import { OBJExporter } from 'three/examples/jsm/exporters/OBJExporter.js';

const [raggio = 120, lat = 40.6408, lon = 17.9465] = process.argv.slice(2).map(Number);
const dati = JSON.parse(readFileSync('public/data/brindisi.json', 'utf8'));
const o = dati.origine;
const cx = (lon - o.lon) * 111320 * Math.cos((o.lat * Math.PI) / 180);
const cz = -(lat - o.lat) * 110540;

const pezzi = [];
for (const e of dati.edifici) {
  const vicino = e.p.some(([x, z]) => Math.hypot(x - cx, z - cz) < raggio);
  if (!vicino) continue;
  // ricentra sul punto scelto, così in Tomb Editor la geometria parte da (0,0)
  const forma = new THREE.Shape(e.p.map(([x, z]) => new THREE.Vector2(x - cx, -(z - cz))));
  const g = new THREE.ExtrudeGeometry(forma, { depth: e.h, bevelEnabled: false });
  g.rotateX(-Math.PI / 2);
  pezzi.push(g);
}
// suolo quadrato sotto gli edifici
pezzi.push(new THREE.PlaneGeometry(raggio * 2, raggio * 2).rotateX(-Math.PI / 2).toNonIndexed());

const mesh = new THREE.Mesh(mergeGeometries(pezzi));
const nome = `brindisi_${raggio}m.obj`;
writeFileSync(nome, new OBJExporter().parse(mesh));
console.log(`Scritto ${nome}: ${pezzi.length - 1} edifici entro ${raggio} m.`);
