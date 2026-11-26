p = r'C:\Users\veron\brindisi-poly\scripts\zona-colonne.mjs'
s = open(p, encoding='utf8').read()

def rep(a, b):
    global s
    assert a in s, 'NON TROVATO: ' + a[:60]
    s = s.replace(a, b, 1)

# la fila di palazzi provvisoria oltre il porto non serve più: lì c'è il mare fino alla riva nord
rep("set(0, 1, 0, 59, { t: 'e', k: 20, v: 0 });\nset(0, 1, 20, 34, { t: 'e', k: 26, v: 1 });",
    "// (fila di palazzi provvisoria rimossa: oltre il porto c'è la riva del Monumento al Marinaio)")

rep("for (const riga of G) for (const s of riga) if ((s.t === 's' || s.t === 'r') && !s.a) s.a = [s.k, s.k, s.k, s.k];",
r"""// ---------------- riva nord: Monumento al Marinaio d'Italia ----------------
// La mappa si allunga verso nord di DZ righe: circa 120 m d'acqua tra le due rive (51 settori da 2,35 m).
const DZ = 59;
const NORD = Array.from({ length: DZ }, () => Array.from({ length: LATO }, () => ({ t: 'm', k: -8 })));
const setN = (r0, r1, c0, c1, cella) => { for (let r = r0; r <= r1; r++) for (let c = c0; c <= c1; c++) NORD[r][c] = { ...cella }; };
const BANCHINA_N = 2;   // stessa quota del lungomare
const BASTIONE = 12;    // terrazza del bastione, circa 6 m sopra il piazzale
// piazzale e banchina, con lo stesso lastricato della zona delle Colonne
setN(8, 25, 4, 55, { t: 's', k: BANCHINA_N });
// pontile per il motoscafo: 1 click sopra l'acqua, ci si sale direttamente dalla barca
setN(26, 30, 28, 31, { t: 'w', k: 1 });
// scalette ai lati della banchina, per uscire dall'acqua a nuoto
for (const c0 of [8, 50]) setN(26, 26, c0, c0 + 1, { t: 'w', k: 1 });
// bastione a esedra: centro arretrato, ali avanzate
setN(0, 7, 8, 51, { t: 'w', k: BASTIONE });
setN(0, 9, 8, 13, { t: 'w', k: BASTIONE });
setN(0, 9, 46, 51, { t: 'w', k: BASTIONE });
// scalinate ai lati della torre: salgono verso nord fino alla terrazza (1 click per settore)
for (const [c0, c1] of [[24, 26], [33, 35]])
  for (let i = 0; i < 10; i++) { const kN = BANCHINA_N + 10 - i; setN(8 + i, 8 + i, c0, c1, { t: 'r', k: kN, a: [kN, kN, kN - 1, kN - 1] }); }
// torre: pilastri di collisione sotto il modello 3D (circa 53 m)
setN(4, 7, 28, 31, { t: 'w', k: BANCHINA_N + 90 });
// porta aperta e sala alla base della torre (soffitto proprio: è un interno)
setN(5, 6, 29, 30, { t: 's', k: BANCHINA_N, ct: BANCHINA_N + 10 });
setN(7, 7, 29, 30, { t: 's', k: BANCHINA_N, ct: BANCHINA_N + 7 });

const modelliNord = [
  { nome: 'monumento', r: 8, c: 30, bordoNord: true, bordoOvest: true, y: BANCHINA_N },  // fronte della torre sul bordo nord della riga 8
  { nome: 'memoriale', r: 15, c: 30, bordoOvest: true, y: BANCHINA_N },                   // lastra con rosa dei venti, ancore e catene
  { nome: 'ancora_grande', r: 7, c: 23, y: BASTIONE }, { nome: 'ancora_grande', r: 7, c: 36, y: BASTIONE },
  { nome: 'palma', r: 2, c: 12, y: BASTIONE }, { nome: 'palma', r: 3, c: 20, y: BASTIONE },
  { nome: 'palma', r: 3, c: 39, y: BASTIONE }, { nome: 'palma', r: 2, c: 47, y: BASTIONE },
  { nome: 'lampione', r: 22, c: 12, y: BANCHINA_N }, { nome: 'lampione', r: 22, c: 22, y: BANCHINA_N },
  { nome: 'lampione', r: 22, c: 37, y: BANCHINA_N }, { nome: 'lampione', r: 22, c: 47, y: BANCHINA_N },
];

// unione: la parte nuova va sopra (a nord), tutto il resto scala di DZ righe
G.unshift(...NORD);
partenza.r += DZ;
for (const m of modelli) m.r += DZ;
for (const o of oggetti) o.r += DZ;
modelli.push(...modelliNord);

for (const riga of G) for (const s of riga) if ((s.t === 's' || s.t === 'r') && !s.a) s.a = [s.k, s.k, s.k, s.k];""")

rep("  fonte: 'Progetto a mano ispirato a Brindisi', lato: LATO,", "  fonte: 'Progetto a mano ispirato a Brindisi', lato: LATO, righe: G.length,")
open(p, 'w', encoding='utf8').write(s)
print('ok')
