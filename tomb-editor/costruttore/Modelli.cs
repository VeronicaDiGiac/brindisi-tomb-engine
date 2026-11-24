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
    static readonly Vector3 Sole = Vector3.Normalize(new Vector3(-0.55f, 0.42f, -0.72f)); // sole basso da sud-ovest
    void Colora(Vector3 a, Vector3 b, Vector3 d, params Vector3[] punti) {
      var n = Vector3.Cross(b - a, d - a); n = n.LengthSquared() > 0 ? Vector3.Normalize(n) : Vector3.UnitY;
      float diretta = Math.Max(0, Vector3.Dot(n, Sole));
      foreach (var p in punti) {
        float contatto = p.Y < 1.2f ? 0.72f + 0.28f * Math.Clamp(p.Y / 1.2f, 0, 1) : 1f;   // base più scura
        if (n.Y < -0.5f) contatto *= 0.7f;                                                  // facce rivolte in basso
        Luce.Add(Math.Clamp((0.42f + 0.68f * diretta) * contatto, 0.25f, 1.1f));
      }
    }
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) {
      if (Ombreggia) Colora(a, b, d, a, b, c, d);
      int i = V.Count; V.AddRange(new[] { a * s, b * s, c * s, d * s });
      int t = T.Count; T.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
      F.Add(new[] { i, i + 1, i + 2, i + 3, t, t + 1, t + 2, t + 3 });
    }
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
    (float u0, float v0, float u1, float v1) Reg(int r) { float u0 = (r % 4) * 0.25f + 0.02f, v0 = 1 - ((r / 4) * 0.25f + 0.23f); return (u0, v0, u0 + 0.21f, v0 + 0.21f); }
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
  }

  // marmo chiaro con venature grigie e un po' di usura (originale)
  // atlante dell'arredo 4x4: 0 ferro, 1 legno, 2 tela crema, 3 tela terracotta, 4 marmo del tavolo, 5 ferro dei pali
  static void DisegnaArredo(string png) {
    var rnd = new Random(77);
    using var bmp = new Bitmap(128, 128, PixelFormat.Format32bppArgb);
    Color[] base_ = { Color.FromArgb(46, 44, 42), Color.FromArgb(120, 82, 52), Color.FromArgb(238, 228, 206), Color.FromArgb(184, 86, 58), Color.FromArgb(224, 220, 210), Color.FromArgb(58, 56, 54),
                      Color.FromArgb(255, 244, 214), Color.FromArgb(212, 196, 160), Color.FromArgb(112, 92, 70), Color.FromArgb(70, 112, 52), Color.FromArgb(150, 122, 78),
                      Color.FromArgb(246, 243, 234), Color.FromArgb(46, 88, 162), Color.FromArgb(234, 232, 226), Color.FromArgb(176, 180, 184) };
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
