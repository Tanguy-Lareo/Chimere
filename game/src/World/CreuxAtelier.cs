using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.World;

/// <summary>
/// Au bout de la grande salle, l'atelier : une bête colossale, inachevée, pendue à la voûte par ses fils. Devant, la peau est
/// posée, en pièces de plusieurs espèces ; derrière, l'os attend. Tout est maillé avec la roche et reçoit la même lumière cuite.
/// </summary>
public partial class Entrailles
{
    static readonly Color Fil = new(0.30f, 0.74f, 0.68f);
    static readonly Color[] Cuirs = { new(0.33f, 0.235f, 0.17f), new(0.31f, 0.31f, 0.33f), new(0.49f, 0.40f, 0.29f), new(0.27f, 0.265f, 0.225f), new(0.44f, 0.295f, 0.26f), new(0.20f, 0.17f, 0.165f) };

    /// <summary>Un fil tendu, à peine lumineux.</summary>
    static void Tend(Facettes f, Random r, Vector3 a, Vector3 b, float t, float lueur = 0.13f, float mou = 0f)
    {
        var m = a.Lerp(b, 0.5f) + Vector3.Down * mou; f.Tube(mou > 0 ? new[] { a, a.Lerp(m, 0.5f) + Vector3.Down * mou * 0.25f, m, m.Lerp(b, 0.5f) + Vector3.Down * mou * 0.25f, b } : new[] { a, b }, mou > 0 ? new[] { t, t, t, t, t } : new[] { t, t }, 3, Lueur(Fil.Lerp(Os, lueur < 0.3f ? 0.45f : 0.1f), lueur), r, 0.05f, 0.05f);
    }

    /// <summary>Os long, renflé aux deux bouts.</summary>
    static void OsLong(Facettes f, Random r, Vector3 a, Vector3 b, float t)
    {
        var d = b - a; f.Tube(new[] { a - d * 0.03f, a + d * 0.04f, a + d * 0.16f, a + d * 0.52f, a + d * 0.84f, b - d * 0.04f, b + d * 0.03f }, new[] { t * 0.8f, t * 1.75f, t * 0.95f, t * 0.72f, t * 0.95f, t * 1.6f, t * 0.7f }, 6, Nu(r, Os, 0.08f), r, 0.14f, 0.14f);
    }

    /// <summary>Couture : un fil qui court et ses points en travers.</summary>
    static void Couture(Facettes f, Random r, Vector3 a, Vector3 b, Vector3 n)
    {
        var d = b - a; float l = d.Length(); if (l < 0.05f) return; d /= l; n = n.Normalized(); var v = n.Cross(d).Normalized(); f.Tube(new[] { a + n * 0.02f, b + n * 0.02f }, new[] { 0.018f, 0.018f }, 3, Lueur(Fil, 0.34f), r, 0.1f, 0.05f);
        for (float s = 0.12f; s < l; s += 0.24f) { var p = a + d * s + n * 0.03f; var w = v * 0.10f + d * 0.03f; f.Tube(new[] { p - w - n * 0.03f, p + n * 0.02f, p + w - n * 0.03f }, new[] { 0.012f, 0.016f, 0.012f }, 3, Lueur(Fil, 0.44f), r, 0.1f, 0.05f); }
    }

