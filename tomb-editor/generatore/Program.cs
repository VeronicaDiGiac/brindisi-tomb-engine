// Genera un livello Tomb Editor (.prj2) dalla griglia di Brindisi.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using System.Text.Json;
using TombLib; using TombLib.LevelData; using TombLib.LevelData.IO; using TombLib.LevelData.SectorEnums;
AppDomain.CurrentDomain.AssemblyResolve += (s, e) => { var p = Path.Combine(@"C:\Tomb Editor", new AssemblyName(e.Name).Name + ".dll"); return File.Exists(p) ? Assembly.LoadFrom(p) : null; };
Environment.SetEnvironmentVariable("PATH", @"C:\Tomb Editor\Runtimes\win-x64
ative;" + Environment.GetEnvironmentVariable("PATH"));
if (args[0] == "verifica") Generatore.Verifica(args[1]); else Generatore.Esegui(args);

static class Generatore {
  const int CLICK = 256, INTERNI = 20, LATO_STANZA = INTERNI + 2, PROFONDITA_ACQUA = 8, MARGINE_SOFFITTO = 12;

  public static void Esegui(string[] args) {
    var g = JsonDocument.Parse(File.ReadAllText(args[0])).RootElement;
    int lato = g.GetProperty("lato").GetInt32();
    var settori = g.GetProperty("settori").EnumerateArray().Select(r => r.EnumerateArray().Select(s => (t: s.GetProperty("t").GetString(), k: s.GetProperty("k").GetInt32())).ToArray()).ToArray();
    int nStanze = (lato + INTERNI - 1) / INTERNI;

    var lv = Level.CreateSimpleLevel(TRVersion.Game.TombEngine);
    lv.DeleteRoom(lv.Rooms[0]);
    // il wad si collega in Tomb Editor

    var terra = new Room[nStanze, nStanze]; var acqua = new Room[nStanze, nStanze];
    // cella globale per (stanza, settore locale); null se fuori griglia
    (string t, int k)? Cella(int sr, int sc, int x, int z) {
      int c = sc * INTERNI + (x - 1), r = sr * INTERNI + (INTERNI - z);
      return (c >= 0 && r >= 0 && c < lato && r < lato) ? settori[r][c] : null;
    }

    for (int sr = 0; sr < nStanze; sr++) for (int sc = 0; sc < nStanze; sc++) {
      string nome = $"{(char)('A' + sr)}{sc + 1}";
      int maxK = 0; bool haMare = false;
      for (int x = 1; x <= INTERNI; x++) for (int z = 1; z <= INTERNI; z++) { var c = Cella(sr, sc, x, z); if (c == null) continue; maxK = Math.Max(maxK, c.Value.k); haMare |= c.Value.t == "m"; }
      int soffitto = (maxK + MARGINE_SOFFITTO) * CLICK;
      var st = new Room(lv, LATO_STANZA, LATO_STANZA, lv.Settings.DefaultAmbientLight, "Brindisi " + nome, soffitto);
      st.Position = new VectorInt3(sc * INTERNI, 0, (nStanze - 1 - sr) * INTERNI);
      st.Properties.FlagOutside = true; st.Properties.FlagHorizon = true;
      for (int x = 1; x <= INTERNI; x++) for (int z = 1; z <= INTERNI; z++) {
        var s = st.Sectors[x, z]; var c = Cella(sr, sc, x, z);
        if (c == null) { s.Type = SectorType.Wall; continue; }
        int h = c.Value.t == "m" ? 0 : c.Value.k * CLICK;
        s.Floor.XnZp = s.Floor.XpZp = s.Floor.XpZn = s.Floor.XnZn = h;
        s.Ceiling.XnZp = s.Ceiling.XpZp = s.Ceiling.XpZn = s.Ceiling.XnZn = soffitto;
      }
      lv.AssignRoomToFree(st); terra[sr, sc] = st;

      if (haMare) {
        var w = new Room(lv, LATO_STANZA, LATO_STANZA, lv.Settings.DefaultAmbientLight, "Mare " + nome, 0);
        w.Position = new VectorInt3(sc * INTERNI, -PROFONDITA_ACQUA * CLICK, (nStanze - 1 - sr) * INTERNI);
        w.Properties.Type = RoomType.Water;
        for (int x = 1; x <= INTERNI; x++) for (int z = 1; z <= INTERNI; z++) {
          var s = w.Sectors[x, z]; var c = Cella(sr, sc, x, z);
          if (c?.t != "m") { s.Type = SectorType.Wall; continue; }
          s.Floor.XnZp = s.Floor.XpZp = s.Floor.XpZn = s.Floor.XnZn = 0;
          s.Ceiling.XnZp = s.Ceiling.XpZp = s.Ceiling.XpZn = s.Ceiling.XnZn = PROFONDITA_ACQUA * CLICK;
        }
        lv.AssignRoomToFree(w); acqua[sr, sc] = w;
        // portali verticali: rettangoli di mare (strisce per riga, unite se identiche)
        foreach (var rect in Rettangoli((x, z) => Cella(sr, sc, x, z)?.t == "m"))
          st.AddObject(lv, new PortalInstance(rect, PortalDirection.Floor, w));
      }
    }

    int portali = 0;
    void Collega(Room a, Room b, bool est) {
      if (a == null || b == null) return;
      var area = est ? new RectangleInt2(LATO_STANZA - 1, 1, LATO_STANZA - 1, INTERNI) : new RectangleInt2(1, LATO_STANZA - 1, INTERNI, LATO_STANZA - 1);
      try { a.AddObject(lv, new PortalInstance(area, est ? PortalDirection.WallPositiveX : PortalDirection.WallPositiveZ, b)); portali++; }
      catch (Exception ex) { Console.WriteLine($"Avviso portale {a.Name}->{b.Name}: {ex.Message.Split('\n')[0]}"); }
    }
    for (int sr = 0; sr < nStanze; sr++) for (int sc = 0; sc < nStanze; sc++) {
      if (sc + 1 < nStanze) { Collega(terra[sr, sc], terra[sr, sc + 1], true); Collega(acqua[sr, sc], acqua[sr, sc + 1], true); }
      if (sr > 0) { Collega(terra[sr, sc], terra[sr - 1, sc], false); Collega(acqua[sr, sc], acqua[sr - 1, sc], false); }
    }

    var uscita = Path.GetFullPath(args[1]);
    Directory.CreateDirectory(Path.GetDirectoryName(uscita));
    Prj2Writer.SaveToPrj2(uscita, lv, new Prj2Writer.Filter());

    // verifica: ricarico con il lettore di Tomb Editor
    var l2 = Prj2Loader.LoadFromPrj2(uscita, null, System.Threading.CancellationToken.None, new Prj2Loader.Settings());
    var invalidi = l2.ExistingRooms.SelectMany(r => r.Portals.Where(p => p.FindOppositePortal(r) == null).Select(p => r.Name)).ToList();
    Console.WriteLine($"Salvato {uscita}");
    Console.WriteLine($"Ricaricato: {l2.ExistingRooms.Count} stanze ({l2.ExistingRooms.Count(r => r.Properties.Type == RoomType.Water)} d'acqua), " +
      $"{l2.ExistingRooms.Sum(r => r.Portals.Count())} portali, non validi: {invalidi.Count}, wad: {l2.Settings.Wads.Count}");
    var w0 = l2.ExistingRooms.FirstOrDefault(r => r.Properties.Type == RoomType.Water);
    if (w0 != null) Console.WriteLine($"Esempio {w0.Name}: WorldPos {w0.WorldPos}");
  }

  public static void Verifica(string f) {
    var t0 = DateTime.Now;
    Console.WriteLine("carico..."); Console.Out.Flush();
    var l2 = Prj2Loader.LoadFromPrj2(f, null, System.Threading.CancellationToken.None, new Prj2Loader.Settings());
    Console.WriteLine($"caricato in {(DateTime.Now - t0).TotalSeconds:F0}s");
    var invalidi = l2.ExistingRooms.SelectMany(r => r.Portals.Where(p => p.FindOppositePortal(r) == null).Select(p => r.Name)).ToList();
    Console.WriteLine($"{l2.ExistingRooms.Count} stanze ({l2.ExistingRooms.Count(r => r.Properties.Type == RoomType.Water)} d'acqua), {l2.ExistingRooms.Sum(r => r.Portals.Count())} portali, non validi {invalidi.Count}, wad {l2.Settings.Wads.Count}");
    foreach (var r in l2.ExistingRooms.Take(3)) Console.WriteLine($"  {r.Name} pos {r.Position} world {r.WorldPos} max {r.Sectors.Cast<Sector>().Max(s => s.Floor.XnZp)}");
    var w = l2.ExistingRooms.FirstOrDefault(r => r.Properties.Type == RoomType.Water); if (w != null) Console.WriteLine($"  {w.Name} pos {w.Position} world {w.WorldPos}");
  }

  static IEnumerable<RectangleInt2> Rettangoli(Func<int, int, bool> pieno) {
    var usato = new bool[LATO_STANZA, LATO_STANZA];
    for (int z = 1; z <= INTERNI; z++) for (int x = 1; x <= INTERNI; x++) {
      if (usato[x, z] || !pieno(x, z)) continue;
      int x1 = x; while (x1 + 1 <= INTERNI && pieno(x1 + 1, z) && !usato[x1 + 1, z]) x1++;
      int z1 = z;
      while (z1 + 1 <= INTERNI && Enumerable.Range(x, x1 - x + 1).All(xx => pieno(xx, z1 + 1) && !usato[xx, z1 + 1])) z1++;
      for (int xx = x; xx <= x1; xx++) for (int zz = z; zz <= z1; zz++) usato[xx, zz] = true;
      yield return new RectangleInt2(x, z, x1, z1);
    }
  }
}

