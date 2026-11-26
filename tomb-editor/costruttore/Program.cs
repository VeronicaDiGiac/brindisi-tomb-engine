// Costruisce un livello Tomb Engine (.prj2) da una griglia: stanze, terreno, acqua, portali, texture, luci, wad.
// Le impostazioni del progetto TombIDE e l'oggetto giocatore vengono presi dal livello esistente.
// Uso: costruisci <griglia.json> <livello di riferimento.prj2> <uscita.prj2>
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Imaging; using System.IO; using System.Linq;
using System.Numerics; using System.Reflection; using System.Text.Json; using System.Threading;
using TombLib; using TombLib.LevelData; using TombLib.LevelData.IO; using TombLib.LevelData.SectorEnums; using TombLib.Utils;

AppDomain.CurrentDomain.AssemblyResolve += (s, e) => { var p = Path.Combine(@"C:\Tomb Editor", new AssemblyName(e.Name).Name + ".dll"); return File.Exists(p) ? Assembly.LoadFrom(p) : null; };
AppDomain.CurrentDomain.AssemblyLoad += (s, e) => {
  if (e.LoadedAssembly.GetName().Name == "Blake3")
    System.Runtime.InteropServices.NativeLibrary.SetDllImportResolver(e.LoadedAssembly, (n, a, p) =>
      n.Contains("blake3") ? System.Runtime.InteropServices.NativeLibrary.Load(@"C:\Tomb Editor\Runtimes\win-x64\native\blake3_dotnet.dll") : IntPtr.Zero);
};
Costruttore.Esegui(args[0], args[1], args[2]);

static class Costruttore {
  const int CLICK = 256, ACQUA = 8, MARGINE = 12, T = 128;
  // Tomb Engine non ha limiti di dimensione delle stanze: una sola stanza grande quanto la zona (niente confini tra stanze)
  static int NX = 20, NZ = 20, LX = 22, LZ = 22;
  const int PX_CLICK = 16;           // pixel di texture per click di parete (32 px al metro)
  const int ALTEZZA_STRISCIA = 2048; // 128 click = 64 m
  enum Tile { Lastricato, Pietra, Tetto, Fondale, Gradino, Banchina, FacciataOcra, FacciataRosa, Muro }
  enum Striscia { FacciataOcra, FacciataRosa, Pietra }
  record Cella(string t, int k, int[] a, int v, bool h, int ct);