    void Atelier(Facettes dur, Facettes mou, Random r)
    {
        var o = M.Atelier; var u = M.AtelierU; var ez = new Vector3(u.X, 0, u.Y); var ex = new Vector3(u.Y, 0, -u.X); M.Lit(o, out var co); float sol = Sol(o, co.F), voute = M.Plafond(o, co) - sol + 1f; var f = new Facettes(); var g = new Facettes();
        // Repère du lieu : x en travers, z vers celui qui vient, y depuis le sol du centre.
        float Bas(float x, float z) { var p = ex * x + ez * z; return Sol(o + new Vector2(p.X, p.Z), sol) - sol; }
        const float H = 5.0f; Vector3 Echine(float s) => new(Mathf.Lerp(-4.0f, 3.1f, s), H + 0.55f * Mathf.Sin(s * 3.0f) + 0.15f * Mathf.Sin(s * 9f), 0.25f * Mathf.Sin(s * 4f));
        // L'échine, d'un bout à l'autre, la queue qui pend.
        for (int i = 0; i < 26; i++)
        {
            float s = i / 25f; var p = Echine(s); float t = 0.17f + 0.06f * Mathf.Sin(s * 3f); f.Tube(new[] { p + Vector3.Left * 0.12f, p, p + Vector3.Right * 0.12f }, new[] { t * 0.8f, t, t * 0.75f }, 6, Nu(r, Os), r, 0.14f); if (s < 0.6f) f.Tube(new[] { p, p + new Vector3(-0.10f, t * 2.5f, 0) }, new[] { t * 0.5f, 0f }, 4, Nu(r, Os), r, 0.1f);
        }
        for (int i = 0; i < 15; i++) { float s = i / 15f; var p = new Vector3(-4.2f - 2.3f * s, H - 0.1f - 2.9f * s * s, 0.7f * Mathf.Sin(s * 3f)); float t = Mathf.Lerp(0.16f, 0.05f, s); var q = new Vector3(-0.09f, -0.10f * s, 0.05f); f.Tube(new[] { p - q, p, p + q }, new[] { t * 0.8f, t, t * 0.7f }, 5, Nu(r, Os), r, 0.14f); }
        // Côtes nues à l'arrière, quelques-unes manquent encore.
        for (int i = 0; i < 9; i++) for (int c = -1; c <= 1; c += 2)
        {
            if (i == 6 && c == 1 || i == 2 && c == -1) continue; var e = Echine(0.20f + i * 0.052f); float b = 1.05f + 0.25f * Mathf.Sin(i * 0.4f); int k = i == 4 && c == 1 ? 4 : 7; var pts = new Vector3[k]; var rs = new float[k];
            for (int j = 0; j < k; j++) { float a = j / 6f * 2.75f; pts[j] = e + new Vector3(-0.09f * j, (Mathf.Cos(a) - 1) * b * 0.92f, c * Mathf.Sin(a) * b); rs[j] = Mathf.Lerp(0.085f, 0.04f, j / 6f); } if (k == 7) rs[6] = 0; f.Tube(pts, rs, 5, Nu(r, Os), r, 0.1f, 0.12f);
        }
        // Bassin et pattes arrière : os d'espèces différentes, un sabot, une griffe.
        var han = Echine(0.02f); f.Enveloppe(new[] { new Vector3(-0.5f, 0.30f, 0.55f), new(0.5f, 0.35f, 0.75f), new(0.3f, -0.55f, 0.55f), new(-0.55f, -0.65f, 0.35f), new(-0.5f, 0.30f, -0.55f), new(0.5f, 0.35f, -0.75f), new(0.3f, -0.55f, -0.55f), new(-0.55f, -0.65f, -0.35f), new(0.1f, 0.62f, 0f) }.Select(v => v + han).ToList(), (_, n) => Nu(r, Os, 0.16f));
        for (int c = -1; c <= 1; c += 2)
        {
            var a = han + new Vector3(0, -0.35f, 0.68f * c); var ge = a + new Vector3(c > 0 ? 0.65f : 0.45f, c > 0 ? -1.45f : -1.35f, 0.18f * c); var ja = ge + new Vector3(c > 0 ? -0.75f : -0.6f, -1.25f, 0); var pi = ja + new Vector3(0.25f, -0.95f, 0); OsLong(f, r, a, ge, 0.135f); OsLong(f, r, ge + new Vector3(0, -0.10f, 0), ja, 0.105f); if (c < 0) OsLong(f, r, ja, pi, 0.085f);
            if (c < 0) f.Tube(new[] { pi, pi + new Vector3(0.05f, -0.20f, 0), pi + new Vector3(0.14f, -0.42f, 0) }, new[] { 0.10f, 0.15f, 0.21f }, 6, new Color(0.12f, 0.105f, 0.10f), r, 0.1f);
            else { OsLong(f, r, ja, pi, 0.10f); for (int d = -1; d <= 1; d++) f.Tube(new[] { pi, pi + new Vector3(0.30f, -0.12f, 0.17f * d), pi + new Vector3(0.52f, -0.42f, 0.24f * d) }, new[] { 0.075f, 0.065f, 0f }, 4, Nu(r, Os), r); }
            Tend(g, r, ja, new Vector3(ja.X + 0.2f, voute, ja.Z * 1.5f), 0.016f);
        }
        // La peau : un tronc, un cou, un masque. Chaque pan vient d'une bête ; où deux pans se touchent, une couture.
        var axe = new[] { Echine(0.63f), Echine(0.76f), Echine(0.90f), new Vector3(3.55f, H + 0.35f, 0.15f), new Vector3(4.35f, H + 0.95f, 0.45f), new Vector3(4.95f, H + 1.30f, 0.95f) }; var ry = new[] { 1.02f, 1.18f, 1.10f, 0.86f, 0.60f, 0.52f }; var rz = new[] { 1.02f, 1.20f, 1.16f, 0.82f, 0.52f, 0.46f }; const int n = 12;
        var an = new Vector3[axe.Length][]; for (int i = 0; i < axe.Length; i++)
        {
            var d = (axe[Mathf.Min(i + 1, axe.Length - 1)] - axe[Mathf.Max(i - 1, 0)]).Normalized(); var z = d.Cross(Vector3.Up).Normalized(); var y = z.Cross(d).Normalized(); var ce = axe[i] - y * ry[i] * 0.72f; an[i] = new Vector3[n];
            for (int k = 0; k < n; k++) { float a = k * Mathf.Tau / n; an[i][k] = ce + (y * Mathf.Cos(a) * ry[i] + z * Mathf.Sin(a) * rz[i]) * R(r, 0.92f, 1.08f) + (i == 0 ? Vector3.Left * (k % 2 == 0 ? R(r, 0.35f, 1.0f) : R(r, -0.25f, 0.1f)) : Vector3.Zero); }
        }
        var germes = Enumerable.Range(0, 7).Select(i => (p: new Vector2(R(r, 0, 5), R(r, 0, n)), c: Cuirs[i % Cuirs.Length])).ToArray(); int Pan(int i, int k) { int m = 0; float best = 99; for (int j = 0; j < germes.Length; j++) { float dk = Mathf.Abs(k + 0.5f - germes[j].p.Y); dk = Mathf.Min(dk, n - dk); float q = new Vector2((i + 0.5f - germes[j].p.X) * 1.5f, dk * 0.75f).Length(); if (q < best) { best = q; m = j; } } return m; }
        for (int i = 0; i < axe.Length - 1; i++) for (int k = 0; k < n; k++)
        {
            int k1 = (k + 1) % n; var A = an[i][k]; var B = an[i][k1]; var C = an[i + 1][k]; var D = an[i + 1][k1]; var ce = (axe[i] + axe[i + 1]) * 0.5f + Vector3.Down * ry[i] * 0.7f; int p = Pan(i, k); var c = germes[p].c; if (i == 1 && k == 4) { /* un pan n'est pas encore posé : on voit dedans */ continue; }
            foreach (var (x, y, z) in new[] { (A, B, C), (B, D, C) }) { f.TriDehors(x, y, z, ce, Nu(r, c, 0.16f)); f.TriDehors(x, z, y, ce + ((x + y + z) / 3f - ce) * 2f, Facettes.Nuance(Plaie, 0.55f)); }
            var no = (A + B + C + D) / 4f - ce; if (Pan(i, k1) != p) Couture(g, r, B, D, no); if (i < axe.Length - 2 && Pan(i + 1, k) != p) Couture(g, r, C, D, no);
        }
        for (int k = 0; k < n; k++) if (k % 2 == 0) Tend(g, r, an[0][k], an[0][k] + new Vector3(-R(r, 0.5f, 1.2f), R(r, -0.5f, 0.1f), 0), 0.014f, 0.5f, 0.12f);   // les fils du dernier point, laissés là
        // Patte avant de face : un bras velu, une main trop fine ; de l'autre côté, une aile d'os à demi tendue.
        var ep = axe[1] + new Vector3(0.25f, -0.85f, 1.0f); var cd = ep + new Vector3(0.1f, -1.25f, 0.55f); var po = cd + new Vector3(0.75f, -1.05f, 0.25f); f.Tube(new[] { ep + new Vector3(0, 0.35f, -0.35f), ep, ep.Lerp(cd, 0.55f), cd, cd.Lerp(po, 0.35f), po }, new[] { 0.45f, 0.42f, 0.30f, 0.22f, 0.25f, 0.13f }, 8, Cuirs[5], r, 0.14f, 0.2f);
        for (int i = 0; i < 4; i++) { var w = new Vector3(0.10f + 0.12f * i, 0, 0.14f - 0.09f * i); f.Tube(new[] { po + w * 0.5f, po + w + Vector3.Down * 0.30f, po + w * 1.1f + Vector3.Down * (0.62f - 0.06f * i) + Vector3.Left * 0.12f }, new[] { 0.055f, 0.045f, 0f }, 5, Cuirs[5], r, 0.1f); } Couture(g, r, ep + new Vector3(-0.42f, -0.10f, 0.1f), ep + new Vector3(0.42f, -0.10f, 0.12f), Vector3.Back); Tend(g, r, po, new Vector3(po.X + 0.5f, voute, po.Z + 0.8f), 0.018f); Tend(g, r, cd, new Vector3(cd.X - 0.4f, voute, cd.Z + 0.5f), 0.018f);
        var ai = axe[1] + new Vector3(0, -0.1f, -0.9f); var ac = ai + new Vector3(-0.6f, 1.7f, -1.5f); var ap = ac + new Vector3(1.2f, 1.6f, -0.9f); OsLong(f, r, ai, ac, 0.11f); OsLong(f, r, ac, ap, 0.085f); var bouts = new[] { ap + new Vector3(2.4f, 0.3f, -0.5f), ap + new Vector3(1.6f, -1.7f, -0.6f), ap + new Vector3(0.3f, -2.7f, -0.3f), ai + new Vector3(-0.7f, -0.6f, -0.9f) };
        for (int i = 0; i < 3; i++) f.Tube(new[] { ap, ap.Lerp(bouts[i], 0.5f) + Vector3.Up * 0.12f, bouts[i] }, new[] { 0.06f, 0.04f, 0f }, 4, Nu(r, Os), r, 0.1f); for (int i = 0; i < 3; i++) { var x = i == 2 ? ac : ap; var m = bouts[i].Lerp(bouts[i + 1], 0.5f).Lerp(x, 0.35f); var c = Lueur(new Color(0.36f, 0.25f, 0.23f), 0.05f); if (i != 1) { Deux(g, x, bouts[i], m, c, c, c); Deux(g, x, m, bouts[i + 1], c, c, c); } else Deux(g, x, bouts[i], bouts[i].Lerp(x, 0.45f) + Vector3.Down * 0.4f, c, c, c); }
        Tend(g, r, ap, new Vector3(ap.X + 0.2f, voute, ap.Z), 0.02f); Tend(g, r, bouts[0], new Vector3(bouts[0].X, voute, bouts[0].Z), 0.014f);
        // La tête : l'os de face, la peau rabattue sur la nuque, pas encore cousue.
        var te = new Transform3D(new Basis(Vector3.Up, 2.45f) * new Basis(Vector3.Right, -0.30f), axe[^1] + new Vector3(0.35f, -0.62f, 0.5f)).ScaledLocal(Vector3.One * 2.3f); f.Ajoute(Modeles.Crane(M.Graine), te, 0.86f); var orb = te * new Vector3(0, 0.21f, -0.04f); var ori = te.Basis.X.Normalized();
        foreach (float c in new[] { -1f, 1f }) { var p = orb + ori * c * 0.45f; var n2 = ori * c; Fente(g, r, p, n2, te.Basis.Z.Normalized(), 0.10f, 0.07f, Fil); }
        foreach (var p in new[] { te * new Vector3(0, 0.36f, 0), te * new Vector3(0, 0.15f, -0.62f) }) Tend(g, r, p, new Vector3(p.X + R(r, -0.4f, 0.4f), voute, p.Z + R(r, -0.3f, 0.3f)), 0.02f);
        for (int i = 0; i < 8; i++) { var p = Echine(0.04f + i * 0.12f) + Vector3.Up * 0.15f; Tend(g, r, p, new Vector3(p.X + R(r, -0.8f, 0.8f), voute, p.Z + R(r, -0.9f, 0.9f)), R(r, 0.010f, 0.018f)); }
        for (int i = 0; i < 9; i++) { float x = R(r, -4.5f, 5.5f), z = R(r, -2.5f, 3.4f), y = R(r, 2.6f, 6f); Tend(g, r, new Vector3(x, y, z), new Vector3(x, voute, z), 0.008f, 0.12f); f.Tube(new[] { new Vector3(x, y + 0.02f, z), new(x, y - 0.18f, z), new(x + 0.11f, y - 0.28f, z), new(x + 0.18f, y - 0.14f, z) }, new[] { 0.016f, 0.02f, 0.02f, 0f }, 4, Os, r, 0.05f); }   // des crochets vides
        // La table : une dalle, des crânes rangés par taille, une place au bout.
        float ty = Bas(0.4f, 3.7f); var pierre = new Color(0.31f, 0.30f, 0.31f); f.Enveloppe(Enumerable.Range(0, 16).Select(i => new Vector3(0.4f + 2.5f * Mathf.Cos(i * 0.785f + 0.3f) * (i < 8 ? 1f : 0.86f) * R(r, 0.9f, 1.08f), ty + (i < 8 ? 0.62f : -0.3f), 3.7f + 0.85f * Mathf.Sin(i * 0.785f + 0.3f) * R(r, 0.9f, 1.08f))).ToList(), (_, _) => Nu(r, pierre, 0.1f)); dur.Ajoute(f, Repere()); f = new Facettes();
        for (int i = 0; i < 6; i++) { float t = 0.42f + 0.13f * i; f.Ajoute(Modeles.Crane(40 + i), new Transform3D(new Basis(Vector3.Up, Mathf.Pi + R(r, -0.12f, 0.12f)), new Vector3(-1.35f + i * 0.58f, ty + 0.62f, 3.55f)).ScaledLocal(Vector3.One * t), R(r, 0.7f, 1f)); }
        // Aiguilles d'os fichées en terre, bobines, peaux tendues.
        for (int i = 0; i < 4; i++)
        {
            float x = new[] { -3.4f, 3.3f, 4.6f, -5.2f }[i], z = new[] { 2.9f, 3.5f, 1.8f, 1.2f }[i], h = R(r, 1.9f, 2.9f); var b = new Vector3(x, Bas(x, z) - 0.25f, z); var d = new Vector3(R(r, -0.22f, 0.22f), 1, R(r, -0.2f, 0.2f)).Normalized(); var t = b + d * h; var v = d.Cross(Vector3.Back).Normalized();
            f.Tube(new[] { b, b + d * h * 0.4f, b + d * h * 0.82f }, new[] { 0.015f, 0.055f, 0.06f }, 5, Nu(r, Os), r, 0.05f); foreach (float c in new[] { -1f, 1f }) f.Tube(new[] { b + d * h * 0.80f, b + d * h * 0.90f + v * 0.085f * c, t }, new[] { 0.045f, 0.028f, 0.034f }, 4, Nu(r, Os), r, 0.05f);
            Tend(g, r, b + d * h * 0.9f, i < 2 ? an[i + 1][i == 0 ? 7 : 5] : new Vector3(x + 0.6f, Bas(x + 0.6f, z + 0.5f) + 0.03f, z + 0.5f), 0.016f, 0.55f, 0.5f);
        }
        for (int i = 0; i < 5; i++) { float a = 0.5f + i * 0.62f, x = -4.4f + 0.9f * Mathf.Cos(a * 3f), z = 3.6f - i * 0.55f, y = Bas(x, z); foreach (float h in new[] { 0.05f, 0.46f }) f.Tube(new[] { new Vector3(x, y + h - 0.05f, z), new Vector3(x, y + h + 0.05f, z) }, new[] { 0.24f, 0.22f }, 8, Nu(r, Os), r, 0.12f); g.Tube(new[] { new Vector3(x, y + 0.08f, z), new(x, y + 0.24f, z), new(x, y + 0.44f, z) }, new[] { 0.17f, 0.15f, 0.17f }, 8, Lueur(Fil, i % 2 == 0 ? 0.18f : 0.07f), r, 0.05f, 0.2f); }
        for (int i = 0; i < 3; i++)
        {
            float x = new[] { 5.6f, 6.1f, -6.1f }[i], z = new[] { 3.4f, 0.4f, -0.6f }[i], y = Bas(x, z), a = new[] { -0.7f, -1.25f, 1.2f }[i]; var b = new Transform3D(new Basis(Vector3.Up, a), new Vector3(x, y, z)); var c = Cuirs[(i * 2 + 2) % Cuirs.Length];
            foreach (float s in new[] { -1f, 1f }) f.Tube(new[] { b * new Vector3(s * 0.95f, -0.2f, 0), b * new Vector3(s * 1.15f, 1.0f, 0), b * new Vector3(s * 0.75f, 2.1f, 0), b * new Vector3(-s * 0.1f, 2.45f, 0) }, new[] { 0.075f, 0.065f, 0.05f, 0f }, 5, Nu(r, Os), r, 0.1f);
            var pe = new[] { new Vector3(-0.15f, 1.95f, 0.03f), new(0.42f, 1.72f, 0), new(0.70f, 1.15f, 0.05f), new(0.55f, 0.55f, 0), new(0.85f, 0.18f, 0.03f), new(0.12f, 0.45f, 0.06f), new(-0.72f, 0.22f, 0), new(-0.58f, 0.85f, 0.05f), new(-0.80f, 1.42f, 0) }.Select(v => b * v).ToArray(); var ce = b * new Vector3(0, 1.1f, 0.14f);
            for (int k = 0; k < pe.Length; k++) { var q = Nu(r, c, 0.18f); Deux(g, ce, pe[k], pe[(k + 1) % pe.Length], q, q, Facettes.Nuance(q, 0.8f)); if (k % 2 == 0) { var bo = b * new Vector3(Mathf.Sign((b.AffineInverse() * pe[k]).X) * 1.05f, (b.AffineInverse() * pe[k]).Y + 0.1f, 0); Tend(g, r, pe[k], bo, 0.010f, 0.45f); } }
        }
        // Le harnais : des sangles vides, ouvertes, à hauteur de bête.
        for (int i = 0; i < 3; i++) { float x = 1.35f + 0.42f * i; var an2 = Anneau(new Vector3(x, ty + 1.75f, 3.7f), new Basis(Vector3.Forward, Vector3.Right, Vector3.Up), 10, 0, _ => 0.44f - 0.04f * i, _ => 0); for (int k = 0; k < 10; k++) if (k != 3) g.Tube(new[] { an2[k], an2[(k + 1) % 10] }, new[] { 0.015f, 0.015f }, 3, Lueur(Fil, 0.40f), r, 0.05f); Tend(g, r, an2[0], new Vector3(x, voute, 3.4f), 0.012f); Tend(g, r, an2[5], new Vector3(x, voute, 4f), 0.012f); }
        Transform3D Repere() => new(new Basis(ex, Vector3.Up, ez), new Vector3(o.X, sol, o.Y)); mou.Ajoute(f, Repere()); mou.Ajoute(g, Repere());
    }

