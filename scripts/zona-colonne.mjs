// Zona progettata a mano: lungomare, scalinata e piazza delle Colonne (ispirata a Brindisi, non in scala catastale).
// Griglia: riga 0 = nord (mare), colonna 0 = ovest. Scala di gioco: 1 settore = 2,35 m, 1 click = 0,59 m (Lara = 1,75 m).
// Tipi: s strada/piazza, r gradino, w muro/pietra (balaustre, basamenti, banchina), e edificio (v = variante facciata), m mare.
import { writeFileSync, mkdirSync } from 'node:fs';

const LATO = 60;
const G = Array.from({ length: LATO }, () => Array.from({ length: LATO }, () => ({ t: 'm', k: -8 })));
const set = (r0, r1, c0, c1, cella) => {
  for (let r = r0; r <= r1; r++) for (let c = c0; c <= c1; c++) G[r][c] = { ...cella };
};

const LUNGOMARE = 2;   // 1 m sul mare
const PIAZZA = 16;     // 8 m sul mare

// --- isolotto con il Monumento al Marinaio, oltre l'acqua ---
// (isolotto con la torre rimosso su richiesta: il fronte d'acqua sarà il quartiere Casale)

// --- fondale oltre il porto (segnaposto del quartiere Casale) ---
// (fila di palazzi provvisoria rimossa: oltre il porto c'è la riva del Monumento al Marinaio)

// --- lungomare ---
set(18, 25, 0, LATO - 1, { t: 's', k: LUNGOMARE });
set(18, 18, 0, LATO - 1, { t: 'w', k: LUNGOMARE + 1 }); // cordolo della banchina
// palazzi alle due estremità del lungomare: chiudono la vista ai lati
set(19, 25, 0, 2, { t: 'e', k: 24, v: 1 });
// scalette per uscire dall'acqua, ai due lati della banchina: gradino a 1 click sopra l'acqua, cordolo abbassato
for (const c0 of [6, 52]) {
  set(17, 17, c0, c0 + 1, { t: 'w', k: 1 });              // gradino che emerge dall'acqua
  set(18, 18, c0, c0 + 1, { t: 's', k: LUNGOMARE });       // varco nel cordolo
}
set(19, 25, 57, 59, { t: 'e', k: 26, v: 0 });

// --- scalinata: rampa invisibile (collisione) sotto il modello 3D dei gradini ---
// ogni settore sale di 1 click da nord a sud; angoli [NO, NE, SE, SO]
for (let i = 0; i < 14; i++) {
  const n = LUNGOMARE + i, s = LUNGOMARE + i + 1;
  for (let c = 22; c <= 37; c++) G[26 + i][c] = { t: 'r', k: s, a: [n, n, s, s], h: 1 };
}
// balaustre ai lati (1 m sopra il gradino)
for (let i = 0; i < 14; i++) { set(26 + i, 26 + i, 21, 21, { t: 'w', k: LUNGOMARE + 3 + i }); set(26 + i, 26 + i, 38, 38, { t: 'w', k: LUNGOMARE + 3 + i }); }

// --- palazzi ai lati della scalinata ---
set(26, 39, 0, 20, { t: 'e', k: 30, v: 0 });   // palazzo ocra (ovest), 15 m
set(26, 39, 39, 59, { t: 'e', k: 34, v: 1 });  // palazzo rosa (est), 17 m
set(26, 29, 0, 6, { t: 'e', k: 22, v: 0 });    // corpo basso sul lungomare

// --- piazza alta ---
set(40, 59, 14, 45, { t: 's', k: PIAZZA });
// basamento delle Colonne in cima alla scalinata
set(41, 44, 26, 33, { t: 'w', k: PIAZZA + 2 });
set(42, 42, 28, 28, { t: 'w', k: PIAZZA + 2 + 32, h: 1 }); // colonna intera (18,7 m = 32 click): pilastro invisibile sotto il modello 3D
set(42, 42, 31, 31, { t: 'w', k: PIAZZA + 2 + 4, h: 1 });  // base della seconda colonna, invisibile