  public static void Esegui(string grigliaPath, string riferimento, string uscita) {
    var g = JsonDocument.Parse(File.ReadAllText(grigliaPath)).RootElement;
    int latoX = g.GetProperty("lato").GetInt32();
    int latoZ = g.TryGetProperty("righe", out var rg) ? rg.GetInt32() : latoX;
    var S = g.GetProperty("settori").EnumerateArray().Select(r => r.EnumerateArray().Select(s => new Cella(
      s.GetProperty("t").GetString(), s.GetProperty("k").GetInt32(),
      s.TryGetProperty("a", out var a) ? a.EnumerateArray().Select(v => v.GetInt32()).ToArray() : null,
      s.TryGetProperty("v", out var v) ? v.GetInt32() : 0, s.TryGetProperty("h", out var hh) && hh.GetInt32() == 1,
      s.TryGetProperty("ct", out var ct) ? ct.GetInt32() : -1)).ToArray()).ToArray();
    NX = latoX; NZ = latoZ; LX = NX + 2; LZ = NZ + 2;
    int nS = 1;

    var vecchio = Prj2Loader.LoadFromPrj2(riferimento, null, CancellationToken.None, new Prj2Loader.Settings());
    var giocatore = vecchio.ExistingRooms.SelectMany(r => r.Objects.OfType<MoveableInstance>()).FirstOrDefault();
    if (giocatore != null) giocatore.Room.RemoveObjectAndSingularPortalAndKeepAlive(vecchio, giocatore);
    Console.WriteLine("Oggetto giocatore trovato nel livello di riferimento: " + (giocatore != null));

    var lv = Level.CreateSimpleLevel(TRVersion.Game.TombEngine);
    lv.DeleteRoom(lv.Rooms[0]);
    foreach (var p in typeof(LevelSettings).GetProperties().Where(p => p.PropertyType == typeof(string) && p.CanWrite && p.Name != "LevelFilePath"))
      p.SetValue(lv.Settings, p.GetValue(vecchio.Settings));
    lv.Settings.SoundCatalogs.AddRange(vecchio.Settings.SoundCatalogs);
    lv.Settings.WadSoundPaths.Clear(); lv.Settings.WadSoundPaths.AddRange(vecchio.Settings.WadSoundPaths);
    // i campioni audio del progetto TombIDE stanno nelle sottocartelle Sounds\TEN, TR4, ...: senza questi percorsi il livello è muto
    foreach (var sotto in new[] { "TEN", "TR4", "TR5", "TR3", "TR2", "TR1" })
      lv.Settings.WadSoundPaths.Insert(0, new WadSoundPath(@"$(LevelDirectory)\..\..\Sounds\" + sotto));
    lv.Settings.SelectedSounds.Clear(); lv.Settings.SelectedSounds.AddRange(vecchio.Settings.SelectedSounds);
    lv.Settings.AutoAssignSoundsIfNoSelection = vecchio.Settings.AutoAssignSoundsIfNoSelection;
    lv.Settings.LevelFilePath = Path.GetFullPath(uscita);
    var wad = new ReferencedWad(lv.Settings, @"C:\Tomb Editor\Assets\Wads\TombEngine.wad2", null);
    // cielo nostro (cupola HORIZON con immagine originale): messo prima del wad ufficiale, così ha la precedenza
    var pathCielo = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(uscita)), "brindisi_cielo.wad2");
    if (File.Exists(pathCielo)) {
      var cielo = new ReferencedWad(lv.Settings, pathCielo, null);
      lv.Settings.Wads.Add(cielo);
      Console.WriteLine("Cielo: " + (cielo.LoadException == null ? "collegato" : "ERRORE " + cielo.LoadException.Message));
    }
    lv.Settings.Wads.Add(wad);
    Console.WriteLine($"Impostazioni progetto: gioco {lv.Settings.GameDirectory}; wad {(wad.LoadException == null ? "caricato" : "ERRORE " + wad.LoadException.Message)}");

    var cartella = Path.GetDirectoryName(Path.GetFullPath(uscita));
    var pngPav = Path.Combine(cartella, "brindisi_pavimenti.png");
    DisegnaPavimenti(pngPav);
    var texPav = new LevelTexture(lv.Settings, pngPav, false, false);
    if (texPav.LoadException != null) throw texPav.LoadException;
    lv.Settings.Textures.Add(texPav);

    var facce = Enum.GetValues<SectorFace>().Where(f => f.ToString().StartsWith("Wall_")).ToArray();
    Cella C(int sr, int sc, int x, int z) { int c = x - 1, r = NZ - z; return (c >= 0 && r >= 0 && c < latoX && r < latoZ) ? S[r][c] : null; }
    int Quota(Cella c) => c == null ? 0 : c.t == "m" ? 0 : (c.a?.Max() ?? c.k);
    void Piano(Sector s, int[] h) { s.Floor.XnZp = h[0] * CLICK; s.Floor.XpZp = h[1] * CLICK; s.Floor.XpZn = h[2] * CLICK; s.Floor.XnZn = h[3] * CLICK; }
    void Cielo(Sector s, int h) { s.Ceiling.XnZp = s.Ceiling.XpZp = s.Ceiling.XpZn = s.Ceiling.XnZn = h; }
    void Pavimento(Sector s, TextureArea a) { s.SetFaceTexture(SectorFace.Floor, a); s.SetFaceTexture(SectorFace.Floor_Triangle2, a); }

    // pareti: texture alta quanto il dislivello verso il vicino in quella direzione
    void Pareti(Sector s, Cella qui, Func<int, int, Cella> vicino) {
      foreach (var f in facce) {
        var nome = f.ToString();
        (int dx, int dz) = nome.Contains("PositiveZ") ? (0, 1) : nome.Contains("NegativeZ") ? (0, -1) : nome.Contains("PositiveX") ? (1, 0) : nome.Contains("NegativeX") ? (-1, 0) : (0, 0);
        var altro = vicino(dx, dz);
        int dislivello = Math.Max(1, Math.Abs(Quota(qui) - Quota(altro)));
        if (qui == null || altro == null) dislivello = MARGINE;
        var edificio = qui?.t == "e" ? qui : altro?.t == "e" ? altro : null;
        var tile = edificio == null ? Tile.Muro : edificio.v == 1 ? Tile.FacciataRosa : Tile.FacciataOcra;
        // nascosti solo i lati dei pilastri delle colonne; i lati della rampa della scalinata restano in pietra
        // settori nascosti (pilastri sotto i modelli): invisibili, tranne le facce che danno su un interno (sala della torre)
        bool versoInterno = altro != null && altro.ct > 0;
        // sopra un soffitto proprio (vani degli archi, porta della torre) il motore farebbe salire un muro fino al cielo: lo nascondiamo,
        // il muro vero sopra l'arco o la porta è nel modello 3D
        if (qui?.ct > 0 && (nome.Contains("WS") || nome.Contains("Ceiling"))) { s.SetFaceTexture(f, TextureArea.None); continue; }
        s.SetFaceTexture(f, qui?.h == true && !versoInterno ? TextureArea.None : Area(texPav, versoInterno ? Tile.Muro : tile)); // anche i fianchi delle rampe: li copre il modello (niente sfarfallio)
      }
    }

    var terra = new Room[nS, nS]; var mare = new Room[nS, nS];
    var ambiente = new Vector3(0.66f, 0.54f, 0.48f); // luce ambrata di sera
    // un solo soffitto per tutte le stanze: niente strisce di parete tra soffitti diversi
    int maxGlobale = S.SelectMany(r => r).Max(Quota);
    int soff = (maxGlobale + MARGINE) * CLICK;
    for (int sr = 0; sr < nS; sr++) for (int sc = 0; sc < nS; sc++) {
      string nome = $"{(char)('A' + sr)}{sc + 1}";
      bool haMare = false;
      for (int x = 1; x <= NX; x++) for (int z = 1; z <= NZ; z++) haMare |= C(sr, sc, x, z)?.t == "m";
      var st = new Room(lv, LX, LZ, ambiente, "Brindisi " + nome, soff);
      st.Position = new VectorInt3(0, 0, 0); // stanza unica
      st.Properties.FlagOutside = true; st.Properties.FlagHorizon = true; st.Properties.AmbientLight = ambiente;
      // 1) geometria: pavimenti e soffitti di tutti i settori
      for (int x = 1; x <= NX; x++) for (int z = 1; z <= NZ; z++) {
        var s = st.Sectors[x, z]; var c = C(sr, sc, x, z);
        if (c == null) { s.Type = SectorType.Wall; continue; }
        Piano(s, c.t == "m" ? new[] { 0, 0, 0, 0 } : c.a ?? new[] { c.k, c.k, c.k, c.k });
        Cielo(s, c.ct > 0 ? c.ct * CLICK : soff);
      }
      // 1b) settori di bordo (sovrapposti alla stanza vicina): stesse altezze del settore vero che rappresentano,
      //     così sul confine tra stanze non nascono muri o dislivelli finti
      for (int x = 0; x < LX; x++) for (int z = 0; z < LZ; z++) {
        bool bordo = x == 0 || x == LX - 1 || z == 0 || z == LZ - 1;
        bool angolo = (x == 0 || x == LX - 1) && (z == 0 || z == LZ - 1);
        if (!bordo || angolo) continue;
        var c = C(sr, sc, x, z); if (c == null) continue;
        var s = st.Sectors[x, z];
        Piano(s, c.t == "m" ? new[] { 0, 0, 0, 0 } : c.a ?? new[] { c.k, c.k, c.k, c.k });
        Cielo(s, soff);
      }
      // 2) texture: prima si costruisce la geometria, altrimenti Tomb Editor scarta la texture dei muri
      st.BuildGeometry(false);
      for (int x = 0; x < LX; x++) for (int z = 0; z < LZ; z++) {
        var s = st.Sectors[x, z]; int xx = x, zz = z;
        bool interno = x >= 1 && x <= NX && z >= 1 && z <= NZ;
        var c = interno ? C(sr, sc, x, z) : null;
        if (!interno || c == null) { foreach (var f in facce) s.SetFaceTexture(f, TextureArea.None); continue; } // bordi: invisibili, si vede il cielo
        Pareti(s, c, (dx, dz) => C(sr, sc, xx + dx, zz + dz));
        Tile pav = c.t switch { "m" => Tile.Banchina, "e" => Tile.Tetto, "w" => Tile.Banchina, "r" => Tile.Gradino, _ => Tile.Lastricato };
        Pavimento(s, c.h ? TextureArea.None : Area(texPav, pav));
        if (c.ct > 0) { s.SetFaceTexture(SectorFace.Ceiling, Area(texPav, Tile.Pietra)); s.SetFaceTexture(SectorFace.Ceiling_Triangle2, Area(texPav, Tile.Pietra)); }
      }
      lv.AssignRoomToFree(st); terra[sr, sc] = st;
      st.AddObject(lv, Sole(new Vector3(LX * 512f, soff - CLICK, LZ * 512f)));

      if (haMare) {
        var w = new Room(lv, LX, LZ, ambiente, "Mare " + nome, ACQUA * CLICK);
        w.Position = new VectorInt3(0, -ACQUA * CLICK, 0);
        w.Properties.Type = RoomType.Water; w.Properties.AmbientLight = new Vector3(0.5f, 0.5f, 0.55f);
        for (int x = 1; x <= NX; x++) for (int z = 1; z <= NZ; z++) {
          var s = w.Sectors[x, z];
          if (C(sr, sc, x, z)?.t != "m") { s.Type = SectorType.Wall; continue; }
          Piano(s, new[] { 0, 0, 0, 0 }); Cielo(s, ACQUA * CLICK);
        }
        w.BuildGeometry(false);
        for (int x = 0; x < LX; x++) for (int z = 0; z < LZ; z++) {
          var s = w.Sectors[x, z];
          foreach (var f in facce) s.SetFaceTexture(f, Area(texPav, Tile.Muro));
          if (x >= 1 && x <= NX && z >= 1 && z <= NZ && C(sr, sc, x, z)?.t == "m") Pavimento(s, Area(texPav, Tile.Fondale));
        }
        lv.AssignRoomToFree(w); mare[sr, sc] = w;
        w.AddObject(lv, Sole(new Vector3(LX * 512f, ACQUA * CLICK - 64, LZ * 512f)));
        foreach (var rect in Rettangoli((x, z) => C(sr, sc, x, z)?.t == "m")) st.AddObject(lv, new PortalInstance(rect, PortalDirection.Floor, w));
      }
    }

    int avvisi = 0;
    void Collega(Room a, Room b, bool est) {
      if (a == null || b == null) return;
      var area = est ? new RectangleInt2(LX - 1, 1, LX - 1, NZ) : new RectangleInt2(1, LZ - 1, NX, LZ - 1);
      try { a.AddObject(lv, new PortalInstance(area, est ? PortalDirection.WallPositiveX : PortalDirection.WallPositiveZ, b)); }
      catch (Exception ex) { avvisi++; Console.WriteLine($"Avviso portale {a.Name} -> {b.Name}: {ex.Message.Split('\n')[0]}"); }
    }
    for (int sr = 0; sr < nS; sr++) for (int sc = 0; sc < nS; sc++) {
      if (sc + 1 < nS) { Collega(terra[sr, sc], terra[sr, sc + 1], true); Collega(mare[sr, sc], mare[sr, sc + 1], true); }
      if (sr > 0) { Collega(terra[sr, sc], terra[sr - 1, sc], false); Collega(mare[sr, sc], mare[sr - 1, sc], false); }
    }

    // ---------- modelli 3D (geometria importata) ----------
    if (g.TryGetProperty("modelli", out var mods)) {
      var dirMod = Path.Combine(cartella, "modelli");
      Directory.CreateDirectory(dirMod);
      Modelli.DisegnaPietra(Path.Combine(dirMod, "pietra_modelli.png"));
      var cache = new Dictionary<string, ImportedGeometry>();
      foreach (var m in mods.EnumerateArray()) {
        string nomeM = m.GetProperty("nome").GetString();
        int r = m.GetProperty("r").GetInt32(), c = m.GetProperty("c").GetInt32(), y = m.GetProperty("y").GetInt32();
        bool bordoNord = m.TryGetProperty("bordoNord", out var bn) && bn.GetBoolean();
        bool bordoOvest = m.TryGetProperty("bordoOvest", out var bo) && bo.GetBoolean();
        if (!cache.TryGetValue(nomeM, out var geo)) {
          var obj = Path.Combine(dirMod, nomeM + ".obj");
          Modelli.Scrivi(nomeM, obj);
          geo = new ImportedGeometry();
          bool colori = nomeM.StartsWith("colonna") || nomeM == "monumento"; // ombreggiatura nei vertici
          var info = new ImportedGeometryInfo(obj, new TombLib.GeometryIO.IOGeometrySettings { Scale = 1f, UseVertexColor = colori });
          try { geo.Update(lv.Settings, new Dictionary<string, Texture>(), info); }
          catch (Exception ex) { Console.WriteLine("Avviso modello " + nomeM + ": " + ex.GetType().Name + " " + ex.Message.Split('\n')[0]); }
          lv.Settings.ImportedGeometries.Add(geo);
          cache[nomeM] = geo;
          Console.WriteLine("Modello " + nomeM + ": " + (geo.LoadException == null ? "caricato" : "errore " + geo.LoadException.Message) + ", percorso " + geo.Info.Path);
        }
        int sr = 0, sc = 0, lx = c + 1, lz = NZ - r;
        bool bordoSud = m.TryGetProperty("bordoSud", out var bsu) && bsu.GetBoolean();
        float pz = bordoNord ? (lz + 1) * 1024f : bordoSud ? lz * 1024f : lz * 1024f + 512f;
        float px = bordoOvest ? lx * 1024f : lx * 1024f + 512f;
        var ist = new ImportedGeometryInstance { Model = geo, Position = new Vector3(px, y * CLICK, pz) };
        ist.LightingModel = nomeM.StartsWith("colonna") || nomeM == "monumento" ? ImportedGeometryLightingModel.VertexColors : ImportedGeometryLightingModel.CalculateFromLightsInRoom;
        terra[sr, sc].AddObject(lv, ist);
        if (nomeM == "lampione") { // luce calda accesa: è il tramonto
          var luce = new LightInstance(LightType.Point) { Color = new Vector3(1.0f, 0.78f, 0.5f), Intensity = 0.9f, InnerRange = 1.2f, OuterRange = 4.5f };
          luce.Position = new Vector3(px, y * CLICK + 5.0f * Modelli.METRO, pz);
          terra[sr, sc].AddObject(lv, luce);
        }
      }
    }

    // ---------- facciate 3D: un modello per stanza ----------
    {
      var dirFac = Path.Combine(cartella, "modelli");
      Directory.CreateDirectory(dirFac);
      Facciate.DisegnaAtlante(Path.Combine(dirFac, "facciate.png"));
      int totale = 0;
      for (int sr = 0; sr < nS; sr++) for (int sc = 0; sc < nS; sc++) {
        var bordi = new List<Facciate.Bordo>();
        for (int x = 1; x <= NX; x++) for (int z = 1; z <= NZ; z++) {
          var c = C(sr, sc, x, z);
          if (c?.t != "e") continue;
          foreach (var (dx, dz) in new[] { (0, 1), (0, -1), (1, 0), (-1, 0) }) {
            var v = C(sr, sc, x + dx, z + dz);
            if (v == null || v.t == "e") continue;
            int base0 = v.t == "m" ? 0 : (v.a?.Min() ?? v.k);
            if (c.k - base0 < 3) continue;
            int indice = dz != 0 ? x : (NZ - z);
            bordi.Add(new Facciate.Bordo(x, z, dx, dz, base0 * CLICK, c.k * CLICK, c.v, indice));
          }
        }
        if (bordi.Count == 0) continue;
        string nomeF = $"facciate_{(char)('A' + sr)}{sc + 1}";
        var obj = Path.Combine(dirFac, nomeF + ".obj");
        var centro = new Vector3((NX / 2 + 1) * 1024f, 0, (NZ / 2 + 1) * 1024f); // ancora del modello: centro della stanza, non nel muro di bordo
        int quad = Facciate.Scrivi(bordi, obj, centro);
        totale += quad;
        var geo = new ImportedGeometry();
        var info = new ImportedGeometryInfo(obj, new TombLib.GeometryIO.IOGeometrySettings { Scale = 1f });
        try { geo.Update(lv.Settings, new Dictionary<string, Texture>(), info); }
        catch (Exception ex) { Console.WriteLine("Avviso facciate " + nomeF + ": " + ex.Message.Split('\n')[0]); }
        lv.Settings.ImportedGeometries.Add(geo);
        var ist = new ImportedGeometryInstance { Model = geo, Position = centro };
        ist.LightingModel = ImportedGeometryLightingModel.CalculateFromLightsInRoom;
        terra[sr, sc].AddObject(lv, ist);
        Console.WriteLine($"Facciate {nomeF}: {bordi.Count} campate, {quad} quadrilateri, {(geo.LoadException == null ? "caricato" : "errore " + geo.LoadException.Message)}");
      }
      Console.WriteLine($"Facciate totali: {totale} quadrilateri");
    }

    // oggetti già pronti del wad ufficiale di Tomb Engine (veicoli, casse, raccolte): tipo = id del catalogo
    if (g.TryGetProperty("oggetti", out var ogg))
      foreach (var o in ogg.EnumerateArray()) {
        int r = o.GetProperty("r").GetInt32(), c = o.GetProperty("c").GetInt32(), y = o.GetProperty("y").GetInt32();
        int sr = 0, sc = 0, lx = c + 1, lz = NZ - r;
        var item = new MoveableInstance { WadObjectId = new TombLib.Wad.WadMoveableId((uint)o.GetProperty("tipo").GetInt32()) };
        item.Position = new Vector3(lx * 1024 + 512, y * CLICK, lz * 1024 + 512);
        var rotY = item.GetType().GetProperty("RotationY");
        if (rotY != null && rotY.CanWrite && o.TryGetProperty("rot", out var rr)) rotY.SetValue(item, (float)rr.GetDouble());
        terra[sr, sc].AddObject(lv, item);
        Console.WriteLine($"Oggetto {o.GetProperty("nome").GetString()} (id {o.GetProperty("tipo").GetInt32()}) in [{lx}, {lz}]");
      }

    if (giocatore != null) {
      int br, bc;
      if (g.TryGetProperty("partenza", out var pz)) { br = pz.GetProperty("r").GetInt32(); bc = pz.GetProperty("c").GetInt32(); }
      else { br = latoZ / 2; bc = latoX / 2; }
      int sr = 0, sc = 0, lx = bc + 1, lz = NZ - br;
      giocatore.Position = new Vector3(lx * 1024 + 512, Quota(S[br][bc]) * CLICK, lz * 1024 + 512);
      var rot = giocatore.GetType().GetProperty("RotationY");
      float rotPart = g.TryGetProperty("partenza", out var pp) && pp.TryGetProperty("rot", out var pr) ? (float)pr.GetDouble() : 180f;
      if (rot != null && rot.CanWrite) rot.SetValue(giocatore, rotPart); // 180 = verso sud, 0 = verso nord
      terra[sr, sc].AddObject(lv, giocatore);
      Console.WriteLine($"Partenza in {terra[sr, sc].Name}, settore [{lx}, {lz}], quota {Quota(S[br][bc]) * 0.5} m");
    }

    Directory.CreateDirectory(cartella);
    if (File.Exists(uscita)) File.Copy(uscita, uscita + $".backup_{DateTime.Now:HHmmss}", true);
    Prj2Writer.SaveToPrj2(uscita, lv, new Prj2Writer.Filter());

    var l2 = Prj2Loader.LoadFromPrj2(uscita, null, CancellationToken.None, new Prj2Loader.Settings());
    int orfani = l2.ExistingRooms.Sum(r => r.Portals.Count(p => p.FindOppositePortal(r) == null));
    int muriSenza = 0, muriTot = 0;
    foreach (var r in l2.ExistingRooms.Where(r => r.Properties.Type != RoomType.Water)) {
      r.BuildGeometry(false);
      for (int x = 1; x <= NX; x++) for (int z = 1; z <= NZ; z++)
        foreach (var kv in r.RoomGeometry.VertexRangeLookup) { }
    }
    foreach (var r in l2.ExistingRooms.Where(r => r.Properties.Type != RoomType.Water)) {
      var geo = r.RoomGeometry;
      foreach (var kv in geo.VertexRangeLookup) {
        var face = kv.Key.GetType().GetField("Face")?.GetValue(kv.Key) ?? kv.Key.GetType().GetProperty("Face")?.GetValue(kv.Key);
        var pos = kv.Key.GetType().GetField("Position")?.GetValue(kv.Key) ?? kv.Key.GetType().GetProperty("Position")?.GetValue(kv.Key);
        if (face == null || !face.ToString().StartsWith("Wall_")) continue;
        var p = (VectorInt2)pos; if (p.X < 1 || p.X > NX || p.Y < 1 || p.Y > NZ) continue;
        var vr = kv.Value; int st0 = (int)vr.GetType().GetField("Start").GetValue(vr);
        muriTot++; if (geo.TriangleTextureAreas[st0 / 3].Texture == null) muriSenza++;
      }
    }
    Console.WriteLine($"Muri interni: {muriTot}, senza texture: {muriSenza}");
    Console.WriteLine($"Salvato {uscita}");
    Console.WriteLine($"Verifica: {l2.ExistingRooms.Count} stanze ({l2.ExistingRooms.Count(r => r.Properties.Type == RoomType.Water)} di acqua), " +
      $"{l2.ExistingRooms.Sum(r => r.Portals.Count())} portali (senza gemello: {orfani}), luci {l2.ExistingRooms.Sum(r => r.Objects.OfType<LightInstance>().Count())}, " +
      $"giocatore {l2.ExistingRooms.Sum(r => r.Objects.OfType<MoveableInstance>().Count())}, wad ok {l2.Settings.Wads.All(w => w.LoadException == null)}, " +
      $"modelli {l2.Settings.ImportedGeometries.Count} ({l2.ExistingRooms.Sum(r => r.Objects.OfType<ImportedGeometryInstance>().Count())} istanze, errori {l2.Settings.ImportedGeometries.Count(x => x.LoadException != null)}), texture {l2.Settings.Textures.Count}, cartella gioco {l2.Settings.GameDirectory}, avvisi {avvisi}");
  }