    /// <summary>Tanière : un cercle d'os et de fils arrachés ; chez les chasseurs, ce qui reste des autres.</summary>
    void Taniere(Facettes f, Random r, Vector2 p, bool chasse)
    {
        float ray = chasse ? 1.9f : 1.5f; var bois = new Color(0.27f, 0.22f, 0.19f); float y0 = Sol(p, 0);
        for (int i = 0; i < 34; i++)
        {
            float a = i * Mathf.Tau / 34 + R(r, 0, 0.2f), q = ray * R(r, 0.86f, 1.12f), t = R(r, 0.45f, 0.85f), y = 0.05f + 0.10f * (i % 4); Vector3 P(float da, float dq, float dy) { var v = p + new Vector2(Mathf.Cos(a + da), Mathf.Sin(a + da)) * (q + dq); return new Vector3(v.X, y0 + y + dy, v.Y); }
            bool os = chasse && r.NextDouble() < 0.5; f.Tube(new[] { P(-t / ray, 0.06f, 0), P(0, 0.12f, 0.11f), P(t / ray, -0.02f, 0.02f) }, new[] { 0.035f, os ? 0.05f : 0.055f, 0.02f }, 5, Nu(r, os ? Os : bois, 0.2f), r);
        }
        if (!chasse) { for (int i = 0; i < 4; i++) { var q = p + new Vector2(R(r, -0.5f, 0.5f), R(r, -0.5f, 0.5f)); Oeuf(f, r, new Vector3(q.X, y0 + 0.06f, q.Y), 0.12f, Froid); } return; }
        for (int i = 0; i < 3; i++)
        {
            float a = i * 2.2f + R(r, 0, 1), l = ray + R(r, 1.0f, 2.2f); var q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * l; if (Libre(q) < 0.8f) continue; float t = R(r, 0.5f, 0.95f); var lit = new Facettes(); lit.Ajoute(Modeles.Carcasse(r.Next(900), t), new Transform3D(new Basis(Vector3.Up, R(r, 0, 6.28f)) * new Basis(Vector3.Back, R(r, 0.2f, 1.3f)), new Vector3(q.X, Sol(q, y0) - 0.28f * t, q.Y)), 0.85f);
            // Des chairs encore dessus.
            f.Ajoute(lit, Transform3D.Identity); for (int k = 0; k < 7; k++) { var v = lit.V[r.Next(lit.V.Count)]; if (v.Y > y0 + 0.35f) Lambeau(f, r, v, new Vector3(R(r, -1, 1), 0, R(r, -1, 1)).Normalized(), Vector3.Right, R(r, 0.15f, 0.4f), R(r, 0.03f, 0.08f), Plaie); }
        }
        for (int i = 0; i < 4; i++) { float a = R(r, 0, 6.28f), l = ray * R(r, 0.2f, 1.7f); var q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * l; if (Libre(q) > 0.4f) f.Ajoute(Modeles.Crane(r.Next(900)), new Transform3D(new Basis(Vector3.Up, R(r, 0, 6.28f)) * new Basis(Vector3.Back, R(r, -0.6f, 0.6f)), new Vector3(q.X, Sol(q, y0) - 0.03f, q.Y)).ScaledLocal(Vector3.One * R(r, 0.5f, 1.1f)), R(r, 0.7f, 0.95f)); }
    }
}

