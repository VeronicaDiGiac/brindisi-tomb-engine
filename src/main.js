import * as THREE from 'three';
import { mergeGeometries } from 'three/examples/jsm/utils/BufferGeometryUtils.js';
import { computeBoundsTree, acceleratedRaycast } from 'three-mesh-bvh';
import { Giocatore } from './giocatore.js';

THREE.BufferGeometry.prototype.computeBoundsTree = computeBoundsTree;
THREE.Mesh.prototype.raycast = acceleratedRaycast;

// ---------- scena ----------
const renderer = new THREE.WebGLRenderer({ antialias: true });
renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
renderer.setSize(innerWidth, innerHeight);
renderer.shadowMap.enabled = true;
document.body.appendChild(renderer.domElement);

const scena = new THREE.Scene();
scena.background = new THREE.Color(0x9fc9e8);
scena.fog = new THREE.Fog(0x9fc9e8, 250, 1100);

const camera = new THREE.PerspectiveCamera(65, innerWidth / innerHeight, 0.1, 2000);

scena.add(new THREE.HemisphereLight(0xdfefff, 0x8a7a5a, 1.1));
const sole = new THREE.DirectionalLight(0xfff1d6, 2.2);
sole.position.set(-120, 200, 80);
sole.castShadow = true;
sole.shadow.mapSize.set(2048, 2048);
Object.assign(sole.shadow.camera, { left: -80, right: 80, top: 80, bottom: -80, far: 600 });
scena.add(sole, sole.target);

// Colori della pietra salentina, intonaci chiari e tufo
const TINTE = [0xefe6d2, 0xe8d9b5, 0xdcc79c, 0xf3eee4, 0xd9b98a, 0xe6d3c0, 0xcfc2a8];

// ---------- costruzione della città ----------
function costruisciEdifici(edifici) {
  const pezzi = [];
  const colore = new THREE.Color();
  for (const e of edifici) {
    const forma = new THREE.Shape(e.p.map(([x, z]) => new THREE.Vector2(x, -z)));
    const g = new THREE.ExtrudeGeometry(forma, { depth: e.h, bevelEnabled: false });
    g.rotateX(-Math.PI / 2);
    colore.setHex(TINTE[Math.floor(Math.random() * TINTE.length)]);
    const n = g.attributes.position.count;
    const c = new Float32Array(n * 3);
    for (let i = 0; i < n; i++) colore.toArray(c, i * 3);
    g.setAttribute('color', new THREE.BufferAttribute(c, 3));
    g.deleteAttribute('uv');
    pezzi.push(g);
  }
  const geo = mergeGeometries(pezzi);
  geo.computeBoundsTree();
  const mesh = new THREE.Mesh(geo, new THREE.MeshLambertMaterial({ vertexColors: true, flatShading: true }));
  mesh.castShadow = mesh.receiveShadow = true;
  return mesh;
}

function nastro(linee, y, larghezzaFissa) {
  const pos = [];
  for (const l of linee) {
    const punti = l.p ?? l;
    const w = (larghezzaFissa ?? l.w) / 2;
    for (let i = 0; i < punti.length - 1; i++) {
      const [x1, z1] = punti[i], [x2, z2] = punti[i + 1];
      const dx = x2 - x1, dz = z2 - z1, len = Math.hypot(dx, dz) || 1;
      const nx = (-dz / len) * w, nz = (dx / len) * w;
      pos.push(
        x1 + nx, y, z1 + nz, x2 + nx, y, z2 + nz, x2 - nx, y, z2 - nz,
        x1 + nx, y, z1 + nz, x2 - nx, y, z2 - nz, x1 - nx, y, z1 - nz,
      );
    }
  }
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
  g.computeVertexNormals();
  return g;
}

function costruisciParchi(parchi) {
  const pezzi = parchi.map((p) => {
    const g = new THREE.ShapeGeometry(new THREE.Shape(p.map(([x, z]) => new THREE.Vector2(x, -z))));
    g.rotateX(-Math.PI / 2);
    g.translate(0, 0.03, 0);
    return g;
  });
  return pezzi.length ? mergeGeometries(pezzi) : new THREE.BufferGeometry();
}

const risposta = await fetch('/data/brindisi.json');
if (!risposta.ok) {
  document.getElementById('avvio').textContent = 'Dati mancanti: lancia prima «npm run dati»';
  throw new Error('brindisi.json mancante');
}
const dati = await risposta.json();

const suolo = new THREE.Mesh(
  new THREE.PlaneGeometry(4000, 4000).rotateX(-Math.PI / 2),
  new THREE.MeshLambertMaterial({ color: 0xc9b98f }),
);
suolo.receiveShadow = true;

const edifici = costruisciEdifici(dati.edifici);
const strade = new THREE.Mesh(nastro(dati.strade, 0.05), new THREE.MeshLambertMaterial({ color: 0x8d8678 }));
strade.receiveShadow = true;
const parchi = new THREE.Mesh(costruisciParchi(dati.parchi), new THREE.MeshLambertMaterial({ color: 0x7fa65a }));
const costa = new THREE.Mesh(nastro(dati.costa, 0.08, 6), new THREE.MeshLambertMaterial({ color: 0x3f86b8 }));
scena.add(suolo, strade, parchi, costa, edifici);

// ---------- giocatore ----------
const ORIGINE = dati.origine;
const verso = (lat, lon) => [
  (lon - ORIGINE.lon) * 111320 * Math.cos((ORIGINE.lat * Math.PI) / 180),
  -(lat - ORIGINE.lat) * 110540,
];
// Partenza: scalinata delle Colonne Romane
const [sx, sz] = verso(40.6408, 17.9465);
const giocatore = new Giocatore(scena, camera, renderer.domElement, [edifici, suolo]);
giocatore.posizione.set(sx, 30, sz);

const avvio = document.getElementById('avvio');
avvio.textContent = 'Clicca per giocare';
avvio.onclick = () => renderer.domElement.requestPointerLock();
document.addEventListener('pointerlockchange', () => {
  avvio.style.display = document.pointerLockElement ? 'none' : 'grid';
  avvio.textContent = 'Clicca per riprendere';
});

addEventListener('resize', () => {
  camera.aspect = innerWidth / innerHeight;
  camera.updateProjectionMatrix();
  renderer.setSize(innerWidth, innerHeight);
});

const orologio = new THREE.Clock();
renderer.setAnimationLoop(() => {
  const dt = Math.min(orologio.getDelta(), 0.05);
  giocatore.aggiorna(dt);
  sole.position.copy(giocatore.posizione).add(new THREE.Vector3(-120, 200, 80));
  sole.target.position.copy(giocatore.posizione);
  renderer.render(scena, camera);
});