  static LightInstance Sole(Vector3 pos) {
    var l = new LightInstance(LightType.Sun) { Color = new Vector3(1.0f, 0.74f, 0.48f), Intensity = 1.0f, RotationX = 22, RotationY = 150 }; // sole basso del tramonto
    l.Position = pos; return l;
  }

  static TextureArea Rettangolo(LevelTexture tex, float x0, float y0, float x1, float y1) => new TextureArea {
    Texture = tex, BlendMode = BlendMode.Normal,
    TexCoord0 = new Vector2(x0, y1), TexCoord1 = new Vector2(x0, y0), TexCoord2 = new Vector2(x1, y0), TexCoord3 = new Vector2(x1, y1),
    ParentArea = new Rectangle2(new Vector2(x0, y0), new Vector2(x1, y1)),
  };
  static TextureArea Area(LevelTexture tex, Tile t) {
    float x0 = ((int)t % 3) * T + 0.5f, y0 = ((int)t / 3) * T + 0.5f;
    return Rettangolo(tex, x0, y0, x0 + T - 1, y0 + T - 1);
  }
  static TextureArea Parete(LevelTexture tex, Striscia s, int click) {
    float x0 = (int)s * T + 0.5f, h = Math.Min(click * PX_CLICK, ALTEZZA_STRISCIA) - 1;
    return Rettangolo(tex, x0, 0.5f, x0 + T - 1, 0.5f + h);
  }