public partial class Planete
{
    /// <summary>Un atelier au fond de chaque montagne creuse, ajouté après tous les autres lieux : ils gardent leur rang.</summary>
    void PlaceAteliers()
    {
        foreach (var m in Massifs)
        {
            if (!m.AUnAtelier) continue; var rn = new Random(m.Graine * 3 + 1); m.Lit(m.Atelier, out var c); var q = m.Atelier + m.AtelierU * 5.4f;
            Lieux.Add(new Lieu { Id = Lieux.Count, Graine = m.Graine, Genre = GenreMystere.Atelier, Fond = m, Dir = m.Plan.De(q), Altitude = m.Lit(q, out var c2) ? c2.F : c.F, Emprise = 8f, Region = m.Region, Nom = Mysteres.Nom(GenreMystere.Atelier, rn), Recit = Mysteres.Recit(GenreMystere.Atelier, rn) });
        }
    }
}

public partial class Entrailles
{
    // La chose : salle, direction de son milieu, demi-largeur, hauteur, saillie. Choisie avec les foyers, taillée à la demande.
    Salle _chezElle; Vector2 _verselle; float _demi, _dresse, _saille;

    /// <summary>Rayon de la paroi, vu du milieu de la salle, à une hauteur donnée.</summary>
    float Fond(Vector2 u, float y) { for (float l = _chezElle.R * 0.35f; l < _chezElle.R + 6f; l += 0.12f) { var a = _chezElle.P + u * l; if (!M.Lit(a, out var c) || M.Vide(a, Mathf.Max(y, c.F + 0.6f), c) > -0.05f) return l; } return _chezElle.R + 6f; }

