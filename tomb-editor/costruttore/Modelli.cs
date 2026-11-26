// Modelli low poly originali (architettura), origine in basso al centro, Y verso l'alto.
// Scala: Lara è alta 762 unità, quindi 1 m = 435 unità (1 settore = 1024 = 2,35 m; 1 click = 256 = 0,59 m).
// Tomb Editor all'import inverte l'asse nord-sud (Z): in uscita scriviamo -Z, così il modello arriva orientato
// come lo descriviamo qui (+Z = nord). Le due inversioni si annullano anche sul verso delle facce.
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Imaging; using System.IO; using System.Numerics;

static class Modelli {
  public const float METRO = 435f;

  class Mesh {
    readonly float s;
    public Mesh(float scala) { s = scala; }
    public List<Vector3> V = new(); public List<Vector2> T = new(); public List<int[]> F = new();
    public List<float> Luce = new();
    public bool Ombreggia; // se vero, ogni vertice riceve un valore di luce calcolato qui
    public float? LuceForzata; // se impostata, le facce aggiunte ora prendono questo valore (es. fondo scuro di un arco)
    public float Contrasto = 0.68f, Base = 0.42f, Scala = 1f; // luce = (Base + Contrasto * sole) * Scala
    static readonly Vector3 Sole = Vector3.Normalize(new Vector3(-0.55f, 0.42f, -0.72f)); // sole basso da sud-ovest
    void Colora(Vector3 a, Vector3 b, Vector3 d, params Vector3[] punti) {
      var n = Vector3.Cross(b - a, d - a); n = n.LengthSquared() > 0 ? Vector3.Normalize(n) : Vector3.UnitY;
      float diretta = Math.Max(0, Vector3.Dot(n, Sole));
      if (LuceForzata.HasValue) { foreach (var _ in punti) Luce.Add(LuceForzata.Value); return; }
      foreach (var p in punti) {
        float contatto = p.Y < 1.2f ? 0.72f + 0.28f * Math.Clamp(p.Y / 1.2f, 0, 1) : 1f;   // base più scura
        if (n.Y < -0.5f) contatto *= 0.7f;                                                  // facce rivolte in basso
        Luce.Add(Math.Clamp((Base + Contrasto * diretta) * contatto * Scala, 0.12f, 1.1f));
      }
    }
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) {
      if (Corteccia) { QuadUV(a, b, c, d, 0.82f, 0.05f, 0.97f, 0.95f); return; }
      if (Ombreggia) Colora(a, b, d, a, b, c, d);
      int i = V.Count; V.AddRange(new[] { a * s, b * s, c * s, d * s });
      int t = T.Count; T.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
      F.Add(new[] { i, i + 1, i + 2, i + 3, t, t + 1, t + 2, t + 3 });
    }
    public bool Corteccia; // se vero, Quad usa la striscia di corteccia a destra dell'immagine
    public void QuadUV(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u0, float v0, float u1, float v1) {
      if (Ombreggia) Colora(a, b, d, a, b, c, d);
      int i = V.Count; V.AddRange(new[] { a * s, b * s, c * s, d * s });
      int t = T.Count; T.AddRange(new[] { new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1) });
      F.Add(new[] { i, i + 1, i + 2, i + 3, t, t + 1, t + 2, t + 3 });
    }
    // scatola con una regione (4x4) dell'atlante dell'arredo
    public void BoxR(float x0, float y0, float z0, float x1, float y1, float z1, int r) {
      float u0 = (r % 4) * 0.25f + 0.02f, v0 = 1 - ((r / 4) * 0.25f + 0.23f), u1 = u0 + 0.21f, v1 = v0 + 0.21f; // V dal basso (OBJ)
      QuadUV(new(x0, y1, z0), new(x0, y1, z1), new(x1, y1, z1), new(x1, y1, z0), u0, v0, u1, v1);
      QuadUV(new(x0, y0, z1), new(x0, y0, z0), new(x1, y0, z0), new(x1, y0, z1), u0, v0, u1, v1);
      QuadUV(new(x0, y0, z1), new(x1, y0, z1), new(x1, y1, z1), new(x0, y1, z1), u0, v0, u1, v1);
      QuadUV(new(x1, y0, z0), new(x0, y0, z0), new(x0, y1, z0), new(x1, y1, z0), u0, v0, u1, v1);
      QuadUV(new(x1, y0, z1), new(x1, y0, z0), new(x1, y1, z0), new(x1, y1, z1), u0, v0, u1, v1);
      QuadUV(new(x0, y0, z0), new(x0, y0, z1), new(x0, y1, z1), new(x0, y1, z0), u0, v0, u1, v1);
    }
    // ombrellone: tetto a piramide quadrata, visibile sopra e sotto
    public void Ombrellone(float cx, float cz, float lato, float yBordo, float yCima, int r) {
      float h = lato / 2, u0 = (r % 4) * 0.25f + 0.02f, v0 = 1 - ((r / 4) * 0.25f + 0.23f), u1 = u0 + 0.21f, v1 = v0 + 0.21f;
      var c = new Vector3(cx, yCima, cz);
      var p = new[] { new Vector3(cx - h, yBordo, cz - h), new Vector3(cx + h, yBordo, cz - h), new Vector3(cx + h, yBordo, cz + h), new Vector3(cx - h, yBordo, cz + h) };
      for (int i = 0; i < 4; i++) {
        var a = p[i]; var b = p[(i + 1) % 4];
        QuadUV(a, b, c, c, u0, v0, u1, v1);   // fuori
        QuadUV(b, a, c, c, u0, v0, u1, v1);   // dentro (visto da sotto)
      }
      BoxR(cx - 0.03f, 0f, cz - 0.03f, cx + 0.03f, yCima, cz + 0.03f, 0); // palo
    }
    (float u0, float v0, float u1, float v1) Reg(int r) { if (r < 0) return (0.02f, 0.02f, 0.78f, 0.98f); float u0 = (r % 4) * 0.25f + 0.02f, v0 = 1 - ((r / 4) * 0.25f + 0.23f); return (u0, v0, u0 + 0.21f, v0 + 0.21f); }
    public void TroncoR(float y0, float y1, float r0, float r1, int n, int r) {
      var (u0, v0, u1, v1) = Reg(r);
      Vector3 P(float rr, float y, int i) { double a = 2 * Math.PI * i / n; return new(rr * (float)Math.Cos(a), y, rr * (float)Math.Sin(a)); }
      int fasce = Math.Max(1, (int)Math.Ceiling((y1 - y0) / 1.5f));
      for (int f = 0; f < fasce; f++) {
        float ya = y0 + (y1 - y0) * f / fasce, yb = y0 + (y1 - y0) * (f + 1) / fasce;
        float ra = r0 + (r1 - r0) * f / fasce, rb = r0 + (r1 - r0) * (f + 1) / fasce;
        for (int i = 0; i < n; i++) QuadUV(P(ra, ya, i), P(ra, ya, i + 1), P(rb, yb, i + 1), P(rb, yb, i), u0, v0, u1, v1);
      }
    }
    // foglia: striscia che parte dal centro, sale e poi ricade; visibile da entrambi i lati
    public void Foglia(float ang, float y, float lung, float larg, float alzata, float caduta, int r) {
      var (u0, v0, u1, v1) = Reg(r);
      var dir = new Vector3(MathF.Cos(ang), 0, MathF.Sin(ang)); var lat = new Vector3(-dir.Z, 0, dir.X) * (larg / 2);
      var a = new Vector3(0, y, 0); var b = a + dir * (lung * 0.5f) + new Vector3(0, alzata, 0); var c = a + dir * lung + new Vector3(0, alzata - caduta, 0);
      QuadUV(a - lat * 0.3f, a + lat * 0.3f, b + lat, b - lat, u0, v0, u1, v1); QuadUV(a + lat * 0.3f, a - lat * 0.3f, b - lat, b + lat, u0, v0, u1, v1);
      QuadUV(b - lat, b + lat, c, c, u0, v0, u1, v1); QuadUV(b + lat, b - lat, c, c, u0, v0, u1, v1);
    }
    public void QuadR(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int r, bool doppio = false) {
      var (u0, v0, u1, v1) = Reg(r);
      QuadUV(a, b, c, d, u0, v0, u1, v1);
      if (doppio) QuadUV(b, a, d, c, u0, v0, u1, v1);
    }
    // trave a sezione quadrata da a a b (anche inclinata)
    public void Trave(Vector3 a, Vector3 b, float w, int r) {
      var dir = Vector3.Normalize(b - a);
      var p1 = Vector3.Normalize(Vector3.Cross(dir, MathF.Abs(dir.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY)) * (w / 2);
      var p2 = Vector3.Normalize(Vector3.Cross(dir, p1)) * (w / 2);
      var o = new[] { p1 + p2, p1 - p2, -p1 - p2, -p1 + p2 };
      for (int i = 0; i < 4; i++) { var j = (i + 1) % 4; QuadR(a + o[i], a + o[j], b + o[j], b + o[i], r, true); }
    }
    // sedia bistrot bianca con schienale a X, rivolta verso +z se verso = 1
    public void SediaX(float cx, float cz, int verso) {
      float s = 0.22f, h = 0.46f, zb = cz - verso * s;                         // lato dello schienale
      BoxR(cx - s, h - 0.04f, cz - s, cx + s, h, cz + s, 13);                  // seduta
      foreach (var (lx, lz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
        Trave(new(cx + lx * (s - 0.02f), 0, cz + lz * (s - 0.02f)), new(cx + lx * (s - 0.03f), h - 0.04f, cz + lz * (s - 0.03f)), 0.04f, 13);
      Trave(new(cx - s + 0.02f, h, zb), new(cx - s + 0.02f, 0.95f, zb), 0.04f, 13);  // montanti
      Trave(new(cx + s - 0.02f, h, zb), new(cx + s - 0.02f, 0.95f, zb), 0.04f, 13);
      Trave(new(cx - s, 0.92f, zb), new(cx + s, 0.92f, zb), 0.05f, 13);              // traversa
      Trave(new(cx - s + 0.03f, h + 0.03f, zb), new(cx + s - 0.03f, 0.9f, zb), 0.03f, 13); // X
      Trave(new(cx + s - 0.03f, h + 0.03f, zb), new(cx - s + 0.03f, 0.9f, zb), 0.03f, 13);
    }
    // tavolino quadrato con tovaglia blu che ricade
    public void TavoloTovaglia(float cx, float cz) {
      BoxR(cx - 0.45f, 0.5f, cz - 0.45f, cx + 0.45f, 0.77f, cz + 0.45f, 12);
      Trave(new(cx, 0, cz), new(cx, 0.5f, cz), 0.06f, 0);
      BoxR(cx - 0.25f, 0, cz - 0.25f, cx + 0.25f, 0.03f, cz + 0.25f, 0);
    }
    // ombrellone quadrato a sbalzo: palo di lato, braccio, tela bianca sopra il centro
    public void OmbrelloneSbalzo(float cx, float cz, float lato, float px, float pz) {
      float yb = 2.45f, yc = 2.85f, h = lato / 2;
      Trave(new(px, 0, pz), new(px, yc + 0.2f, pz), 0.09f, 0);
      Trave(new(px, yc + 0.15f, pz), new(cx, yc, cz), 0.06f, 0);
      BoxR(px - 0.35f, 0, pz - 0.35f, px + 0.35f, 0.12f, pz + 0.35f, 0);       // zavorra
      var c = new Vector3(cx, yc, cz);
      var p = new[] { new Vector3(cx - h, yb, cz - h), new Vector3(cx + h, yb, cz - h), new Vector3(cx + h, yb, cz + h), new Vector3(cx - h, yb, cz + h) };
      for (int i = 0; i < 4; i++) { var a = p[i]; var b = p[(i + 1) % 4]; QuadR(a, b, c, c, 11, true); QuadR(a, b, b - new Vector3(0, 0.12f, 0), a - new Vector3(0, 0.12f, 0), 11, true); }
    }
    // ancora di ferro stilizzata, alta h, centrata in (cx, cz), fusto lungo Y, ceppo lungo X
    public void Ancora(float cx, float cz, float y0, float h) {
      var basso = new Vector3(cx, y0 + h * 0.12f, cz); var alto = new Vector3(cx, y0 + h, cz);
      Trave(new(cx, y0, cz), alto, h * 0.07f, 0);                                                 // fusto
      Trave(new(cx - h * 0.28f, y0 + h * 0.8f, cz), new(cx + h * 0.28f, y0 + h * 0.8f, cz), h * 0.06f, 0); // ceppo
      Trave(alto, alto + new Vector3(0, h * 0.1f, 0), h * 0.12f, 0);                              // anello
      foreach (var lato in new[] { -1f, 1f }) {                                                    // marre curve
        var gomito = basso + new Vector3(lato * h * 0.22f, h * 0.02f, 0);
        var punta = basso + new Vector3(lato * h * 0.36f, h * 0.24f, 0);
        Trave(basso, gomito, h * 0.07f, 0); Trave(gomito, punta, h * 0.06f, 0);
        Trave(punta, punta + new Vector3(-lato * h * 0.06f, h * 0.06f, 0), h * 0.09f, 0);          // patta
      }
    }
    public void Disco(Vector3 c, float r, float h, int reg, int lati = 10) {
      var (u0, v0, u1, v1) = Reg(reg);
      Vector3 P(float y, int i) { double a = 2 * Math.PI * i / lati; return c + new Vector3(r * (float)Math.Cos(a), y, r * (float)Math.Sin(a)); }
      for (int i = 0; i < lati; i++) {
        QuadUV(P(0, i), P(0, i + 1), P(h, i + 1), P(h, i), u0, v0, u1, v1);                        // fianco
        QuadUV(c + new Vector3(0, h, 0), P(h, i + 1), P(h, i), P(h, i), u0, v0, u1, v1);           // sopra
        QuadUV(c, P(0, i), P(0, i + 1), P(0, i + 1), u0, v0, u1, v1);                              // sotto
      }
    }
    public void Tavolino(float cx, float cz, int stoffa) {
      BoxR(cx - 0.4f, 0.70f, cz - 0.4f, cx + 0.4f, 0.74f, cz + 0.4f, 4);  // piano in marmo
      BoxR(cx - 0.04f, 0.04f, cz - 0.04f, cx + 0.04f, 0.70f, cz + 0.04f, 0); // gamba
      BoxR(cx - 0.22f, 0f, cz - 0.22f, cx + 0.22f, 0.04f, cz + 0.22f, 0);  // base
      foreach (var s in new[] { -1, 1 }) {                                     // due sedie
        float sx = cx + s * 0.72f;
        BoxR(sx - 0.21f, 0.43f, cz - 0.21f, sx + 0.21f, 0.47f, cz + 0.21f, 1);      // seduta
        foreach (var (lx, lz) in new[] { (-0.18f, -0.18f), (0.18f, -0.18f), (-0.18f, 0.18f), (0.18f, 0.18f) })
          BoxR(sx + lx - 0.02f, 0f, cz + lz - 0.02f, sx + lx + 0.02f, 0.43f, cz + lz + 0.02f, 0);
        float bx = sx + s * 0.19f;
        BoxR(bx - 0.02f, 0.47f, cz - 0.21f, bx + 0.02f, 0.9f, cz + 0.21f, 1);       // schienale
      }
      Ombrellone(cx, cz, 2.6f, 2.0f, 2.55f, stoffa);
    }
    // superficie tassellata tra due bordi orizzontali che variano con l'altezza: a(y) -> b(y) è la direzione u (normale = u x su)
    public void Banda(Func<float, Vector3> a, Func<float, Vector3> b, float y0, float y1, float passo = 2.354f) {
      int ny = Math.Max(1, (int)MathF.Ceiling((y1 - y0) / passo));
      for (int j = 0; j < ny; j++) {
        float ya = y0 + (y1 - y0) * j / ny, yb = y0 + (y1 - y0) * (j + 1) / ny;
        var a0 = a(ya); var b0 = b(ya); var a1 = a(yb); var b1 = b(yb);
        int nu = Math.Max(1, (int)MathF.Ceiling(Vector3.Distance(a0, b0) / passo));
        for (int i = 0; i < nu; i++) {
          float ua = (float)i / nu, ub = (float)(i + 1) / nu;
          QuadUV(Vector3.Lerp(a0, b0, ua), Vector3.Lerp(a0, b0, ub), Vector3.Lerp(a1, b1, ub), Vector3.Lerp(a1, b1, ua), 0.02f, 0.02f, 0.98f, 0.98f);
        }
      }
    }
    // scatola che sporge verso sud (-Z) da un fronte: facce fronte, fianchi, sopra e sotto, tassellate
    public void Sporgenza(float x0, float x1, float y0, float y1, float zMuro, float zFronte) {
      Banda(y => new(x1, y, zFronte), y => new(x0, y, zFronte), y0, y1);         // fronte (normale -Z)
      Banda(y => new(x1, y, zMuro), y => new(x1, y, zFronte), y0, y1);           // fianco est (+X)
      Banda(y => new(x0, y, zFronte), y => new(x0, y, zMuro), y0, y1);           // fianco ovest (-X)
      Quad(new(x0, y1, zMuro), new(x1, y1, zMuro), new(x1, y1, zFronte), new(x0, y1, zFronte));   // sopra
      Quad(new(x0, y0, zFronte), new(x1, y0, zFronte), new(x1, y0, zMuro), new(x0, y0, zMuro));   // sotto
    }
    public void Box(float x0, float y0, float z0, float x1, float y1, float z1) {
      Quad(new(x0, y0, z1), new(x0, y0, z0), new(x1, y0, z0), new(x1, y0, z1));   // faccia inferiore: niente buchi visti dal basso
      Quad(new(x0, y1, z0), new(x0, y1, z1), new(x1, y1, z1), new(x1, y1, z0));
      Quad(new(x0, y0, z1), new(x1, y0, z1), new(x1, y1, z1), new(x0, y1, z1));
      Quad(new(x1, y0, z0), new(x0, y0, z0), new(x0, y1, z0), new(x1, y1, z0));
      Quad(new(x1, y0, z1), new(x1, y0, z0), new(x1, y1, z0), new(x1, y1, z1));
      Quad(new(x0, y0, z0), new(x0, y0, z1), new(x0, y1, z1), new(x0, y1, z0));
    }
    public void Tronco(float y0, float y1, float r0, float r1, int n = 16, bool tappo = true) {
      int fasce = Math.Max(1, (int)Math.Ceiling((y1 - y0) / 2f));
      Vector3 P(float r, float y, int i) { double a = 2 * Math.PI * i / n; return new(r * (float)Math.Cos(a), y, r * (float)Math.Sin(a)); }
      for (int f = 0; f < fasce; f++) {
        float ya = y0 + (y1 - y0) * f / fasce, yb = y0 + (y1 - y0) * (f + 1) / fasce;
        float ra = r0 + (r1 - r0) * f / fasce, rb = r0 + (r1 - r0) * (f + 1) / fasce;
        for (int i = 0; i < n; i++) QuadUV(P(ra, ya, i), P(ra, ya, i + 1), P(rb, yb, i + 1), P(rb, yb, i), (float)i / n, 0.02f, (float)(i + 1) / n, 0.98f);
      }
      if (tappo) for (int i = 0; i < n; i += 2) Quad(new(0, y1, 0), P(r1, y1, i + 2), P(r1, y1, i + 1), P(r1, y1, i));
    }
    public string Texture = "pietra_modelli.png";
    // fusto con entasi: raggio che si stringe verso l'alto con una leggera pancia a un terzo dell'altezza
    public void Fusto(float y0, float y1, float r0, float r1, float pancia, int n, int fasce) {
      Vector3 P(float r, float y, int i) { double a = 2 * Math.PI * i / n; return new(r * (float)Math.Cos(a), y, r * (float)Math.Sin(a)); }
      float R(float t) => r0 + (r1 - r0) * t + pancia * (float)Math.Sin(Math.PI * Math.Min(1, t * 1.5));
      for (int f = 0; f < fasce; f++) {
        float ta = (float)f / fasce, tb = (float)(f + 1) / fasce;
        float ya = y0 + (y1 - y0) * ta, yb = y0 + (y1 - y0) * tb;
        for (int i = 0; i < n; i++) QuadUV(P(R(ta), ya, i), P(R(ta), ya, i + 1), P(R(tb), yb, i + 1), P(R(tb), yb, i), (float)i / n, 0f, (float)(i + 1) / n, 1f);
      }
    }
    public void Salva(string obj) {
      var mtl = Path.ChangeExtension(obj, ".mtl");
      File.WriteAllText(mtl, "newmtl pietra\nKd 1 1 1\nmap_Kd " + Texture + "\n");
      using var w = new StreamWriter(obj);
      w.WriteLine("mtllib " + Path.GetFileName(mtl));
      var ci = System.Globalization.CultureInfo.InvariantCulture;
      for (int k = 0; k < V.Count; k++) {
        var v = V[k];
        if (Ombreggia) { float l = Luce[k]; w.WriteLine(string.Format(ci, "v {0:F2} {1:F2} {2:F2} {3:F3} {4:F3} {5:F3}", v.X, v.Y, -v.Z, Math.Min(1, l), Math.Min(1, l * 0.97f), Math.Min(1, l * 0.92f))); }
        else w.WriteLine(string.Format(ci, "v {0:F2} {1:F2} {2:F2}", v.X, v.Y, -v.Z));
      }
      foreach (var t in T) w.WriteLine(string.Format(ci, "vt {0:F4} {1:F4}", t.X, t.Y));
      w.WriteLine("usemtl pietra");
      foreach (var f in F) w.WriteLine($"f {f[0] + 1}/{f[4] + 1} {f[1] + 1}/{f[5] + 1} {f[2] + 1}/{f[6] + 1} {f[3] + 1}/{f[7] + 1}");
    }
  }

  // altezza della colonna in click (per il pilastro di collisione nella griglia)
  public static int ClickColonna => (int)Math.Ceiling(18.74f * METRO / 256f);

  public static void Scrivi(string nome, string obj) {
    Mesh m;
    switch (nome) {
      case "colonna": { // misure in metri, colonna romana di circa 18,7 m
        m = new Mesh(METRO) { Texture = "marmo_colonna.png", Ombreggia = true };
        const int L = 24;
        m.Box(-1.177f, 0f, -1.177f, 1.177f, 0.45f, 1.177f);       // plinto, largo quanto il settore
        m.Tronco(0.45f, 0.62f, 0.98f, 0.98f, L);                    // toro inferiore
        m.Tronco(0.62f, 0.74f, 0.84f, 0.80f, L);                    // gola (scozia)
        m.Tronco(0.74f, 0.88f, 0.90f, 0.86f, L);                    // toro superiore
        m.Tronco(0.88f, 0.98f, 0.78f, 0.76f, L);                    // listello di attacco
        m.Fusto(0.98f, 15.2f, 0.76f, 0.64f, 0.025f, L, 8);         // fusto con entasi
        m.Tronco(15.2f, 15.42f, 0.71f, 0.71f, L);                   // collarino (astragalo)
        m.Tronco(15.42f, 16.95f, 0.66f, 0.96f, L);                  // campana del capitello
        for (int i = 0; i < 8; i++) {                                // due giri di foglie stilizzate
          double a = 2 * Math.PI * i / 8, b = a + Math.PI / 8;
          float x1 = 0.70f * (float)Math.Cos(a), z1 = 0.70f * (float)Math.Sin(a);
          float x2 = 0.84f * (float)Math.Cos(b), z2 = 0.84f * (float)Math.Sin(b);
          m.Box(x1 - 0.13f, 15.45f, z1 - 0.13f, x1 + 0.13f, 16.05f, z1 + 0.13f);
          m.Box(x2 - 0.13f, 15.95f, z2 - 0.13f, x2 + 0.13f, 16.6f, z2 + 0.13f);
        }
        foreach (var (sx, sz) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })   // volute agli angoli
          m.Box(sx * 0.95f - 0.17f, 16.45f, sz * 0.95f - 0.17f, sx * 0.95f + 0.17f, 16.95f, sz * 0.95f + 0.17f);
        m.Box(-1.12f, 16.95f, -1.12f, 1.12f, 17.38f, 1.12f);        // abaco
        m.Box(-0.72f, 17.38f, -0.72f, 0.72f, 18.74f, 0.72f);        // pulvino
        m.Box(-0.80f, 18.55f, -0.80f, 0.80f, 18.74f, 0.80f);        // cornice del pulvino
        m.Box(-0.55f, 18.74f, -0.55f, 0.55f, 18.95f, 0.55f);        // cimasa
        m.Tronco(18.95f, 19.25f, 0.42f, 0.30f, 24);                 // coronamento
        break;
      }
      case "colonna_base": // plinto largo quanto il settore (2,35 m), così copre il pilastro di collisione
        m = new Mesh(METRO) { Texture = "marmo_colonna.png", Ombreggia = true };
        m.Box(-1.177f, 0f, -1.177f, 1.177f, 0.45f, 1.177f);
        m.Tronco(0.45f, 0.62f, 0.98f, 0.98f, 24);
        m.Tronco(0.62f, 0.74f, 0.84f, 0.80f, 24);
        m.Tronco(0.74f, 0.88f, 0.90f, 0.86f, 24);
        m.Tronco(0.88f, 2.2f, 0.76f, 0.75f, 24);                    // moncone del fusto
        break;
      case "scalinata": {
        // in unità di gioco, sulla stessa griglia della rampa: 16 settori di larghezza, 14 di lunghezza,
        // 14 click di dislivello, 41 gradini (alzata 87 = 20 cm, pedata 350 = 80 cm). Sale verso sud (-Z).
        m = new Mesh(1f);
        int n = 41; float larg = 16 * 1024f, lung = 14 * 1024f, alt = 14 * 256f;
        float alzata = alt / n, pedata = lung / n, x0 = -larg / 2;
        for (int i = 0; i < n; i++) {
          // abbassata di mezza alzata: la rampa di collisione passa a metà di ogni gradino (errore massimo ±10 cm)
          float za = -i * pedata, zb = -(i + 1) * pedata, ya = Math.Max(0, i * alzata - alzata / 2), yb = (i + 1) * alzata - alzata / 2;
          if (i == n - 1) yb = alt; // ultimo gradino a filo della piazza: nessuna fessura in cima
          for (int k = 0; k < 16; k++) {
            float xa = x0 + k * 1024f, xb = xa + 1024f;
            m.Quad(new(xa, yb, zb), new(xa, yb, za), new(xb, yb, za), new(xb, yb, zb));   // pedata
            m.Quad(new(xa, ya, za), new(xb, ya, za), new(xb, yb, za), new(xa, yb, za));   // alzata, verso nord
          }
          m.Quad(new(x0, 0, zb), new(x0, 0, za), new(x0, yb, za), new(x0, yb, zb));           // fianco ovest
          // zoccolo di pietra verso l'interno, lungo le balaustre: chiude le fessure tra gradini e muri
          float zs = yb + 60f;
          m.Quad(new(x0 + 4, 0, za), new(x0 + 4, 0, zb), new(x0 + 4, zs, zb), new(x0 + 4, zs, za));    // lato ovest, guarda verso est
          m.Quad(new(-x0 - 4, 0, zb), new(-x0 - 4, 0, za), new(-x0 - 4, zs, za), new(-x0 - 4, zs, zb)); // lato est, guarda verso ovest
          m.Quad(new(-x0, 0, za), new(-x0, 0, zb), new(-x0, yb, zb), new(-x0, yb, za));       // fianco est
        }
        break;
      }
      case "recinto": { // cancellata di ferro intorno al basamento delle colonne (8 x 4 settori), varco verso nord
        m = new Mesh(METRO) { Texture = "arredo.png" };
        float hx = 4 * 2.354f - 0.3f, hz = 2 * 2.354f - 0.3f, alt = 1.1f;
        void Tratto(float xa, float za, float xb, float zb) {
          float len = MathF.Sqrt((xb - xa) * (xb - xa) + (zb - za) * (zb - za)); int n = Math.Max(1, (int)(len / 0.28f));
          bool lungoX = Math.Abs(zb - za) < 0.01f;
          float x0 = Math.Min(xa, xb), x1 = Math.Max(xa, xb), z0 = Math.Min(za, zb), z1 = Math.Max(za, zb);
          if (lungoX) { m.BoxR(x0, alt - 0.06f, za - 0.03f, x1, alt, za + 0.03f, 0); m.BoxR(x0, 0.12f, za - 0.02f, x1, 0.17f, za + 0.02f, 0); }
          else { m.BoxR(xa - 0.03f, alt - 0.06f, z0, xa + 0.03f, alt, z1, 0); m.BoxR(xa - 0.02f, 0.12f, z0, xa + 0.02f, 0.17f, z1, 0); }
          for (int i = 0; i <= n; i++) {
            float t = (float)i / n, x = xa + (xb - xa) * t, z = za + (zb - za) * t;
            bool palo = i % 4 == 0;
            float s = palo ? 0.05f : 0.015f;
            m.BoxR(x - s, 0f, z - s, x + s, palo ? alt + 0.12f : alt, z + s, palo ? 5 : 0);
          }
        }
        Tratto(-hx, -hz, hx, -hz);           // sud
        Tratto(-hx, -hz, -hx, hz);           // ovest
        Tratto(hx, -hz, hx, hz);             // est
        Tratto(-hx, hz, -1.2f, hz);          // nord, a sinistra del varco
        Tratto(1.2f, hz, hx, hz);            // nord, a destra del varco
        break;
      }
      case "monumento": { // Monumento al Marinaio: torre a timone di circa 53 m, porta aperta alla base, nicchia in cima
        // origine: centro del fronte (lato sud) a livello del piazzale; la torre va verso nord (+Z)
        m = new Mesh(METRO) { Texture = "tufo.png", Ombreggia = true, Base = 0.8f, Contrasto = 0.12f, Scala = 0.5f }; // luce normale (0,5 = colore vero della texture), quasi uniforme
        const float S = 2.354f, H = 53.4f, YC = 46f;                 // settore, altezza, inizio testata
        float zf = -0.15f;                                            // fronte, appena davanti ai pilastri di collisione
        const float YT = 40 * 256f / 435f;                                            // quota della terrazza del bastione sul piazzale (circa 23,5 m)
        // fino alla terrazza la torre è piena quanto i pilastri di collisione; sopra si assottiglia e il dorso rientra come la pala di un timone
        float W(float y) => y < YT ? 4.86f : y < YC ? 4.86f - (4.86f - 3.3f) * (y - YT) / (YC - YT) : 3.5f;
        float ZB(float y) => y < YT ? 4 * S + 0.15f : 4 * S + 0.15f - 4.2f * MathF.Pow((y - YT) / (H - YT), 1.5f);
        float porta = S, altPorta = 4.1f;                                               // porta larga 2 settori (±2,35 m), alta 4,1 m
        float nX = 1.3f, n0 = 47.5f, n1 = 51.5f, nProf = 1.8f;                         // nicchia della Madonna (vuota per ora)
        // fronte: tre fasce, con i buchi della porta e della nicchia
        m.Banda(y => new(W(y), y, zf), y => new(porta, y, zf), 0, altPorta);
        m.Banda(y => new(-porta, y, zf), y => new(-W(y), y, zf), 0, altPorta);
        m.Banda(y => new(W(y), y, zf), y => new(-W(y), y, zf), altPorta, n0);
        m.Banda(y => new(W(y), y, zf), y => new(nX, y, zf), n0, n1);
        m.Banda(y => new(-nX, y, zf), y => new(-W(y), y, zf), n0, n1);
        m.Banda(y => new(W(y), y, zf), y => new(-W(y), y, zf), n1, H);
        // dorso e fianchi
        m.Banda(y => new(-W(y), y, ZB(y)), y => new(W(y), y, ZB(y)), 0, H);
        m.Banda(y => new(W(y), y, ZB(y)), y => new(W(y), y, zf), 0, H);
        m.Banda(y => new(-W(y), y, zf), y => new(-W(y), y, ZB(y)), 0, H);
        // sommità
        m.Quad(new(-W(H), H, ZB(H)), new(W(H), H, ZB(H)), new(W(H), H, zf), new(-W(H), H, zf));
        // nicchia: fondo, pavimento, soffitto, fianchi (rivolti verso l'apertura)
        float zn = zf + nProf;
        m.Banda(y => new(nX, y, zn), y => new(-nX, y, zn), n0, n1);
        m.Quad(new(-nX, n0, zn), new(nX, n0, zn), new(nX, n0, zf), new(-nX, n0, zf));
        m.Quad(new(-nX, n1, zf), new(nX, n1, zf), new(nX, n1, zn), new(-nX, n1, zn));
        m.Banda(y => new(-nX, y, zn), y => new(-nX, y, zf), n0, n1);
        m.Banda(y => new(nX, y, zf), y => new(nX, y, zn), n0, n1);
        // incavo verticale del fronte: due lesene ai lati del centro
        m.Sporgenza(-1.5f, -0.85f, 7f, 44.5f, zf, zf - 0.45f);
        m.Sporgenza(0.85f, 1.5f, 7f, 44.5f, zf, zf - 0.45f);
        // cornice della porta, lapide e marcapiano della testata
        m.Sporgenza(-porta - 0.45f, -porta, 0f, altPorta + 0.6f, zf, zf - 0.35f);
        m.Sporgenza(porta, porta + 0.45f, 0f, altPorta + 0.6f, zf, zf - 0.35f);
        m.Sporgenza(-porta - 0.45f, porta + 0.45f, altPorta, altPorta + 0.6f, zf, zf - 0.35f);
        m.Sporgenza(-1.3f, 1.3f, 5.6f, 6.9f, zf, zf - 0.12f);                            // lapide sopra la porta
        m.Sporgenza(-W(YC) - 0.3f, W(YC) + 0.3f, YC - 0.5f, YC, zf, zf - 0.4f);          // marcapiano della testata
        m.Sporgenza(-nX - 0.3f, nX + 0.3f, n0 - 0.4f, n0, zf, zf - 0.5f);                 // davanzale della nicchia
        m.Box(-W(0) - 0.35f, YT - 0.3f, zf - 0.35f, W(0) + 0.35f, YT + 0.55f, 4 * S + 0.5f); // cornice all'attacco con la terrazza: chiude il bordo
        break;
      }
      case "scala_laterale": { // 3 settori di larghezza, 20 di lunghezza, 40 click di dislivello (circa 24 m), 100 gradini (23 x 47 cm)
        m = new Mesh(1f) { Texture = "pietra_modelli.png" };
        int n = 100; float larg = 3 * 1024f, lung = 20 * 1024f, alt = 40 * 256f;
        float alzata = alt / n, pedata = lung / n, x0 = -larg / 2;
        for (int i = 0; i < n; i++) {
          // abbassata di mezza alzata rispetto alla rampa di collisione; l'ultimo gradino a filo della terrazza
          float za = i * pedata, zb = (i + 1) * pedata, ya = Math.Max(0, i * alzata - alzata / 2), yb = (i + 1) * alzata - alzata / 2;
          if (i == n - 1) yb = alt;
          for (int k = 0; k < 3; k++) {
            float xa = x0 + k * 1024f, xb = xa + 1024f;
            m.Quad(new(xa, yb, za), new(xa, yb, zb), new(xb, yb, zb), new(xb, yb, za));   // pedata (verso l'alto)
            m.Quad(new(xb, ya, za), new(xa, ya, za), new(xa, yb, za), new(xb, yb, za));   // alzata, rivolta a sud
          }
          m.Quad(new(x0, 0, za), new(x0, 0, zb), new(x0, yb, zb), new(x0, yb, za));       // fianco ovest
          m.Quad(new(-x0, 0, zb), new(-x0, 0, za), new(-x0, yb, za), new(-x0, yb, zb));   // fianco est
        }
        break;
      }
      case "memoriale": { // lastra commemorativa: rosa dei venti, quattro ancore agli angoli unite da catene
        m = new Mesh(METRO) { Texture = "arredo.png" };
        const float L2 = 2.8f;
        m.BoxR(-L2, 0, -L2, L2, 0.22f, L2, 7);                                          // lastra
        m.BoxR(-L2 + 0.35f, 0.22f, -L2 + 0.35f, L2 - 0.35f, 0.26f, L2 - 0.35f, 4);      // specchio in marmo
        for (int i = 0; i < 8; i++) {                                                     // rosa dei venti a 8 punte
          float a = MathF.PI * i / 4, lung = i % 2 == 0 ? 2.1f : 1.3f, larg = 0.28f;
          var dir = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var lat = new Vector3(-dir.Z, 0, dir.X) * larg;
          var c0 = new Vector3(0, 0.27f, 0); var p = dir * lung + new Vector3(0, 0.27f, 0);
          m.QuadR(c0 + lat, p, p, c0 - lat, 15, true);
        }
        m.BoxR(-0.45f, 0.26f, -0.45f, 0.45f, 0.32f, 0.45f, 15);                          // disco centrale
        var angoli = new[] { new Vector2(-L2 - 0.4f, -L2 - 0.4f), new Vector2(L2 + 0.4f, -L2 - 0.4f), new Vector2(L2 + 0.4f, L2 + 0.4f), new Vector2(-L2 - 0.4f, L2 + 0.4f) };
        foreach (var q in angoli) { m.BoxR(q.X - 0.35f, 0, q.Y - 0.35f, q.X + 0.35f, 0.35f, q.Y + 0.35f, 7); m.Ancora(q.X, q.Y, 0.35f, 1.3f); }
        for (int i = 0; i < 4; i++) {                                                     // catene che pendono tra le ancore
          var a = angoli[i]; var b = angoli[(i + 1) % 4];
          int n = 10; Vector3 prev = new(a.X, 1.35f, a.Y);
          for (int k = 1; k <= n; k++) {
            float t = (float)k / n; var p = Vector2.Lerp(a, b, t);
            var cur = new Vector3(p.X, 1.35f - 0.55f * 4 * t * (1 - t), p.Y);
            m.Trave(prev, cur, 0.06f, 0); prev = cur;
          }
        }
        break;
      }
      case "arcata_grande": { // tre archi grandi alle estremità del muro: vani di 2 settori, alti 14 m, profondi 2 settori, porta in fondo
        // origine: centro del fronte (lato sud) a livello del piazzale; la riga dei pilastri è fatta dai settori del bastione
        m = new Mesh(METRO) { Texture = "tufo.png", Ombreggia = true, Base = 0.8f, Contrasto = 0.12f, Scala = 0.5f };
        const float S = 2.354f, HV = 24 * 256f / 435f, YT = 40 * 256f / 435f, prof = 2 * S, zf = -0.06f;
        float r = S;                                       // raggio dell'arco = mezza larghezza del vano (2 settori)
        float[] centri = { -3 * S, 0, 3 * S };            // pilastro, vano, vano, pilastro... centri dei vani
        foreach (var xc in centri) {
          float imposta = HV - r;
          const int seg = 10;
          for (int s = 0; s < seg; s++) {
            double a0 = Math.PI * s / seg, a1 = Math.PI * (s + 1) / seg;
            var p0 = new Vector2(xc + r * (float)Math.Cos(a0), imposta + r * (float)Math.Sin(a0));
            var p1 = new Vector2(xc + r * (float)Math.Cos(a1), imposta + r * (float)Math.Sin(a1));
            m.Quad(new(p0.X, p0.Y, zf), new(p1.X, p1.Y, zf), new(p1.X, HV, zf), new(p0.X, HV, zf));          // pennacchio sul fronte
            m.Quad(new(p1.X, p1.Y, zf), new(p0.X, p0.Y, zf), new(p0.X, p0.Y, prof), new(p1.X, p1.Y, prof));  // intradosso, per tutta la profondità
          }
          // archivolto in rilievo intorno all'arco
          for (int s = 0; s < seg; s++) {
            double a0 = Math.PI * s / seg, a1 = Math.PI * (s + 1) / seg; float r2 = r + 0.45f;
            var q0 = new Vector3(xc + r * (float)Math.Cos(a0), imposta + r * (float)Math.Sin(a0), zf - 0.25f);
            var q1 = new Vector3(xc + r * (float)Math.Cos(a1), imposta + r * (float)Math.Sin(a1), zf - 0.25f);
            var e0 = new Vector3(xc + r2 * (float)Math.Cos(a0), imposta + r2 * (float)Math.Sin(a0), zf - 0.25f);
            var e1 = new Vector3(xc + r2 * (float)Math.Cos(a1), imposta + r2 * (float)Math.Sin(a1), zf - 0.25f);
            m.Quad(e0, e1, q1, q0);
          }
          // porta in fondo al vano (scura) con cornice
          float zp = prof - 0.06f;
          m.LuceForzata = 0.12f;
          m.Quad(new(xc + 1.2f, 0, zp), new(xc - 1.2f, 0, zp), new(xc - 1.2f, 4.2f, zp), new(xc + 1.2f, 4.2f, zp));
          m.LuceForzata = null;
          m.Sporgenza(xc - 1.6f, xc - 1.2f, 0, 4.6f, zp, zp - 0.3f);
          m.Sporgenza(xc + 1.2f, xc + 1.6f, 0, 4.6f, zp, zp - 0.3f);
          m.Sporgenza(xc - 1.6f, xc + 1.6f, 4.2f, 4.8f, zp, zp - 0.3f);
          // muro pieno sopra l'arco, dal vertice fino alla terrazza (fronte, verso sud)
          m.Banda(y => new(xc + r, y, zf), y => new(xc - r, y, zf), HV, YT);
          // copertura sopra il vano, a livello della terrazza (chiude la terrazza sopra gli archi)
          m.Quad(new(xc - r, YT, prof), new(xc + r, YT, prof), new(xc + r, YT, 0), new(xc - r, YT, 0));
        }
        break;
      }
      case "belvedere": { // pilone squadrato in cima alla scala, più alto della terrazza, con parapetto sopra (affaccio)
        m = new Mesh(METRO) { Texture = "tufo.png", Ombreggia = true, Base = 0.8f, Contrasto = 0.12f, Scala = 0.5f };
        const float h = 1.6f;
        // il corpo del pilone è fatto dai settori; qui solo cornice e parapetto in cima (origine sul piano del pilone)
        m.Box(-2.5f, -0.5f, -2.5f, 2.5f, 0f, 2.5f);                       // cornice sporgente
        m.Sporgenza(-2.3f, 2.3f, 0, h, -2.1f, -2.3f);                     // parapetto sud
        m.Box(-2.3f, 0, 2.1f, 2.3f, h, 2.3f);                             // parapetto nord
        m.Box(-2.3f, 0, -2.1f, -2.1f, h, 2.1f);                           // parapetto ovest
        m.Box(2.1f, 0, -2.1f, 2.3f, h, 2.1f);                             // parapetto est
        break;
      }
      case "siepe": { // siepe potata squadrata: 2 settori di lunghezza (lungo Z), 1,1 m di altezza
        m = new Mesh(METRO) { Texture = "siepe.png" };
        const float L = 2.354f, h = 1.1f, s = 0.45f;
        m.Box(-s, 0, -L, s, h, L);
        m.Box(-s - 0.05f, h - 0.08f, -L, s + 0.05f, h + 0.05f, L);  // bordo superiore potato
        break;
      }
      case "albero_potato": { // albero potato a sfera su tronco dritto, con vaso di pietra
        m = new Mesh(METRO) { Texture = "siepe.png" };
        m.Box(-0.45f, 0, -0.45f, 0.45f, 0.6f, 0.45f);               // vaso
        m.Box(-0.09f, 0.6f, -0.09f, 0.09f, 2.4f, 0.09f);            // tronco
        m.Disco(new Vector3(0, 2.0f, 0), 0.95f, 0.35f, -1, 10);     // sfera a tre strati
        m.Disco(new Vector3(0, 2.35f, 0), 1.15f, 0.55f, -1, 10);
        m.Disco(new Vector3(0, 2.9f, 0), 0.9f, 0.35f, -1, 10);
        break;
      }
      case "autunno_arancio":
      case "autunno_rosso":
      case "autunno_oro": { // albero caducifoglio in autunno: tronco, rami e chioma a nuvole di foglie colorate
        string tinta = nome.Substring(8);
        m = new Mesh(METRO) { Texture = "autunno_" + tinta + ".png" };
        float h = tinta == "rosso" ? 8.5f : tinta == "oro" ? 11.5f : 10f;          // altezze diverse
        float lat = tinta == "oro" ? 3.0f : 3.6f;
        var cima = new Vector3(0.3f, h * 0.62f, 0.2f);
        // tronco e rami con la texture "corteccia" (ultima colonna dell'immagine)
        m.Corteccia = true;
        m.Box(-0.22f, 0, -0.22f, 0.22f, h * 0.55f, 0.22f);
        m.Box(-0.15f, h * 0.45f, -1.2f, 0.15f, h * 0.65f, -0.1f);
        m.Box(0.1f, h * 0.5f, -0.15f, 1.3f, h * 0.68f, 0.15f);
        m.Corteccia = false;
        var rnd = new Random(tinta.Length * 31 + (int)h);
        for (int k = 0; k < 7; k++) {                                                     // nuvole di foglie
          float a = (float)(2 * Math.PI * k / 7 + rnd.NextDouble() * 0.5), d = k == 0 ? 0 : lat * 0.55f;
          float r = lat * (0.62f + (float)rnd.NextDouble() * 0.25f);
          m.Disco(cima + new Vector3(d * MathF.Cos(a), (float)rnd.NextDouble() * h * 0.18f, d * MathF.Sin(a)), r, r * 0.95f, -1, 9);
        }
        m.Disco(cima + new Vector3(0, h * 0.26f, 0), lat * 0.7f, lat * 0.6f, -1, 9);       // cima della chioma
        // foglie cadute a terra
        for (int k = 0; k < 6; k++) {
          float a = (float)(2 * Math.PI * k / 6), rr = lat * 0.9f;
          var c0 = new Vector3(0, 0.03f, 0);
          var p0 = new Vector3(rr * MathF.Cos(a), 0.03f, rr * MathF.Sin(a)); var p1 = new Vector3(rr * MathF.Cos(a + MathF.PI / 3), 0.03f, rr * MathF.Sin(a + MathF.PI / 3));
          m.QuadUV(c0, p1, p0, p0, 0.05f, 0.05f, 0.6f, 0.6f);
        }
        break;
      }
      case "pino_grande": { // pino domestico grande, chioma larga a ombrello in più strati
        m = new Mesh(METRO) { Texture = "arredo.png" };
        var cima = new Vector3(0.8f, 12.5f, 0.3f);
        m.Trave(new(0, 0, 0), new(0.3f, 6.5f, 0.1f), 0.65f, 8);
        m.Trave(new(0.3f, 6.5f, 0.1f), cima, 0.5f, 8);
        m.Trave(new(0.4f, 9f, 0.15f), new(-2.2f, 11.6f, -0.8f), 0.3f, 8);
        m.Trave(new(0.5f, 9.5f, 0.2f), new(2.8f, 11.8f, 1.0f), 0.3f, 8);
        m.Disco(cima + new Vector3(0, -0.6f, 0), 5.6f, 1.6f, 9, 14);
        m.Disco(cima + new Vector3(-0.4f, 0.9f, 0.2f), 4.2f, 1.2f, 9, 12);
        m.Disco(new Vector3(-2.6f, 11.1f, -0.9f), 3.2f, 1.2f, 9, 10);
        m.Disco(new Vector3(3.2f, 11.3f, 1.1f), 3.0f, 1.1f, 9, 10);
        break;
      }
      case "leccio": { // albero tondeggiante, chioma fitta
        m = new Mesh(METRO) { Texture = "arredo.png" };
        m.Trave(new(0, 0, 0), new(0.2f, 3.2f, 0), 0.45f, 8);
        float[][] palle = { new[] { 0f, 4.2f, 0f, 3.0f }, new[] { -1.6f, 4.8f, 0.6f, 2.3f }, new[] { 1.5f, 4.6f, -0.5f, 2.4f }, new[] { 0.2f, 6.0f, 0.1f, 2.4f } };
        foreach (var p in palle) m.Disco(new Vector3(p[0], p[1] - p[3] * 0.45f, p[2]), p[3], p[3] * 0.9f, 9, 10);
        break;
      }
      case "loggia":    // quattro archi grandi, fondo dei vani in ombra
      case "arcate": {  // sei arcate cieche sul muro del bastione
        m = new Mesh(METRO) { Texture = "tufo.png", Ombreggia = true, Base = 0.8f, Contrasto = 0.12f, Scala = 0.5f };
        bool loggia = nome == "loggia";
        int archi = loggia ? 4 : 6; float luce = loggia ? 2.6f : 2.2f, pil = loggia ? 1.1f : 0.9f, imposta = loggia ? 5.4f : 4.4f, sporgenza = loggia ? 1.2f : 0.6f;
        float largTot = archi * luce + (archi + 1) * pil, x0 = -largTot / 2, alto = imposta + luce / 2 + 1.6f, zf = -sporgenza;
        for (int k = 0; k <= archi; k++) { float xa = x0 + k * (luce + pil); m.Sporgenza(xa, xa + pil, 0, imposta, 0, zf); }   // pilastri
        for (int k = 0; k < archi; k++) {
          float xa = x0 + pil + k * (luce + pil), xc = xa + luce / 2, r = luce / 2;
          const int seg = 8;
          for (int s = 0; s < seg; s++) {
            double a0 = Math.PI * s / seg, a1 = Math.PI * (s + 1) / seg;
            var p0 = new Vector2(xc + r * (float)Math.Cos(a0), imposta + r * (float)Math.Sin(a0));
            var p1 = new Vector2(xc + r * (float)Math.Cos(a1), imposta + r * (float)Math.Sin(a1));
            m.Quad(new(p0.X, p0.Y, zf), new(p1.X, p1.Y, zf), new(p1.X, alto, zf), new(p0.X, alto, zf));    // pennacchio
            m.Quad(new(p1.X, p1.Y, zf), new(p0.X, p0.Y, zf), new(p0.X, p0.Y, 0), new(p1.X, p1.Y, 0));      // intradosso
          }
          // fondo del vano: scuro, appena davanti al muro
          m.LuceForzata = 0.14f;
          float zv = -0.04f;
          m.Quad(new(xa + luce, 0, zv), new(xa, 0, zv), new(xa, imposta, zv), new(xa + luce, imposta, zv));
          for (int s = 0; s < seg; s++) {
            double a0 = Math.PI * s / seg, a1 = Math.PI * (s + 1) / seg;
            m.Quad(new(xc + r * (float)Math.Cos(a0), imposta + r * (float)Math.Sin(a0), zv), new(xc + r * (float)Math.Cos(a1), imposta + r * (float)Math.Sin(a1), zv),
                   new(xc, imposta, zv), new(xc, imposta, zv));
          }
          m.LuceForzata = null;
        }
        m.Sporgenza(x0 - 0.25f, -x0 + 0.25f, alto, alto + 0.7f, 0, zf - 0.25f);          // trabeazione
        if (loggia) m.Sporgenza(x0, -x0, alto + 0.7f, alto + 1.6f, 0, zf + 0.3f);         // parapetto
        break;
      }
      case "oleandro": { // cespuglio di oleandro fiorito
        m = new Mesh(METRO) { Texture = "oleandro.png" };
        var rnd = new Random(7);
        for (int k = 0; k < 5; k++) {
          float a = (float)(2 * Math.PI * k / 5), d = 0.5f;
          m.Disco(new Vector3(d * MathF.Cos(a), 0.2f + (k % 2) * 0.5f, d * MathF.Sin(a)), 0.9f + (float)rnd.NextDouble() * 0.3f, 1.2f, -1, 8);
        }
        m.Disco(new Vector3(0, 1.1f, 0), 0.8f, 1.0f, -1, 8);
        break;
      }
      case "pino": { // pino marittimo: tronco inclinato e chioma a ombrello
        m = new Mesh(METRO) { Texture = "arredo.png" };
        var cima = new Vector3(1.1f, 9.5f, 0.4f);
        m.Trave(new(0, 0, 0), new(0.4f, 5f, 0.15f), 0.5f, 8);
        m.Trave(new(0.4f, 5f, 0.15f), cima, 0.38f, 8);
        m.Trave(new(0.6f, 7.5f, 0.2f), new(-1.4f, 9.2f, -0.6f), 0.22f, 8);             // ramo
        m.Disco(cima + new Vector3(0, -0.3f, 0), 4.2f, 1.3f, 9, 12);                    // chioma
        m.Disco(cima + new Vector3(-0.5f, 0.9f, 0.3f), 3.0f, 0.9f, 9, 10);
        m.Disco(new Vector3(-1.8f, 8.7f, -0.8f), 2.4f, 0.9f, 9, 9);                     // ciuffo laterale
        break;
      }
      case "ancora_grande": // ancora decorativa sul bastione
        m = new Mesh(METRO) { Texture = "arredo.png" };
        m.BoxR(-0.7f, 0, -0.7f, 0.7f, 0.5f, 0.7f, 7);
        m.Ancora(0, 0, 0.5f, 3.2f);
        break;
      case "lampione": { // lampione in ghisa a tre bracci su piedistallo di pietra (circa 5,6 m)
        m = new Mesh(METRO) { Texture = "arredo.png" };
        m.BoxR(-0.45f, 0f, -0.45f, 0.45f, 0.85f, 0.45f, 7);          // piedistallo
        m.BoxR(-0.52f, 0.85f, -0.52f, 0.52f, 0.95f, 0.52f, 7);       // cornice del piedistallo
        m.BoxR(-0.24f, 0.95f, -0.24f, 0.24f, 1.35f, 0.24f, 0);       // base in ghisa
        m.TroncoR(1.35f, 4.6f, 0.11f, 0.08f, 8, 0);                   // fusto
        foreach (var y in new[] { 1.9f, 3.0f, 4.2f }) m.TroncoR(y, y + 0.08f, 0.14f, 0.14f, 8, 0); // anelli
        m.BoxR(-0.16f, 4.6f, -0.16f, 0.16f, 4.75f, 0.16f, 0);         // capitello
        for (int i = 0; i < 3; i++) {                                 // tre bracci con globo
          float a = (float)(2 * Math.PI * i / 3), dx = MathF.Cos(a), dz = MathF.Sin(a);
          float ex = dx * 0.62f, ez = dz * 0.62f;
          m.BoxR(Math.Min(0, ex) - 0.03f, 4.62f, Math.Min(0, ez) - 0.03f, Math.Max(0, ex) + 0.03f, 4.68f, Math.Max(0, ez) + 0.03f, 0);
          m.BoxR(ex - 0.03f, 4.68f, ez - 0.03f, ex + 0.03f, 4.85f, ez + 0.03f, 0);
          m.BoxR(ex - 0.17f, 4.85f, ez - 0.17f, ex + 0.17f, 5.2f, ez + 0.17f, 6);   // globo
          m.BoxR(ex - 0.06f, 5.2f, ez - 0.06f, ex + 0.06f, 5.28f, ez + 0.06f, 0);   // puntale
        }
        m.BoxR(-0.19f, 4.75f, -0.19f, 0.19f, 5.15f, 0.19f, 6);         // globo centrale
        m.BoxR(-0.07f, 5.15f, -0.07f, 0.07f, 5.6f, 0.07f, 0);         // puntale centrale
        break;
      }
      case "palma": { // palma alta tipo Washingtonia (circa 10 m)
        m = new Mesh(METRO) { Texture = "arredo.png" };
        m.TroncoR(0f, 9.2f, 0.34f, 0.22f, 10, 8);                     // tronco
        m.TroncoR(8.2f, 9.3f, 0.36f, 0.42f, 10, 10);                  // attacco con le foglie secche
        for (int i = 0; i < 9; i++) m.Foglia((float)(2 * Math.PI * i / 9 + 0.3), 9.0f, 1.6f, 0.5f, -0.2f, 1.5f, 10); // gonna di foglie secche
        for (int i = 0; i < 14; i++) {                                 // ciuffo verde
          float a = (float)(2 * Math.PI * i / 14);
          m.Foglia(a, 9.3f, 2.6f + (i % 3) * 0.3f, 0.9f, 0.6f + (i % 2) * 0.3f, 1.4f, 9);
        }
        break;
      }
      case "dehors": { // bar all'aperto: 4 tavoli con tovaglia blu, sedie bianche a X, 2 ombrelloni quadrati a sbalzo
        m = new Mesh(METRO) { Texture = "arredo.png" };
        foreach (var (tx, tz) in new[] { (-1.6f, -0.9f), (1.6f, -0.9f), (-1.6f, 1.1f), (1.6f, 1.1f) }) {
          m.TavoloTovaglia(tx, tz);
          m.SediaX(tx, tz - 0.62f, 1); m.SediaX(tx, tz + 0.62f, -1);
        }
        m.OmbrelloneSbalzo(-1.6f, 0.1f, 3.4f, -3.6f, 0.1f);
        m.OmbrelloneSbalzo(1.6f, 0.1f, 3.4f, 3.6f, 0.1f);
        break;
      }
      case "barca": { // barca a vela di circa 10 m, poppa a z = 0 (verso la banchina), prua verso +z
        m = new Mesh(METRO) { Texture = "arredo.png" };
        float[] t = { 0f, 0.25f, 0.55f, 0.8f, 0.94f, 1f }, mezza = { 1.35f, 1.62f, 1.6f, 1.15f, 0.5f, 0.04f };
        float L = 10f, z0 = -1.0f;
        Vector3 Bordo(int i, int lato) => new(lato * mezza[i], 0.95f + 0.25f * t[i] * t[i], z0 + t[i] * L);
        Vector3 Spigolo(int i, int lato) => new(lato * mezza[i] * 0.78f, -0.15f + 0.3f * t[i], z0 + t[i] * L);
        Vector3 Chiglia(int i) => new(0, -0.45f + 0.5f * t[i] * t[i], z0 + t[i] * L);
        for (int i = 0; i < t.Length - 1; i++) foreach (var lato in new[] { -1, 1 }) {
          var bAlto = Bordo(i, lato); var bAlto2 = Bordo(i + 1, lato);
          var fascia = new Vector3(0, -0.18f, 0);
          m.QuadR(bAlto, bAlto2, bAlto2 + fascia, bAlto + fascia, 12, true);                         // fascia blu
          m.QuadR(bAlto + fascia, bAlto2 + fascia, Spigolo(i + 1, lato), Spigolo(i, lato), 11, true); // fiancata bianca
          m.QuadR(Spigolo(i, lato), Spigolo(i + 1, lato), Chiglia(i + 1), Chiglia(i), 11, true);      // carena
          m.QuadR(Bordo(i, -1), Bordo(i + 1, -1), Bordo(i + 1, 1), Bordo(i, 1), 1, true);            // coperta in legno
        }
        m.QuadR(Bordo(0, -1), Bordo(0, 1), Spigolo(0, 1), Spigolo(0, -1), 11, true);                  // specchio di poppa
        m.QuadR(Spigolo(0, -1), Spigolo(0, 1), Chiglia(0), Chiglia(0), 11, true);
        m.BoxR(-0.08f, -1.4f, z0 + 3.6f, 0.08f, -0.3f, z0 + 5.4f, 0);                               // deriva
        m.BoxR(-0.62f, 1.05f, z0 + 3.0f, 0.62f, 1.55f, z0 + 5.6f, 11);                               // tuga
        m.BoxR(-0.5f, 1.3f, z0 + 3.05f, 0.5f, 1.45f, z0 + 3.06f, 12);                                // oblò della tuga
        float zm = z0 + 5.4f;
        m.Trave(new(0, 1.55f, zm), new(0, 14.0f, zm), 0.13f, 14);                                     // albero
        m.Trave(new(0, 2.6f, zm), new(0, 2.6f, z0 + 1.2f), 0.09f, 14);                                // boma
        m.Trave(new(0, 2.8f, zm - 0.1f), new(0, 2.8f, z0 + 1.4f), 0.22f, 11);                         // vela raccolta
        m.Trave(new(0, 14.0f, zm), new(0, 1.1f, z0 + L * 0.97f), 0.02f, 14);                          // strallo di prua
        m.Trave(new(0, 14.0f, zm), new(0, 1.0f, z0 + 0.2f), 0.02f, 14);                               // paterazzo
        m.Trave(new(-1.3f, 1.0f, z0 + 0.1f), new(1.3f, 1.0f, z0 + 0.1f), 0.04f, 14);                  // pulpito di poppa
        break;
      }
      case "dehors_piccolo": // un tavolino sul terrazzo
        m = new Mesh(METRO) { Texture = "arredo.png" };
        m.Tavolino(0f, 0f, 3);
        break;
      default: throw new ArgumentException("modello sconosciuto: " + nome);
    }
    m.Salva(obj);
  }

  public static void DisegnaPietra(string png) {
    var rnd = new Random(42);
    using var bmp = new Bitmap(128, 128, PixelFormat.Format32bppArgb);
    for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) {
      int d = rnd.Next(-9, 10);
      var c = y < 10 ? Color.FromArgb(118 + d / 2, 108 + d / 2, 92 + d / 2) : Color.FromArgb(178 + d, 166 + d, 142 + d); // pietra calda e fuga scura sul bordo
      bmp.SetPixel(x, y, c);
    }
    bmp.Save(png, ImageFormat.Png);
    DisegnaMarmo(Path.Combine(Path.GetDirectoryName(png), "marmo_colonna.png"));
    DisegnaArredo(Path.Combine(Path.GetDirectoryName(png), "arredo.png"));
    DisegnaTufo(Path.Combine(Path.GetDirectoryName(png), "tufo.png"));
    DisegnaOleandro(Path.Combine(Path.GetDirectoryName(png), "oleandro.png"));
    DisegnaSiepe(Path.Combine(Path.GetDirectoryName(png), "siepe.png"));
    DisegnaAutunno(Path.Combine(Path.GetDirectoryName(png), "autunno_arancio.png"), Color.FromArgb(222, 118, 42), Color.FromArgb(190, 72, 30), Color.FromArgb(236, 170, 60));
    DisegnaAutunno(Path.Combine(Path.GetDirectoryName(png), "autunno_rosso.png"), Color.FromArgb(176, 46, 34), Color.FromArgb(130, 30, 30), Color.FromArgb(214, 96, 46));
    DisegnaAutunno(Path.Combine(Path.GetDirectoryName(png), "autunno_oro.png"), Color.FromArgb(226, 176, 54), Color.FromArgb(196, 130, 38), Color.FromArgb(244, 214, 98));
  }

  // marmo chiaro con venature grigie e un po' di usura (originale)
  // tufo/carparo: conci grandi color miele, fughe chiare, un po' di usura
  static void DisegnaAutunno(string png, Color base_, Color scuro, Color chiaro) {
    var rnd = new Random(png.Length * 13);
    using var bmp = new Bitmap(64, 64, PixelFormat.Format32bppArgb);
    for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) {
      Color c;
      if (x >= 52) { int d = rnd.Next(-10, 11); c = Color.FromArgb(Math.Clamp(92 + d, 0, 255), Math.Clamp(70 + d, 0, 255), Math.Clamp(50 + d, 0, 255)); if (y % 7 == 0) c = Color.FromArgb(62, 46, 34); }
      else { int p = rnd.Next(100); c = p < 20 ? scuro : p < 38 ? chiaro : base_; int d = rnd.Next(-12, 13); c = Color.FromArgb(Math.Clamp(c.R + d, 0, 255), Math.Clamp(c.G + d, 0, 255), Math.Clamp(c.B + d, 0, 255)); }
      bmp.SetPixel(x, y, c);
    }
    bmp.Save(png, ImageFormat.Png);
  }

  static void DisegnaSiepe(string png) { // verde fitto di bosso, foglioline più chiare
    var rnd = new Random(41);
    using var bmp = new Bitmap(64, 64, PixelFormat.Format32bppArgb);
    for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) {
      int d = rnd.Next(-16, 17); bool foglia = rnd.Next(100) < 18;
      bmp.SetPixel(x, y, foglia ? Color.FromArgb(96 + d / 2, 140 + d / 2, 70) : Color.FromArgb(Math.Clamp(46 + d, 0, 255), Math.Clamp(84 + d, 0, 255), Math.Clamp(42 + d, 0, 255)));
    }
    bmp.Save(png, ImageFormat.Png);
  }

  static void DisegnaOleandro(string png) {
    var rnd = new Random(31);
    using var bmp = new Bitmap(64, 64, PixelFormat.Format32bppArgb);
    for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) {
      int d = rnd.Next(-14, 15);
      var c = rnd.Next(100) < 22 ? Color.FromArgb(232 + d / 2, 118 + d, 168 + d) : Color.FromArgb(Math.Clamp(58 + d, 0, 255), Math.Clamp(98 + d, 0, 255), Math.Clamp(52 + d, 0, 255));
      bmp.SetPixel(x, y, c);
    }
    bmp.Save(png, ImageFormat.Png);
  }

  static void DisegnaTufo(string png) {
    // tufo a mattoncini: conci piccoli (circa 30 x 60 cm), ognuno con un tono suo, fughe di malta scure e ben visibili
    var rnd = new Random(1933);
    using var bmp = new Bitmap(128, 128, PixelFormat.Format32bppArgb);
    const int hC = 16, wC = 32;
    var tono = new int[128 / hC, 128 / wC + 1];
    for (int r = 0; r < tono.GetLength(0); r++) for (int c = 0; c < tono.GetLength(1); c++) tono[r, c] = rnd.Next(-16, 17);
    for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) {
      int riga = y / hC, sfas = (riga % 2) * (wC / 2), col = (x + sfas) / wC;
      bool fuga = y % hC < 2 || (x + sfas) % wC < 2;
      int d = rnd.Next(-7, 8), t = tono[riga, col % tono.GetLength(1)];
      int r0 = fuga ? 148 : 208 + t + d, g0 = fuga ? 126 : 172 + t + d, b0 = fuga ? 96 : 122 + t + d;
      if (!fuga && rnd.Next(100) < 4) { r0 -= 22; g0 -= 22; b0 -= 18; }              // piccoli fori del tufo
      if (!fuga && y % hC == 2) { r0 += 10; g0 += 10; b0 += 8; }                      // spigolo alto del concio, più chiaro
      bmp.SetPixel(x, y, Color.FromArgb(Math.Clamp(r0, 0, 255), Math.Clamp(g0, 0, 255), Math.Clamp(b0, 0, 255)));
    }
    bmp.Save(png, ImageFormat.Png);
  }


  // atlante dell'arredo 4x4: 0 ferro, 1 legno, 2 tela crema, 3 tela terracotta, 4 marmo del tavolo, 5 ferro dei pali
  static void DisegnaArredo(string png) {
    var rnd = new Random(77);
    using var bmp = new Bitmap(128, 128, PixelFormat.Format32bppArgb);
    Color[] base_ = { Color.FromArgb(46, 44, 42), Color.FromArgb(120, 82, 52), Color.FromArgb(238, 228, 206), Color.FromArgb(184, 86, 58), Color.FromArgb(224, 220, 210), Color.FromArgb(58, 56, 54),
                      Color.FromArgb(255, 244, 214), Color.FromArgb(212, 196, 160), Color.FromArgb(112, 92, 70), Color.FromArgb(70, 112, 52), Color.FromArgb(150, 122, 78),
                      Color.FromArgb(246, 243, 234), Color.FromArgb(46, 88, 162), Color.FromArgb(234, 232, 226), Color.FromArgb(176, 180, 184), Color.FromArgb(96, 74, 46) };
    for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) {
      int r = (y / 32) * 4 + x / 32; var c = r < base_.Length ? base_[r] : Color.FromArgb(120, 120, 120);
      int d = rnd.Next(-5, 6);
      if ((r == 2 || r == 3) && (x % 32) / 4 % 2 == 0) d -= 10;          // righe della tela
      if (r == 1 && (y % 32) % 8 == 0) d -= 18;                             // venature del legno
      if (r == 8 && (y % 32) % 5 == 0) d -= 22;                             // anelli del tronco di palma
      if (r == 9 && (x % 32) % 6 == 0) d -= 16;                             // nervature delle foglie
      bmp.SetPixel(x, y, Color.FromArgb(Math.Clamp(c.R + d, 0, 255), Math.Clamp(c.G + d, 0, 255), Math.Clamp(c.B + d, 0, 255)));
    }
    bmp.Save(png, ImageFormat.Png);
  }

  static void DisegnaMarmo(string png) {
    var rnd = new Random(1611);
    using var bmp = new Bitmap(128, 128, PixelFormat.Format32bppArgb);
    for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) {
      int d = rnd.Next(-6, 7);
      double vena = Math.Sin(y * 0.21 + Math.Sin(x * 0.07) * 1.6 + Math.Sin(x * 0.19) * 0.6); // venature quasi orizzontali
      int scuro = vena > 0.94 ? 30 : vena > 0.86 ? 14 : 0;
      int fuga = y < 3 || y > 124 ? 70 : 0;                                                  // giunto tra un rocchio e l'altro
      int r = 222 + d - scuro - fuga, g = 208 + d - scuro - fuga, b = 184 + d - scuro - fuga;
      bmp.SetPixel(x, y, Color.FromArgb(Math.Clamp(r, 0, 255), Math.Clamp(g, 0, 255), Math.Clamp(b, 0, 255)));
    }
    bmp.Save(png, ImageFormat.Png);
  }

}