  // ---------- texture originali ----------
  static Color Varia(Random r, Color c, int n) { int d = r.Next(-n, n + 1); return Color.FromArgb(Math.Clamp(c.R + d, 0, 255), Math.Clamp(c.G + d, 0, 255), Math.Clamp(c.B + d, 0, 255)); }

  static void DisegnaPavimenti(string png) {
    var rnd = new Random(72100);
    using var bmp = new Bitmap(T * 3, T * 3, PixelFormat.Format32bppArgb);
    using var gr = Graphics.FromImage(bmp);
    void Riquadro(int i, Color c, int rumore, int h, int w, int sfalsa, Color fuga) {
      int ox = (i % 3) * T, oy = (i / 3) * T;
      for (int y = 0; y < T; y++) for (int x = 0; x < T; x++) {
        bool f = h > 0 && (y % h < 2 || (x + (y / h % 2) * sfalsa) % w < 2);
        bmp.SetPixel(ox + x, oy + y, f ? Varia(rnd, fuga, 4) : Varia(rnd, c, rumore));
      }
    }
    Riquadro(0, Color.FromArgb(176, 166, 146), 12, 32, 48, 24, Color.FromArgb(118, 110, 96));  // chianche
    Riquadro(1, Color.FromArgb(222, 204, 164), 9, 21, 40, 20, Color.FromArgb(178, 160, 124));  // pietra leccese
    Riquadro(2, Color.FromArgb(196, 182, 160), 7, 64, 64, 0, Color.FromArgb(150, 138, 120));   // terrazzo
    Riquadro(3, Color.FromArgb(194, 178, 128), 14, 0, 1, 0, Color.Black);                     // sabbia
    Riquadro(4, Color.FromArgb(214, 204, 184), 8, 128, 128, 0, Color.FromArgb(160, 150, 132)); // gradino
    Riquadro(5, Color.FromArgb(168, 160, 146), 10, 64, 32, 16, Color.FromArgb(120, 114, 104)); // banchina
    void Facciata(int i, Color intonaco, Color persiane) {
      Riquadro(i, intonaco, 7, 12, 42, 21, Color.FromArgb(intonaco.R - 22, intonaco.G - 22, intonaco.B - 22));
      int ox = (i % 3) * T, oy = (i / 3) * T;
      var cornice = new SolidBrush(Color.FromArgb(intonaco.R - 30, intonaco.G - 30, intonaco.B - 34));
      for (int y = oy; y < oy + T; y += 64) {
        gr.FillRectangle(cornice, ox, y + 58, T, 4);
        gr.FillRectangle(new SolidBrush(Color.FromArgb(52, 58, 60)), ox + 46, y + 12, 36, 38);
        gr.FillRectangle(new SolidBrush(persiane), ox + 36, y + 12, 10, 38);
        gr.FillRectangle(new SolidBrush(persiane), ox + 82, y + 12, 10, 38);
        gr.FillRectangle(cornice, ox + 40, y + 7, 48, 5);
      }
    }
    Facciata(6, Color.FromArgb(226, 196, 140), Color.FromArgb(70, 96, 80));
    Facciata(7, Color.FromArgb(200, 120, 98), Color.FromArgb(76, 104, 98));
    Riquadro(8, Color.FromArgb(214, 196, 158), 10, 22, 40, 20, Color.FromArgb(160, 144, 112));    // muro in conci
    bmp.Save(png, ImageFormat.Png);
  }