    void PlaceChose()
    {
        _chezElle = M.Salles.FirstOrDefault(s => s.Fond) ?? M.Salles[^1]; var o = _chezElle; float mieux = -9f; for (int i = 0; i < 48; i++) { float a = i * Mathf.Tau / 48, l = 99f; for (int k = -2; k <= 2; k++) l = Mathf.Min(l, M.Passage(o, o.P + Vector2.FromAngle(a + k * 0.16f) * o.R * 0.9f)); if (l > mieux) { mieux = l; _verselle = Vector2.FromAngle(a); } }
        _demi = Mathf.Min(o.R * 0.75f, 7.5f); _dresse = Mathf.Min(o.H * 0.72f, 7f); _saille = Mathf.Min(o.R * 0.24f, 2.5f);
        for (int k = -2; k <= 2; k++) { var u = _verselle.Rotated(k * 0.36f * _demi / o.R); Pieds.Add((o.P + u * (Fond(u, o.F + 1f) + 0.4f), _saille * (Mathf.Abs(k) == 2 ? 0.8f : 1.2f))); }
        Foyers.RemoveAll(f => f.Sorte != Sorte.Cloche && Pieds.TakeLast(5).Any(p => p.Item1.DistanceTo(new Vector2(f.P.X, f.P.Z)) < p.Item2 + 0.7f));
    }

