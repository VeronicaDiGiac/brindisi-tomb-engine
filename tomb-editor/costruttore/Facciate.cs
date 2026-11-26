// Kit di facciate in 3D (originale): un modello per stanza con tutte le facciate dei suoi edifici,
// in coordinate locali della stanza (unità di gioco, 1 m = 435), Y in alto, +Z = nord. In uscita si scrive -Z
// (Tomb Editor inverte Z all'import). Ogni facciata sta sul bordo tra un edificio e un settore più basso.
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Imaging; using System.IO; using System.Numerics;

static class Facciate {
  const float M = 435f, W = 1024f;
  public record Bordo(int x, int z, int dx, int dz, float y0, float y1, int variante, int indice);

  // regioni dell'atlante 4x4 (riquadri da 64 px)
  enum R { Ocra, Rosa, Pietra, Vetro, Persiana, Ferro, Legno, Cornice, Bianco }

  class Mesh {
    public List<Vector3> V = new(); public List<Vector2> T = new(); public List<int[]> F = new();
    Vector3 o, t, n; // origine, tangente lungo il muro, normale verso l'esterno (t × su = n)
    public void Telaio(Vector3 origine, Vector3 tangente, Vector3 normale) { o = origine; t = tangente; n = normale; }
    Vector3 P(float u, float y, float d) => o + t * u + Vector3.UnitY * y + n * d;
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, R r) {
      int i = V.Count; V.AddRange(new[] { a, b, c, d });
      float rx = ((int)r % 4) * 0.25f + 0.004f, ry = ((int)r / 4) * 0.25f + 0.004f, k = 0.242f;
      int j = T.Count; T.AddRange(new[] { new Vector2(rx, ry), new Vector2(rx + k, ry), new Vector2(rx + k, ry + k), new Vector2(rx, ry + k) });
      F.Add(new[] { i, i + 1, i + 2, i + 3, j, j + 1, j + 2, j + 3 });
    }
    // pannello piatto parallelo al muro, alla distanza d, visto dall'esterno
    public void Pannello(float u0, float u1, float y0, float y1, float d, R r) => Quad(P(u0, y0, d), P(u1, y0, d), P(u1, y1, d), P(u0, y1, d), r);
    // scatola che sporge dal muro tra d0 e d1 (fronte, sopra, sotto, fianchi)
    public void Scatola(float u0, float u1, float y0, float y1, float d0, float d1, R r) {
      Quad(P(u0, y0, d1), P(u1, y0, d1), P(u1, y1, d1), P(u0, y1, d1), r);   // fronte
      Quad(P(u0, y1, d0), P(u0, y1, d1), P(u1, y1, d1), P(u1, y1, d0), r);   // sopra
      Quad(P(u0, y0, d1), P(u0, y0, d0), P(u1, y0, d0), P(u1, y0, d1), r);   // sotto
      Quad(P(u1, y0, d1), P(u1, y0, d0), P(u1, y1, d0), P(u1, y1, d1), r);   // fianco destro
      Quad(P(u0, y0, d0), P(u0, y0, d1), P(u0, y1, d1), P(u0, y1, d0), r);   // fianco sinistro
    }
  }

  public static int Scrivi(List<Bordo> bordi, string obj, Vector3 origine) {
    var m = new Mesh();
    foreach (var b in bordi) {
      // telaio del bordo: t × su = n
      Vector3 n = new(b.dx, 0, b.dz), t, o;
      if (b.dz == 1) { t = Vector3.UnitX; o = new(b.x * W, 0, (b.z + 1) * W); }
      else if (b.dz == -1) { t = -Vector3.UnitX; o = new((b.x + 1) * W, 0, b.z * W); }
      else if (b.dx == 1) { t = -Vector3.UnitZ; o = new((b.x + 1) * W, 0, (b.z + 1) * W); }
      else { t = Vector3.UnitZ; o = new(b.x * W, 0, b.z * W); }
      m.Telaio(o, t, n);
      R intonaco = b.variante == 1 ? R.Rosa : b.variante == 2 ? R.Bianco : R.Ocra;
      float h = b.y1 - b.y0, c = W / 2;
      const float D = 30f; // distacco del pannello dal muro della stanza (abbastanza da evitare lo sfarfallio)
      float terra = 4.5f * M, piano = 3.5f * M;

      if (h < terra) { // corpo basso: pannello e una finestrella
        m.Pannello(0, W, b.y0, b.y1, D, intonaco);
        if (h > 1.6f * M) { m.Pannello(c - 0.4f * M, c + 0.4f * M, b.y0 + h * 0.35f, b.y0 + h * 0.35f + 0.8f * M, D + 20, R.Vetro); }
        m.Scatola(0, W, b.y1 - 0.25f * M, b.y1, D, D + 0.15f * M, R.Cornice);
        continue;
      }
      // piano terra: portone (una campata su tre) o finestra con cornice
      m.Pannello(0, W, b.y0, b.y0 + terra, D, intonaco);
      bool campataPiena = b.indice % 2 == 1; // una campata su due senza aperture: facciata più calma
      if (b.indice % 4 == 0) {
        float l = 1.4f * M, a = 3.1f * M;
        m.Pannello(c - l / 2, c + l / 2, b.y0, b.y0 + a, D + 20, R.Legno);
        m.Scatola(c - l / 2 - 0.25f * M, c - l / 2, b.y0, b.y0 + a, D, D + 0.12f * M, R.Pietra);
        m.Scatola(c + l / 2, c + l / 2 + 0.25f * M, b.y0, b.y0 + a, D, D + 0.12f * M, R.Pietra);
        m.Scatola(c - l / 2 - 0.25f * M, c + l / 2 + 0.25f * M, b.y0 + a, b.y0 + a + 0.35f * M, D, D + 0.15f * M, R.Pietra);
      } else if (!campataPiena) {
        float y = b.y0 + 1.2f * M;
        m.Pannello(c - 0.55f * M, c + 0.55f * M, y, y + 1.8f * M, D + 20, R.Vetro);
        m.Scatola(c - 0.65f * M, c + 0.65f * M, y - 0.12f * M, y, D, D + 0.12f * M, R.Pietra);
        m.Scatola(c - 0.65f * M, c + 0.65f * M, y + 1.8f * M, y + 1.95f * M, D, D + 0.12f * M, R.Pietra);
      }
      m.Scatola(0, W, b.y0 + terra - 0.2f * M, b.y0 + terra, D, D + 0.18f * M, R.Cornice); // marcapiano
      // piani superiori
      int piani = (int)Math.Floor((h - terra - 0.6f * M) / piano);
      float yPiano = b.y0 + terra;
      for (int p = 0; p < piani; p++, yPiano += piano) {
        m.Pannello(0, W, yPiano, yPiano + piano, D, intonaco);
        if (campataPiena) { m.Scatola(0, W, yPiano + piano - 0.12f * M, yPiano + piano, D, D + 0.1f * M, R.Cornice); continue; }
        float yf = yPiano + 0.75f * M, lf = 1.1f * M, af = 1.9f * M;
        m.Pannello(c - lf / 2, c + lf / 2, yf, yf + af, D + 20, R.Vetro);                                         // vetro
        m.Scatola(c - lf / 2 - 0.5f * M, c - lf / 2, yf, yf + af, D + 20, D + 46, R.Persiana);                       // persiana sx
        m.Scatola(c + lf / 2, c + lf / 2 + 0.5f * M, yf, yf + af, D + 20, D + 46, R.Persiana);                       // persiana dx
        m.Scatola(c - lf / 2 - 0.1f * M, c + lf / 2 + 0.1f * M, yf + af, yf + af + 0.18f * M, D, D + 0.14f * M, R.Pietra); // architrave
        bool balcone = p == 0; // balconi solo al piano nobile
        if (balcone) {
          float yb = yPiano + 0.6f * M;
          m.Scatola(c - 0.95f * M, c + 0.95f * M, yb - 0.12f * M, yb, D, D + 0.75f * M, R.Pietra);              // lastra
          m.Scatola(c - 0.95f * M, c + 0.95f * M, yb + 0.9f * M, yb + 0.96f * M, D + 0.68f * M, D + 0.75f * M, R.Ferro); // corrimano
          m.Pannello(c - 0.95f * M, c + 0.95f * M, yb, yb + 0.9f * M, D + 0.72f * M, R.Ferro);                   // ringhiera
        } else {
          m.Scatola(c - lf / 2 - 0.1f * M, c + lf / 2 + 0.1f * M, yf - 0.1f * M, yf, D, D + 0.16f * M, R.Pietra); // davanzale
        }
        m.Scatola(0, W, yPiano + piano - 0.12f * M, yPiano + piano, D, D + 0.1f * M, R.Cornice);                // marcapiano
      }
      // fascia sopra l'ultimo piano e cornicione
      if (yPiano < b.y1) m.Pannello(0, W, yPiano, b.y1, D, intonaco);
      m.Scatola(0, W, b.y1 - 0.35f * M, b.y1, D, D + 0.35f * M, R.Cornice);
    }

    using var w = new StreamWriter(obj);
    var mtl = Path.ChangeExtension(obj, ".mtl");
    File.WriteAllText(mtl, "newmtl facciate\nKd 1 1 1\nmap_Kd facciate.png\n");
    w.WriteLine("mtllib " + Path.GetFileName(mtl));
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    foreach (var v0 in m.V) { var v = v0 - origine; w.WriteLine(string.Format(ci, "v {0:F1} {1:F1} {2:F1}", v.X, v.Y, -v.Z)); }
    foreach (var t in m.T) w.WriteLine(string.Format(ci, "vt {0:F4} {1:F4}", t.X, 1f - t.Y)); // OBJ: V dal basso
    w.WriteLine("usemtl facciate");
    foreach (var f in m.F) w.WriteLine($"f {f[0] + 1}/{f[4] + 1} {f[1] + 1}/{f[5] + 1} {f[2] + 1}/{f[6] + 1} {f[3] + 1}/{f[7] + 1}");
    return m.F.Count;
  }

  public static void DisegnaAtlante(string png) {
    var rnd = new Random(7201);
    using var bmp = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
    using (var g = Graphics.FromImage(bmp)) g.Clear(Color.FromArgb(255, 228, 198, 142)); // niente zone trasparenti
    void Regione(R r, Color c, int rumore, Action<int, int, Action<Color>> extra = null) {
      int ox = ((int)r % 4) * 64, oy = ((int)r / 4) * 64;
      for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) {
        int d = rnd.Next(-rumore, rumore + 1);
        var col = Color.FromArgb(Math.Clamp(c.R + d, 0, 255), Math.Clamp(c.G + d, 0, 255), Math.Clamp(c.B + d, 0, 255));
        bool cambiato = false;
        extra?.Invoke(x, y, cc => { col = cc; cambiato = true; });
        bmp.SetPixel(ox + x, oy + y, col);
      }
    }
    Regione(R.Ocra, Color.FromArgb(228, 198, 142), 7);
    Regione(R.Rosa, Color.FromArgb(202, 122, 100), 7);
    Regione(R.Pietra, Color.FromArgb(226, 214, 186), 6);
    Regione(R.Vetro, Color.FromArgb(48, 56, 60), 5, (x, y, s) => { if (x == 31 || x == 32 || y == 22 || y == 44) s(Color.FromArgb(200, 196, 186)); });
    Regione(R.Persiana, Color.FromArgb(66, 98, 78), 5, (x, y, s) => { if (y % 6 < 2) s(Color.FromArgb(46, 72, 56)); });
    Regione(R.Ferro, Color.FromArgb(52, 50, 48), 4, (x, y, s) => { if (x % 8 < 5 && y > 4 && y < 60) s(Color.FromArgb(150, 140, 120)); });
    Regione(R.Legno, Color.FromArgb(104, 68, 42), 8, (x, y, s) => { if (x % 16 < 2 || y % 21 < 2) s(Color.FromArgb(70, 44, 26)); });
    Regione(R.Cornice, Color.FromArgb(214, 200, 168), 5, (x, y, s) => { if (y < 4) s(Color.FromArgb(238, 228, 204)); });
    Regione(R.Bianco, Color.FromArgb(238, 236, 230), 5);
    bmp.Save(png, ImageFormat.Png);
  }
}