  // strisce verticali: ogni metro di parete prende 32 pixel, così piani e conci restano in scala
  static void DisegnaPareti(string png) {
    var rnd = new Random(1611);
    using var bmp = new Bitmap(T * 3, ALTEZZA_STRISCIA, PixelFormat.Format32bppArgb);
    using var gr = Graphics.FromImage(bmp);
    void Fondo(int col, Color c, int rumore) { for (int y = 0; y < ALTEZZA_STRISCIA; y++) for (int x = 0; x < T; x++) bmp.SetPixel(col * T + x, y, Varia(rnd, c, rumore)); }
    void Conci(int col, int h, int w, Color fuga) {
      for (int y = 0; y < ALTEZZA_STRISCIA; y++) for (int x = 0; x < T; x++)
        if (y % h < 1 || (x + (y / h % 2) * (w / 2)) % w < 1) bmp.SetPixel(col * T + x, y, Varia(rnd, fuga, 5));
    }
    void Facciata(int col, Color intonaco, Color persiane) {
      Fondo(col, intonaco, 7);
      Conci(col, 12, 42, Color.FromArgb(intonaco.R - 22, intonaco.G - 22, intonaco.B - 22));
      int ox = col * T, piano = 112; // 3,5 m per piano
      var cornice = new SolidBrush(Color.FromArgb(intonaco.R - 30, intonaco.G - 30, intonaco.B - 34));
      for (int y = 0; y < ALTEZZA_STRISCIA; y += piano) {
        gr.FillRectangle(cornice, ox, y + piano - 8, T, 6);                                            // marcapiano
        gr.FillRectangle(new SolidBrush(Color.FromArgb(52, 58, 60)), ox + 40, y + 22, 48, 66);        // vano finestra
        gr.FillRectangle(new SolidBrush(persiane), ox + 26, y + 22, 14, 66);                           // persiana sx
        gr.FillRectangle(new SolidBrush(persiane), ox + 88, y + 22, 14, 66);                           // persiana dx
        gr.FillRectangle(cornice, ox + 34, y + 14, 60, 8);                                             // cornice superiore
        gr.FillRectangle(new SolidBrush(Color.FromArgb(70, 66, 62)), ox + 30, y + 88, 68, 4);          // balcone
        for (int b = ox + 32; b < ox + 98; b += 6) gr.FillRectangle(new SolidBrush(Color.FromArgb(60, 56, 52)), b, y + 74, 2, 14); // ringhiera
      }
    }
    Facciata(0, Color.FromArgb(226, 196, 140), Color.FromArgb(70, 96, 80));   // ocra, persiane verdi
    Facciata(1, Color.FromArgb(200, 120, 98), Color.FromArgb(76, 104, 98));   // rosa/rosso brindisino
    Fondo(2, Color.FromArgb(214, 196, 158), 10);                              // pietra
    Conci(2, 11, 40, Color.FromArgb(160, 144, 112));
    bmp.Save(png, ImageFormat.Png);
  }

  static IEnumerable<RectangleInt2> Rettangoli(Func<int, int, bool> pieno) {
    var usato = new bool[LX, LZ];
    for (int z = 1; z <= NZ; z++) for (int x = 1; x <= NX; x++) {
      if (usato[x, z] || !pieno(x, z)) continue;
      int x1 = x; while (x1 + 1 <= NX && pieno(x1 + 1, z) && !usato[x1 + 1, z]) x1++;
      int z1 = z; while (z1 + 1 <= NZ && Enumerable.Range(x, x1 - x + 1).All(xx => pieno(xx, z1 + 1) && !usato[xx, z1 + 1])) z1++;
      for (int xx = x; xx <= x1; xx++) for (int zz = z; zz <= z1; zz++) usato[xx, zz] = true;
      yield return new RectangleInt2(x, z, x1, z1);
    }
  }
}