    /// <summary>La masse prise dans la paroi de la salle du fond : un flanc qui gonfle la roche, des côtes, un bras replié, une paupière. Rend sa place (repère de la planète) et le point d'où elle respire.</summary>
    public Piece Chose(out Vector3 siege, out Vector3 centre, out Vector3 visage)
    {
        var o = _chezElle; var u0 = _verselle; var r = new Random(M.Graine + 17); float F = o.F, W = _demi, H = _dresse, P = _saille; const int nu = 38, nv = 15; var f = new Facettes(); var gr = M.Graine; const float tx = 0.56f, ty = 0.33f;
        Vector3 V3(Vector2 a, float y) => new(a.X, y, a.Y); Vector3 Ez(float a) { var d = u0.Rotated(a * W / o.R); return new(-d.X, 0, -d.Y); }
        // La roche derrière, et de combien la chair la pousse : l'épaule haute, le ventre lourd, la tête basse, les bords perdus dans la pierre.
        float Pousse(float a, float b)
        {
            float bord = Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(a), 2.6f))), haut = 0.93f - 0.30f * Mathf.Abs(a + 0.25f), v = b / haut, dos = v >= 1 ? 0 : Mathf.Sqrt(1 - v * v) * (0.80f + 0.20f * Mathf.Sin(v * 2.6f));
            float tete = Mathf.Exp(-((a - tx) * (a - tx) / 0.045f + (b - ty) * (b - ty) / 0.050f)) * 0.55f, cou = -Mathf.Exp(-(a - 0.27f) * (a - 0.27f) / 0.006f) * 0.16f * dos;
            return P * (bord * (dos + tete * (v < 1.15f ? 1 : 0.4f)) + cou) + 0.22f * Bruit.Perlin(a * 5f, b * 4f, gr + 61) - 0.55f * (1 - bord * Mathf.Min(1, dos * 2f));
        }
        var fond = new float[nu + 1, nv + 1]; for (int i = 0; i <= nu; i++) for (int j = 0; j <= nv; j++) fond[i, j] = Fond(u0.Rotated((i / (float)nu * 2 - 1) * W / o.R), F - 0.1f + Mathf.Max(0.3f, j / (float)nv * H));
        float Mur(float a, float b) { float x = Mathf.Clamp((a + 1) / 2 * nu, 0, nu - 0.001f), y = Mathf.Clamp(b * nv, 0, nv - 0.001f); int i = (int)x, j = (int)y; return Mathf.Lerp(Mathf.Lerp(fond[i, j], fond[i + 1, j], x - i), Mathf.Lerp(fond[i, j + 1], fond[i + 1, j + 1], x - i), y - j); }
        Vector3 S(float a, float b, float plus = 0) => V3(o.P + u0.Rotated(a * W / o.R) * (Mur(a, b) - Pousse(a, b) - plus), F - 0.35f + b * H);
        var chair = new Color(0.30f, 0.205f, 0.195f); var pale = new Color(0.47f, 0.36f, 0.33f);
        Color Teint(float a, float b, Vector3 p) { float k = 0.5f + 0.5f * Bruit.Perlin(p / 1.3f, gr + 63), c0 = 0.35f * Bruit.Lisse(0.1f, 0.9f, k); var c = chair.Lerp(pale, c0); return Nu(r, c.Lerp(Roche(Ez(a), p), Bruit.Lisse(0.72f, 0.98f, Mathf.Max(Mathf.Abs(a), b))), 0.12f); }
        // Mailles de travers, comme celles de la roche : ni rangs ni colonnes.
        const int mu = 21, mv = 8; var g = new Vector3[mu + 1, mv + 1]; var ga = new float[mu + 1, mv + 1]; var gb = new float[mu + 1, mv + 1];
        for (int j = 0; j <= mv; j++) for (int i = 0; i <= mu; i++) { bool li = i > 0 && i < mu, lj = j > 0 && j < mv; float a = ga[i, j] = Mathf.Clamp((i + (li ? R(r, -0.33f, 0.33f) + (j % 2 - 0.5f) * 0.3f : 0)) / mu * 2 - 1, -1, 1), b = gb[i, j] = (j + (lj ? R(r, -0.3f, 0.3f) : 0)) / (float)mv; g[i, j] = S(a, b); }
        for (int i = 0; i < mu; i++) for (int j = 0; j < mv; j++)
        {
            Vector3 A = g[i, j], B = g[i + 1, j], C = g[i, j + 1], D = g[i + 1, j + 1], dd = (A + D) * 0.5f - Ez(ga[i, j]) * 3f + Vector3.Down * 1.2f; var ca = Teint((ga[i, j] + ga[i + 1, j] + ga[i, j + 1]) / 3, (gb[i, j] + gb[i + 1, j] + gb[i, j + 1]) / 3, A); var cd = Teint((ga[i + 1, j] + ga[i, j + 1] + ga[i + 1, j + 1]) / 3, (gb[i + 1, j] + gb[i, j + 1] + gb[i + 1, j + 1]) / 3, D);
            if (A.DistanceTo(D) > B.DistanceTo(C)) { f.TriDehors(A, B, C, dd, ca); f.TriDehors(B, D, C, dd, cd); } else { f.TriDehors(A, B, D, dd, ca); f.TriDehors(A, D, C, dd, cd); }
        }
        // Les côtes, tendues sous la peau.
        for (int i = 0; i < 7; i++)
        {
            var l = new List<Vector3>(); var t = new List<float>(); float a = -0.66f + i * 0.125f, h = 0.93f - 0.30f * Mathf.Abs(a + 0.25f); for (int k = 0; k <= 6; k++) { float v = 0.16f + k * 0.115f; l.Add(S(a - 0.10f * v + 0.05f * Mathf.Sin(v * 3f), v * h, -0.02f)); t.Add((0.10f + 0.10f * Mathf.Sin(k / 6f * Mathf.Pi)) * W / 7.5f + 0.02f); }
            f.Tube(l, t, 6, Nu(r, pale.Lerp(chair, 0.25f), 0.1f), r, 0.12f, 0.12f);
        }
        // L'échine crève la peau, puis la roche.
        for (int i = 0; i < 13; i++) { float a = -0.80f + i * 0.085f, b = (0.93f - 0.30f * Mathf.Abs(a + 0.25f)) * 0.90f; var p = S(a, b, -0.1f); var ez = Ez(a); float t = R(r, 0.10f, 0.20f); f.Tube(new[] { p, p + (Vector3.Up + ez * 0.8f) * t * 1.6f, p + (Vector3.Up * 1.1f + ez * 0.6f) * t * 3.4f }, new[] { t * 1.4f, t * 0.9f, 0f }, 5, Nu(r, Os.Lerp(Peau, 0.55f), 0.15f), r, 0.14f); }
        // Un bras replié sous elle, trop long, et la main posée à plat devant.
        {
            var sol = (Vector3 p) => new Vector3(p.X, Sol(new Vector2(p.X, p.Z), F), p.Z); var ep = S(0.20f, 0.50f, -0.15f); var cd = S(0.02f, 0.16f, 0.75f); var po = sol(S(0.30f, 0f, 1.0f)) + Vector3.Up * 0.24f; f.Tube(new[] { ep, ep.Lerp(cd, 0.5f) + Ez(0.1f) * 0.32f, cd, cd.Lerp(po, 0.5f) + Ez(0.2f) * 0.12f, po }, new[] { 0.52f, 0.40f, 0.29f, 0.23f, 0.17f }, 8, Nu(r, chair.Lerp(pale, 0.3f)), r, 0.16f, 0.10f);
            var lat = new Vector3(-u0.Y, 0, u0.X); for (int k = 0; k < 4; k++) { var d = (Ez(0.3f) * (1f - 0.12f * k) + lat * (k - 1.2f) * 0.55f).Normalized(); float l = R(r, 0.75f, 1.0f); var m1 = po + d * l * 0.5f + Vector3.Up * 0.14f; var m2 = sol(po + d * l) + Vector3.Up * 0.06f; f.Tube(new[] { po, m1, m2 }, new[] { 0.12f, 0.085f, 0.06f }, 5, Nu(r, chair.Lerp(pale, 0.45f)), r, 0.14f); f.Tube(new[] { m2, m2 + d * 0.22f + Vector3.Up * 0.05f, m2 + d * 0.42f - Vector3.Up * 0.03f }, new[] { 0.058f, 0.036f, 0f }, 4, Nu(r, Os.Lerp(Peau, 0.6f)), r, 0.1f); }
        }
        // La paupière : deux lèvres de peau ; entre elles, éteinte tant qu'elle dort, la fente.
        var oe = S(tx, ty, 0.04f); var no = (S(tx + 0.05f, ty) - S(tx - 0.05f, ty)).Cross(S(tx, ty + 0.05f) - S(tx, ty - 0.05f)).Normalized(); if (no.Dot(Ez(tx)) < 0) no = -no; var lo = new Vector3(-u0.Y, 0, u0.X).Slide(no).Normalized(); var ha = no.Cross(lo).Normalized(); if (ha.Y < 0) ha = -ha; (lo, ha) = (lo * 0.95f + ha * 0.22f, ha); float to = Mathf.Min(0.95f, W * 0.13f); const int np = 9; var dans = oe - no * 2f; visage = oe;
        for (int s = -1; s <= 1; s += 2) for (int i = 0; i < np; i++)
        {
            // Rang 0 : le bord de la fente ; 1 : le bourrelet ; 2 : là où il se fond dans la joue.
            Vector3 L(int k, int e) { float a = k / (float)np * 2 - 1, x = Mathf.Sqrt(Mathf.Max(0, 1 - a * a * 0.97f)); return oe + lo * a * to * (1f + 0.22f * e) + ha * (s * to * x * (e == 0 ? 0.10f : e == 1 ? 0.30f : 0.66f) - 0.10f * to * a * a) + no * (e == 0 ? 0.10f : e == 1 ? 0.26f * (0.4f + 0.6f * x) : -0.08f); }
            Color c0 = Nu(r, new Color(0.22f, 0.09f, 0.085f)), c1 = Nu(r, pale.Lerp(chair, 0.4f)), c2 = Nu(r, chair); f.TriDehors(L(i, 0), L(i + 1, 0), L(i, 1), dans, c0, c0, c1); f.TriDehors(L(i + 1, 0), L(i + 1, 1), L(i, 1), dans, c0, c1, c1); f.TriDehors(L(i, 1), L(i + 1, 1), L(i, 2), dans, c1, c1, c2); f.TriDehors(L(i + 1, 1), L(i + 1, 2), L(i, 2), dans, c1, c2, c2);
// Le globe : ambre au milieu, sang au bord, et une fente noire en travers.
            Vector3 G(int k) => oe + no * 0.05f + lo * (k / (float)np * 2 - 1) * to * 0.97f - ha * 0.10f * to * Mathf.Pow(k / (float)np * 2 - 1, 2); float w = 1f - Mathf.Abs((i + 0.5f) / np * 2 - 1); var feu = i == np / 2 ? new Color(0.03f, 0.01f, 0.01f) : new Color(0.42f + 0.38f * w, 0.10f + 0.30f * w, 0.07f, 0.70f - 0.45f * w);
            f.TriDehors(L(i, 0) - no * 0.02f, L(i + 1, 0) - no * 0.02f, G(i), dans, feu); f.TriDehors(L(i + 1, 0) - no * 0.02f, G(i + 1), G(i), dans, feu);
        }
        // Des champignons lui sont venus sur l'épaule : elle dort depuis longtemps.
        for (int i = 0; i < 8; i++) { float a = R(r, -0.75f, 0.05f), b = R(r, 0.45f, 0.72f); Etagere(f, r, S(a, b, -0.08f), Ez(a), R(r, 0.14f, 0.34f), Froid.Lerp(Vert, 0.3f)); }
        var z = new Piece(); var mur = new Vector2(oe.X, oe.Z); var pres = Foyers.Where(q => new Vector2(q.P.X, q.P.Z).DistanceTo(mur) < q.Portee + W + 2f).ToList(); Cuit(z, f, pres, f.V.Count); Vector3 Pla(Vector3 p) => M.Plan.De(new Vector2(p.X, p.Z)) * (Pl.Rayon + p.Y);
        siege = Pla(V3(o.P + u0 * (Mur(0, 0.1f) - P - 1.9f), F)); centre = Pla(S(-0.2f, 0.35f) - Ez(-0.2f) * (P + 0.8f)); visage = Pla(oe); return z;
    }
}
