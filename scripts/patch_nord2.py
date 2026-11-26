p = r'C:\Users\veron\brindisi-poly\scripts\zona-colonne.mjs'
s = open(p, encoding='utf8').read()
i = s.index('// ---------------- riva nord: Monumento al Marinaio d')
j = s.index('partenza.r += DZ;') + len('partenza.r += DZ;')
nuovo = r"""// ---------------- riva nord: Monumento al Marinaio d'Italia ----------------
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
setN(0, FRONTE + 1, 8, 13, { t: 'w', k: BASTIONE });
setN(0, FRONTE + 1, 46, 51, { t: 'w', k: BASTIONE });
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
  { nome: 'loggia', r: FRONTE, c: 18, bordoNord: true, bordoOvest: true, y: BANCHINA_N },  // quattro archi sul fronte del bastione, a ovest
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
partenza.r += DZ;"""
s = s[:i] + nuovo + s[j:]
# partenza al Casale: sulla banchina davanti al pontile, girata verso il monumento (nord)
old = 'modelli.push(...modelliNord);'
assert old in s
s = s.replace(old, old + "\n// si parte dal Casale, dove stiamo lavorando (la partenza sul lungomare delle Colonne era r 24+DZ, c 29)\npartenza.r = 36; partenza.c = 29; partenza.rot = 0;", 1)
open(p, 'w', encoding='utf8').write(s)
print('ok')
