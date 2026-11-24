import * as THREE from 'three';

const RAGGIO = 0.4;
const GRAVITA = 25;
const SALTO = 9;
const PASSO = 5;
const CORSA = 9;
const PRESA_MAX = 2.4;     // quanto in alto arriva l'arrampicata rispetto ai piedi
const DURATA_SCALATA = 0.45;

const SU = new THREE.Vector3(0, 1, 0);
const GIU = new THREE.Vector3(0, -1, 0);

export class Giocatore {
  constructor(scena, camera, elemento, solidi) {
    this.camera = camera;
    this.solidi = solidi;
    this.posizione = new THREE.Vector3();
    this.vy = 0;
    this.aTerra = false;
    this.yaw = 0;
    this.pitch = -0.25;
    this.tasti = new Set();
    this.scalata = null;
    this.ray = new THREE.Raycaster();
    this.ray.firstHitOnly = true;

    this.modello = creaModello();
    scena.add(this.modello);

    addEventListener('keydown', (e) => this.tasti.add(e.code));
    addEventListener('keyup', (e) => this.tasti.delete(e.code));
    addEventListener('mousemove', (e) => {
      if (document.pointerLockElement !== elemento) return;
      this.yaw -= e.movementX * 0.0025;
      this.pitch = THREE.MathUtils.clamp(this.pitch - e.movementY * 0.0025, -1.2, 0.5);
    });
  }

  colpo(origine, direzione, lontano) {
    this.ray.set(origine, direzione);
    this.ray.far = lontano;
    return this.ray.intersectObjects(this.solidi, false)[0];
  }

  aggiorna(dt) {
    if (this.scalata) this.continuaScalata(dt);
    else this.muovi(dt);

    if (this.posizione.y < -50) this.posizione.set(0, 40, 0), (this.vy = 0);

    this.modello.position.copy(this.posizione);
    this.aggiornaCamera();
  }

  muovi(dt) {
    const t = this.tasti;
    const avanti = (t.has('KeyW') ? 1 : 0) - (t.has('KeyS') ? 1 : 0);
    const lato = (t.has('KeyD') ? 1 : 0) - (t.has('KeyA') ? 1 : 0);
    const dir = new THREE.Vector3(
      -Math.sin(this.yaw) * avanti + Math.cos(this.yaw) * lato,
      0,
      -Math.cos(this.yaw) * avanti - Math.sin(this.yaw) * lato,
    );

    if (dir.lengthSq() > 0) {
      dir.normalize();
      this.modello.rotation.y = Math.atan2(dir.x, dir.z);
      const velocita = t.has('ShiftLeft') ? CORSA : PASSO;
      let passo = dir.clone().multiplyScalar(velocita * dt);

      for (const h of [0.45, 1.4]) {
        const lungo = passo.length();
        if (lungo === 0) break;
        const verso = passo.clone().normalize();
        const muro = this.colpo(this.posizione.clone().setY(this.posizione.y + h), verso, lungo + RAGGIO);
        if (!muro) continue;
        if (this.provaScalata(muro.point, verso)) return;
        const n = muro.face.normal.clone().setY(0).normalize();
        passo.addScaledVector(n, -passo.dot(n));
        const resto = muro.distance - RAGGIO;
        if (resto < 0) passo.addScaledVector(n, -resto);
      }
      this.posizione.add(passo);
    }

    if (this.aTerra && this.tasti.has('Space')) (this.vy = SALTO), (this.aTerra = false);

    this.vy -= GRAVITA * dt;
    const nuovaY = this.posizione.y + this.vy * dt;
    const pavimento = this.colpo(this.posizione.clone().setY(this.posizione.y + 1), GIU, 1 + Math.max(0, -this.vy * dt) + 0.05);
    if (pavimento && nuovaY <= pavimento.point.y) {
      this.posizione.y = pavimento.point.y;
      this.vy = 0;
      this.aTerra = true;
    } else {
      this.posizione.y = nuovaY;
      this.aTerra = false;
    }
  }

  // Se il bordo del muro è a portata di mano, ci si arrampica sopra
  provaScalata(puntoMuro, verso) {
    const sopra = puntoMuro.clone().addScaledVector(verso, 0.5);
    sopra.y = this.posizione.y + PRESA_MAX + 0.2;
    const bordo = this.colpo(sopra, GIU, PRESA_MAX + 0.2);
    if (!bordo || bordo.face.normal.y < 0.7) return false;
    const dislivello = bordo.point.y - this.posizione.y;
    if (dislivello < 0.5 || dislivello > PRESA_MAX) return false;
    // serve spazio libero sopra il bordo
    if (this.colpo(bordo.point.clone().setY(bordo.point.y + 0.05), SU, 1.8)) return false;
    this.scalata = { da: this.posizione.clone(), a: bordo.point.clone(), t: 0 };
    this.vy = 0;
    return true;
  }

  continuaScalata(dt) {
    const s = this.scalata;
    s.t += dt / DURATA_SCALATA;
    const k = Math.min(s.t, 1);
    // prima sale in verticale, poi avanza sul bordo
    const salita = Math.min(k / 0.6, 1);
    const avanza = Math.max((k - 0.6) / 0.4, 0);
    this.posizione.set(
      THREE.MathUtils.lerp(s.da.x, s.a.x, avanza),
      THREE.MathUtils.lerp(s.da.y, s.a.y, salita),
      THREE.MathUtils.lerp(s.da.z, s.a.z, avanza),
    );
    if (k >= 1) (this.scalata = null), (this.aTerra = true);
  }

  aggiornaCamera() {
    const bersaglio = this.posizione.clone().setY(this.posizione.y + 1.6);
    const indietro = new THREE.Vector3(
      Math.sin(this.yaw) * Math.cos(this.pitch),
      -Math.sin(this.pitch),
      Math.cos(this.yaw) * Math.cos(this.pitch),
    );
    let distanza = 6;
    const ostacolo = this.colpo(bersaglio, indietro, distanza);
    if (ostacolo) distanza = Math.max(ostacolo.distance - 0.3, 0.5);
    this.camera.position.copy(bersaglio).addScaledVector(indietro, distanza);
    this.camera.lookAt(bersaglio);
  }
}

function creaModello() {
  const g = new THREE.Group();
  const mat = (c) => new THREE.MeshLambertMaterial({ color: c, flatShading: true });
  const corpo = new THREE.Mesh(new THREE.CylinderGeometry(0.3, 0.38, 1.1, 6), mat(0x2f8f83));
  corpo.position.y = 0.95;
  const gambe = new THREE.Mesh(new THREE.CylinderGeometry(0.34, 0.26, 0.45, 6), mat(0x6b4f35));
  gambe.position.y = 0.22;
  const testa = new THREE.Mesh(new THREE.IcosahedronGeometry(0.25, 0), mat(0xe0b48c));
  testa.position.y = 1.72;
  const zaino = new THREE.Mesh(new THREE.BoxGeometry(0.4, 0.5, 0.2), mat(0x8a5a2b));
  zaino.position.set(0, 1.05, -0.32);
  for (const m of [corpo, gambe, testa, zaino]) (m.castShadow = true), g.add(m);
  return g;
}