// modelli 3D da inserire (r, c = settore; y = quota in click del piano d'appoggio)
const modelli = [
  { nome: 'scalinata', r: 26, c: 30, bordoNord: true, bordoOvest: true, y: LUNGOMARE }, // origine: spigolo nord, centro dei 16 settori
  { nome: 'colonna', r: 42, c: 28, y: PIAZZA + 2 },
  { nome: 'colonna_base', r: 42, c: 31, y: PIAZZA + 2 },
  { nome: 'recinto', r: 43, c: 30, bordoNord: true, bordoOvest: true, y: PIAZZA + 2 }, // centro del basamento
  // lampioni: in cima e ai piedi della scalinata, e lungo la banchina
  { nome: 'lampione', r: 40, c: 21, y: PIAZZA }, { nome: 'lampione', r: 40, c: 38, y: PIAZZA },
  { nome: 'lampione', r: 25, c: 21, y: LUNGOMARE }, { nome: 'lampione', r: 25, c: 38, y: LUNGOMARE },
  { nome: 'lampione', r: 19, c: 9, y: LUNGOMARE }, { nome: 'lampione', r: 19, c: 25, y: LUNGOMARE },
  { nome: 'lampione', r: 19, c: 34, y: LUNGOMARE }, { nome: 'lampione', r: 19, c: 50, y: LUNGOMARE },
  // palme lungo il lungomare (la vista centrale dalla scalinata resta libera)
  { nome: 'palma', r: 20, c: 5, y: LUNGOMARE }, { nome: 'palma', r: 20, c: 13, y: LUNGOMARE },
  { nome: 'palma', r: 20, c: 46, y: LUNGOMARE }, { nome: 'palma', r: 20, c: 54, y: LUNGOMARE },
  // barche a vela ormeggiate di poppa lungo la banchina (vista centrale libera; scalette a c 6-7 e 52-53)
  ...[10, 13, 16, 19, 40, 43, 46, 49].map((c) => ({ nome: 'barca', r: 17, c, y: 0 })),
  { nome: 'dehors', r: 22, c: 17, y: LUNGOMARE },          // bar ai piedi della scalinata, lato ovest
  { nome: 'dehors', r: 22, c: 42, y: LUNGOMARE },          // bar ai piedi della scalinata, lato est

];

// --- palazzi intorno alla piazza ---
set(40, 59, 0, 13, { t: 'e', k: PIAZZA + 22, v: 0 });   // ovest, 11 m
set(40, 59, 46, 59, { t: 'e', k: PIAZZA + 20, v: 1 });  // est, 10 m
set(56, 59, 14, 45, { t: 'e', k: PIAZZA + 24, v: 0 });  // fondale sud, 12 m

// --- percorso di arrampicata sul lato ovest della piazza: salti da 4 click (2 m) ---
set(50, 51, 14, 14, { t: 'w', k: PIAZZA + 4 });   // muretto
set(50, 53, 11, 13, { t: 'e', k: PIAZZA + 8, v: 0 });  // superfetazione bassa
set(50, 53, 8, 10, { t: 'e', k: PIAZZA + 12, v: 0 });  // terrazza
set(50, 53, 5, 7, { t: 'e', k: PIAZZA + 16, v: 0 });   // terrazza alta
// da qui il tetto ovest (k = PIAZZA + 22) è a 6 click: salto e presa

// oggetti già pronti del wad di Tomb Engine (id dal catalogo Catalogs/Engines/TombEngine/Moveables.xml)
const oggetti = [
  { nome: 'SPEEDBOAT', tipo: 55, r: 12, c: 30, y: 0, rot: 180 }, // motoscafo nel porto, davanti alla scalinata
];

const partenza = { r: 24, c: 29 }; // sul lungomare, ai piedi della scalinata, guardando a sud

