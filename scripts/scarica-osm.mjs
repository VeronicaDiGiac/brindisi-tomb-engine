// Scarica da OpenStreetMap il centro di Brindisi e lo converte in metri locali.
// Uso: npm run dati
import { writeFileSync } from 'node:fs';

// Riquadro: centro storico, lungomare e seno di ponente (sud, ovest, nord, est)
const BBOX = [40.6310, 17.9300, 40.6450, 17.9520];
const ORIGINE = { lat: 40.6385, lon: 17.9420 };

const query = `
[out:json][timeout:120];
(
  way["building"](${BBOX.join(',')});
  way["highway"](${BBOX.join(',')});
  way["natural"="coastline"](${BBOX.join(',')});
  way["leisure"~"park|garden"](${BBOX.join(',')});
);
out geom;`;

const M_LAT = 110540;
const M_LON = 111320 * Math.cos((ORIGINE.lat * Math.PI) / 180);
const inMetri = ({ lat, lon }) => [
  +((lon - ORIGINE.lon) * M_LON).toFixed(2),
  +(-(lat - ORIGINE.lat) * M_LAT).toFixed(2),
];

const LARGHEZZE = {
  primary: 9, secondary: 8, tertiary: 7, residential: 6, unclassified: 6,
  living_street: 5, pedestrian: 6, service: 4, footway: 2.5, path: 2, steps: 2.5,
};

function altezza(tag) {
  const h = parseFloat(tag.height);
  if (!isNaN(h)) return h;
  const piani = parseFloat(tag['building:levels']);
  if (!isNaN(piani)) return piani * 3.2;
  if (tag.building === 'cathedral' || tag.building === 'church') return 16;
  if (['garage', 'shed', 'kiosk', 'roof'].includes(tag.building)) return 3;
  return 6 + Math.random() * 7; // case del centro: 2-4 piani
}

console.log('Scarico i dati da Overpass…');
const risposta = await fetch('https://overpass-api.de/api/interpreter', {
  method: 'POST',
  headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'User-Agent': 'brindisi-poly/0.1' },
  body: 'data=' + encodeURIComponent(query),
});
if (!risposta.ok) throw new Error(`Overpass ha risposto ${risposta.status}`);
const { elements } = await risposta.json();

const dati = { origine: ORIGINE, edifici: [], strade: [], costa: [], parchi: [] };
for (const el of elements) {
  if (el.type !== 'way' || !el.geometry) continue;
  const punti = el.geometry.map(inMetri);
  const t = el.tags || {};
  if (t.building) {
    if (punti.length < 4) continue;
    dati.edifici.push({ h: +altezza(t).toFixed(1), p: punti.slice(0, -1), nome: t.name });
  } else if (t.highway && LARGHEZZE[t.highway]) {
    dati.strade.push({ w: LARGHEZZE[t.highway], p: punti });
  } else if (t.natural === 'coastline') {
    dati.costa.push(punti);
  } else if (t.leisure) {
    dati.parchi.push(punti.slice(0, -1));
  }
}

writeFileSync('public/data/brindisi.json', JSON.stringify(dati));
console.log(`Fatto: ${dati.edifici.length} edifici, ${dati.strade.length} strade, ${dati.costa.length} tratti di costa, ${dati.parchi.length} parchi.`);
