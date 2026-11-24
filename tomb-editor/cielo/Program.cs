// Crea brindisi_cielo.wad2: orizzonte con una sola sfumatura di tramonto, senza ripetizioni, chiuso in alto.
// La forma di partenza è il cilindro HORIZON del wad ufficiale di Tomb Engine; l'immagine è dipinta qui (originale).
// Uso: cielo <TombEngine.wad2> <uscita.wad2>
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Imaging; using System.IO; using System.Linq;
using System.Numerics; using System.Reflection;
using TombLib.Utils; using TombLib.Wad;

AppDomain.CurrentDomain.AssemblyResolve += (s, e) => { var p = Path.Combine(@"C:\Tomb Editor", new AssemblyName(e.Name).Name + ".dll"); return File.Exists(p) ? Assembly.LoadFrom(p) : null; };
AppDomain.CurrentDomain.AssemblyLoad += (s, e) => {
  if (e.LoadedAssembly.GetName().Name == "Blake3")
    System.Runtime.InteropServices.NativeLibrary.SetDllImportResolver(e.LoadedAssembly, (n, a, p) =>
      n.Contains("blake3") ? System.Runtime.InteropServices.NativeLibrary.Load(@"C:\Tomb Editor\Runtimes\win-x64\native\blake3_dotnet.dll") : IntPtr.Zero);
};
Cielo.Esegui(args[0], args[1]);

static class Cielo {
  const int H = 64;            // altezza dell'immagine (una riga = un tono della sfumatura)
  const int RIGA_BORDO = 16;   // riga del bordo alto del cilindro; sopra c'è la cupola (righe 0..16)

  // sfumatura del tramonto: t = 0 zenit, 1 sotto l'orizzonte
  static Color Tono(double t) {
    (double t, Color c)[] tappe = {
      (0.00, Color.FromArgb(56, 52, 112)),   // blu-violetto allo zenit
      (0.22, Color.FromArgb(176, 98, 108)),  // rosa-malva
      (0.36, Color.FromArgb(232, 128, 74)),  // arancio
      (0.46, Color.FromArgb(255, 198, 96)),  // oro all'altezza degli occhi
      (0.62, Color.FromArgb(236, 150, 82)),
      (1.00, Color.FromArgb(178, 108, 70)),  // sotto l'orizzonte, dietro i palazzi
    };
    for (int i = 0; i < tappe.Length - 1; i++)
      if (t <= tappe[i + 1].t) {
        double k = (t - tappe[i].t) / (tappe[i + 1].t - tappe[i].t);
        var a = tappe[i].c; var b = tappe[i + 1].c;
        return Color.FromArgb((int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k));
      }
    return tappe[^1].c;
  }

  public static void Esegui(string sorgente, string uscita) {
    var src = Wad2.ImportFromFile(sorgente, false, null, false);
    var chiave = src.Moveables.Keys.First(k => k.TypeId == 1350); // HORIZON
    var mov = src.Moveables[chiave];

    using var bmp = new Bitmap(H, H, PixelFormat.Format32bppArgb);
    for (int y = 0; y < H; y++) { var c = Tono((double)y / (H - 1)); for (int x = 0; x < H; x++) bmp.SetPixel(x, y, c); }
    var tex = new WadTexture(ImageC.FromSystemDrawingImage(bmp));

    foreach (var mesh in mov.Meshes) {
      float yAlto = mesh.VertexPositions.Max(p => p.Y), yBasso = mesh.VertexPositions.Min(p => p.Y); // nel wad Y va verso l'alto (verificato in gioco)
      float Riga(Vector3 p) => RIGA_BORDO + (H - 1 - RIGA_BORDO) * (p.Y - yAlto) / (yBasso - yAlto);
      float Col(Vector3 p) => 4 + 56 * (float)((Math.Atan2(p.Z, p.X) + Math.PI) / (2 * Math.PI));
      Vector2 UV(int i) { var p = mesh.VertexPositions[i]; return new Vector2(Col(p), Riga(p)); }

      // 1) un'unica sfumatura su tutto il cilindro, in base all'altezza vera di ogni vertice
      for (int k = 0; k < mesh.Polys.Count; k++) {
        var poly = mesh.Polys[k];
        var t = poly.Texture; t.Texture = tex;
        t.TexCoord0 = UV(poly.Index0); t.TexCoord1 = UV(poly.Index1); t.TexCoord2 = UV(poly.Index2);
        t.TexCoord3 = poly.IsTriangle ? t.TexCoord2 : UV(poly.Index3);
        poly.Texture = t; mesh.Polys[k] = poly;
      }

      // 2) cupola: cono dal bordo alto fino allo zenit
      var anello = mesh.VertexPositions.Select((p, i) => (p, i)).Where(v => Math.Abs(v.p.Y - yAlto) < 1).OrderBy(v => Math.Atan2(v.p.Z, v.p.X)).ToList();
      float raggio = (float)anello.Average(v => Math.Sqrt(v.p.X * v.p.X + v.p.Z * v.p.Z));
      int ic = mesh.VertexPositions.Count;
      mesh.VertexPositions.Add(new Vector3(0, yAlto + raggio * 0.9f, 0)); // zenit, sopra il bordo
      if (mesh.VertexNormals.Count > 0) mesh.VertexNormals.Add(new Vector3(0, 1, 0));
      if (mesh.VertexColors.Count > 0) mesh.VertexColors.Add(Vector3.One);
      if (mesh.VertexWeights.Count > 0) mesh.VertexWeights.Add(mesh.VertexWeights[0]);
      if (mesh.VertexAttributes.Count > 0) mesh.VertexAttributes.Add(mesh.VertexAttributes[0]);
      for (int k = 0; k < anello.Count; k++) {
        int a = anello[k].i, b = anello[(k + 1) % anello.Count].i;
        var ta = UV(a); var tb = UV(b); if (tb.X < ta.X) tb.X = ta.X + 3; // cucitura
        var poly = new WadPolygon { Shape = WadPolygonShape.Triangle, Index0 = ic, Index1 = a, Index2 = b, Index3 = b };
        poly.Texture = new TextureArea { Texture = tex, TexCoord0 = new Vector2((ta.X + tb.X) / 2, 0.5f), TexCoord1 = ta, TexCoord2 = tb, TexCoord3 = tb, DoubleSided = true };
        mesh.Polys.Add(poly);
        var rovescio = poly; rovescio.Index1 = b; rovescio.Index2 = a; rovescio.Index3 = a;          // stessa faccia nel verso opposto
        var tr = rovescio.Texture; tr.TexCoord1 = tb; tr.TexCoord2 = ta; tr.TexCoord3 = ta; rovescio.Texture = tr;
        mesh.Polys.Add(rovescio);
      }
      Console.WriteLine($"Cilindro: Y da {yAlto} a {yBasso}, raggio {raggio:F0}; cupola di {anello.Count} triangoli, zenit a Y {yAlto + raggio * 0.9f:F0}");
    }
    var wad = new Wad2 { GameVersion = src.GameVersion };
    wad.Moveables.Add(chiave, mov);
    Wad2Writer.SaveToFile(wad, uscita);
    bmp.Save(Path.ChangeExtension(uscita, ".png"), ImageFormat.Png);
    Console.WriteLine($"Salvato {uscita}");
  }
}