// settori di strada: angoli piatti (formato atteso dal costruttore)
// ---------------- riva nord: Monumento al Marinaio d'Italia ----------------
// La mappa si allunga verso nord di DZ righe: 51 settori d'acqua (circa 120 m) tra le due rive.
const DZ = 71;
const NORD = Array.from({ length: DZ }, () => Array.from({ length: LATO }, () => ({ t: 'm', k: -8 })));
const setN = (r0, r1, c0, c1, cella) => { for (let r = r0; r <= r1; r++) for (let c = c0; c <= c1; c++) NORD[r][c] = { ...cella }; };
const BANCHINA_N = 2;          // stessa quota del lungomare
const SALITA = 40;             // dislivello delle scale: 40 click, circa 24 m
const BASTIONE = BANCHINA_N + SALITA;
const FRONTE = 12;             // prima riga davanti al bastione (la torre ha il fronte sul bordo nord di questa riga)
// piazzale e banchina, con lo stesso lastricato della zona delle Colonne
setN(FRONTE, 37, 4, 55, { t: 's', k: BANCHINA_N });
// pontile per il motoscafo, 1 click sopra l'acqua; scalette ai lati per chi arriva a nuoto
setN(38, 42, 28, 31, { t: 'w', k: 1 });
for (const c0 of [8, 50]) setN(38, 38, c0, c0 + 1, { t: 'w', k: 1 });
// bastione a esedra: centro arretrato, ali avanzate
setN(0, FRONTE - 1, 8, 51, { t: 'w', k: BASTIONE });
setN(0, FRONTE + 1, 4, 13, { t: 'w', k: BASTIONE });
setN(0, FRONTE + 1, 46, 55, { t: 'w', k: BASTIONE });
for (const c0 of [5, 8, 11, 47, 50, 53]) setN(FRONTE, FRONTE + 1, c0, c0 + 1, { t: 's', k: BANCHINA_N, ct: BANCHINA_N + 24 });
// belvedere in cima alle scale, ai lati della torre: 5 click (circa 3 m) sopra la terrazza, Lara ci sale con salto e presa
setN(FRONTE - 3, FRONTE - 1, 22, 24, { t: 'w', k: BASTIONE + 5 });
setN(FRONTE - 3, FRONTE - 1, 35, 37, { t: 'w', k: BASTIONE + 5 });
// palazzine bianche del Casale sul retro della terrazza: spuntano dietro pini e palme
setN(0, 1, 8, 20, { t: 'e', k: BASTIONE + 14, v: 2 });
setN(0, 1, 39, 51, { t: 'e', k: BASTIONE + 12, v: 2 });
// scale laterali: rampa invisibile da 2 click per settore sotto il modello 3D (100 gradini)
const LUNGA = SALITA / 2;      // 20 settori, circa 47 m
for (const [c0, c1] of [[24, 26], [33, 35]])
  for (let i = 0; i < LUNGA; i++) { const kN = BASTIONE - 2 * i; setN(FRONTE + i, FRONTE + i, c0, c1, { t: 'r', k: kN, a: [kN, kN, kN - 2, kN - 2], h: 1 }); }
// torre: pilastri di collisione invisibili sotto il modello 3D (circa 53 m), porta aperta e sala alla base
const T0 = FRONTE - 4;
setN(T0, T0 + 3, 28, 31, { t: 'w', k: BANCHINA_N + 90, h: 1 });
setN(T0 + 1, T0 + 2, 29, 30, { t: 's', k: BANCHINA_N, ct: BANCHINA_N + 10 });
setN(T0 + 3, T0 + 3, 29, 30, { t: 's', k: BANCHINA_N, ct: BANCHINA_N + 7 });

