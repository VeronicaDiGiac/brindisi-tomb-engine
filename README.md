# Brindisi in Tomb Engine

Livello fan **non commerciale**: Brindisi in stile Tomb Raider (lungomare, scalinata, Colonne Romane, porto),
costruito con Tomb Editor 2.0.2 / Tomb Engine generando il livello da codice.

## Cartelle

| Cartella | Contenuto |
|---|---|
| `livello/` | Copia del livello attuale: `Brindisi.prj2`, texture, `modelli/` (OBJ originali), `brindisi_cielo.wad2`, script Lua |
| `scripts/zona-colonne.mjs` | Progetto della zona (griglia a settori, modelli e oggetti da piazzare) → `public/griglia/zona-colonne.json` |
| `tomb-editor/costruttore/` | Programma C# che usa TombLib per costruire il `.prj2`: stanze, acqua, texture, luci, facciate 3D, modelli |
| `tomb-editor/cielo/` | Programma C# che crea il cielo al tramonto (`brindisi_cielo.wad2`) |
| `scripts/griglia-ctr.mjs`, `scripts/scarica-osm.mjs` | Prime prove con i dati reali (CTR Puglia, OpenStreetMap) |
| `dati/ctr/` | Carta Tecnica Regionale Puglia, foglio 476 (CC-BY 4.0) |
| `src/`, `index.html` | Prima versione da browser (Three.js) |

## Come si rigenera il livello

1. `node scripts/zona-colonne.mjs`
2. Chiudere Tomb Editor (senza salvare).
3. `dotnet build` in `tomb-editor/costruttore`, poi
   `costruisci <zona-colonne.json> <livello di riferimento.prj2> <Brindisi TombEngine\Levels\Brindisi\Brindisi.prj2>`
4. Da TombIDE aprire il livello e fare **Build and play**.

Serve Tomb Editor installato in `C:\Tomb Editor` (TombLib.dll e librerie native).

## Fonti e licenze

- Dati: CTR Regione Puglia (CC-BY 4.0), © OpenStreetMap contributors (ODbL).
- Texture e modelli 3D: originali, disegnati in questo progetto.
- Lara, veicoli e oggetti di gioco vengono dal wad ufficiale di Tomb Engine, che non è incluso nel repository.
- Il motore Tomb Engine non è incluso (licenza non commerciale).