const modelliNord = [
  { nome: 'monumento', r: FRONTE, c: 30, bordoNord: true, bordoOvest: true, y: BANCHINA_N },
  { nome: 'memoriale', r: FRONTE + 13, c: 30, bordoOvest: true, y: BANCHINA_N },            // tra le due scale
  { nome: 'scala_laterale', r: FRONTE + LUNGA - 1, c: 25, bordoSud: true, y: BANCHINA_N },
  { nome: 'scala_laterale', r: FRONTE + LUNGA - 1, c: 34, bordoSud: true, y: BANCHINA_N },
  { nome: 'arcata_grande', r: FRONTE + 2, c: 9, bordoNord: true, bordoOvest: true, y: BANCHINA_N },   // tre archi all'estremità ovest
  { nome: 'arcata_grande', r: FRONTE + 2, c: 51, bordoNord: true, bordoOvest: true, y: BANCHINA_N },  // tre archi all'estremità est
  { nome: 'belvedere', r: FRONTE - 2, c: 23, y: BASTIONE + 5 }, { nome: 'belvedere', r: FRONTE - 2, c: 36, y: BASTIONE + 5 },
  // giardino formale sul lato esterno delle scale: siepi potate lungo la base e alberi potati a sfera
  ...[1, 3, 5, 7, 9, 11, 13, 15, 17].flatMap((i) => [
    { nome: 'siepe', r: FRONTE + i, c: 23, bordoNord: true, y: BANCHINA_N },
    { nome: 'siepe', r: FRONTE + i, c: 36, bordoNord: true, y: BANCHINA_N },
  ]),
  // (alberi potati a sfera rimossi su richiesta)
  // boschetto autunnale ai due lati del piazzale (24 alberi, 12 per lato): libere scale, siepi, lastra e davanti degli archi
  ...(() => {
    const tinte = ['autunno_arancio', 'autunno_rosso', 'autunno_oro'];
    const ovest = [[16, 15], [16, 19], [17, 12], [19, 17], [20, 14], [21, 20], [23, 11], [23, 16], [25, 19], [26, 13], [28, 17], [29, 10]];
    const out = [];
    ovest.forEach(([r, c], i) => {
      out.push({ nome: tinte[i % 3], r, c, y: BANCHINA_N });
      out.push({ nome: tinte[(i + 1) % 3], r, c: 59 - c, y: BANCHINA_N });   // specchio a est
    });
    return out;
  })(),
  { nome: 'oleandro', r: FRONTE, c: 15, y: BANCHINA_N }, { nome: 'oleandro', r: FRONTE, c: 18, y: BANCHINA_N },
  { nome: 'oleandro', r: FRONTE, c: 41, y: BANCHINA_N }, { nome: 'oleandro', r: FRONTE, c: 44, y: BANCHINA_N },
  { nome: 'ancora_grande', r: FRONTE - 1, c: 23, y: BASTIONE }, { nome: 'ancora_grande', r: FRONTE - 1, c: 36, y: BASTIONE },
  { nome: 'palma', r: 2, c: 12, y: BASTIONE }, { nome: 'palma', r: 3, c: 21, y: BASTIONE },
  { nome: 'palma', r: 3, c: 38, y: BASTIONE }, { nome: 'palma', r: 2, c: 47, y: BASTIONE },
  { nome: 'pino', r: 5, c: 16, y: BASTIONE }, { nome: 'pino', r: 2, c: 26, y: BASTIONE }, { nome: 'pino', r: 2, c: 33, y: BASTIONE },
  { nome: 'pino', r: 5, c: 43, y: BASTIONE }, { nome: 'pino', r: 8, c: 10, y: BASTIONE }, { nome: 'pino', r: 8, c: 49, y: BASTIONE },
  { nome: 'lampione', r: 34, c: 12, y: BANCHINA_N }, { nome: 'lampione', r: 34, c: 21, y: BANCHINA_N },
  { nome: 'lampione', r: 34, c: 38, y: BANCHINA_N }, { nome: 'lampione', r: 34, c: 47, y: BANCHINA_N },
];

// unione: la parte nuova va sopra (a nord), tutto il resto scala di DZ righe
G.unshift(...NORD);
partenza.r += DZ;
for (const m of modelli) m.r += DZ;
for (const o of oggetti) o.r += DZ;
modelli.push(...modelliNord);
// si parte dal Casale, dove stiamo lavorando (la partenza sul lungomare delle Colonne era r 24+DZ, c 29)
partenza.r = 36; partenza.c = 29; partenza.rot = 0;
// motoscafo vicino al pontile del Casale, così si parte e si attraversa subito
for (const o of oggetti) if (o.nome === 'SPEEDBOAT') { o.r = 41; o.c = 33; o.rot = 0; }

for (const riga of G) for (const s of riga) if ((s.t === 's' || s.t === 'r') && !s.a) s.a = [s.k, s.k, s.k, s.k];

const lettere = 'ABCDEFGH', STANZA = 20, stanze = [];
for (let sr = 0; sr < LATO / STANZA; sr++) for (let sc = 0; sc < LATO / STANZA; sc++) stanze.push({ nome: `${lettere[sr]}${sc + 1}`, riga: sr, colonna: sc });

mkdirSync('public/griglia', { recursive: true });
writeFileSync('public/griglia/zona-colonne.json', JSON.stringify({
  fonte: 'Progetto a mano ispirato a Brindisi', lato: LATO, righe: G.length, metriSettore: 2, metriClick: 0.5, settoriPerStanza: STANZA,
  stanze, partenza, modelli, oggetti, settori: G,
}));
const conta = {}; for (const s of G.flat()) conta[s.t] = (conta[s.t] || 0) + 1;
console.log('Zona Colonne:', LATO + '×' + LATO, 'settori', conta);
