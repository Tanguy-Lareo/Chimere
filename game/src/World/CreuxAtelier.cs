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
    /// <summary>La masse prise dans la paroi de la salle du fond : un flanc, des côtes, une échine, une paupière. Rend sa place (repère de la planète).</summary>
    public Piece Chose(out Vector3 siege, out Vector3 centre)
    {
        siege = centre = default; var o = M.Salles.FirstOrDefault(s => s.Fond) ?? M.Salles[^1]; var r = new Random(M.Graine + 17); float mieux = -9f, cap = 0;
        for (int i = 0; i < 36; i++) { float a = i * Mathf.Tau / 36, l = M.Passage(o, o.P + Vector2.FromAngle(a) * o.R * 0.9f); if (l > mieux) { mieux = l; cap = a; } }
        var u = Vector2.FromAngle(cap); var mur = o.P; for (float l = o.R * 0.4f; l < o.R + 4f; l += 0.2f) { mur = o.P + u * l; if (Libre(mur) < 0.15f) break; } if (!M.Lit(mur - u * 1.5f, out var c)) return null;
        var ez = new Vector3(-u.X, 0, -u.Y); var ex = new Vector3(-u.Y, 0, u.X); var pied = new Vector3(mur.X, c.F, mur.Y); float W = Mathf.Min(o.R * 0.55f, 4.6f), H = Mathf.Min(c.H * 0.62f, 4.3f), P = 2.1f; const int nu = 18, nv = 9; var f = new Facettes();
        // Le flanc : une outre couchée, plissée, plus haute à l'épaule. Le bord se perd dans la roche.
        Vector3 S(int i, int j)
        {
            float a = (i / (float)nu * 2 - 1), b = j / (float)nv, bosse = 1f + 0.10f * Bruit.Perlin(i * 0.55f, j * 0.7f, M.Graine + 61) + 0.05f * Bruit.Perlin(i * 1.7f, j * 1.4f, M.Graine + 62), dos = 1f - 0.22f * (a + 0.35f) * (a + 0.35f), pli = 0.08f * Mathf.Sin(a * 13f + b * 2f) * Mathf.Sin(b * Mathf.Pi);
            float bom = Mathf.Sqrt(Mathf.Max(0, 1 - a * a * a * a)) * Mathf.Sin(Mathf.Min(1f, b * 1.12f + 0.1f) * Mathf.Pi * 0.80f + 0.45f); return pied + ex * (a * W * (1f + 0.1f * b)) + Vector3.Up * (b * H * dos * bosse - 0.25f) + ez * (P * bom * bosse + pli - 0.75f);
        }
        var ce = pied - ez * 2.4f + Vector3.Up * H * 0.35f; Color Teint(Vector3 p, Vector3 n) { float k = 0.5f + 0.5f * Bruit.Perlin(p / 1.4f, M.Graine + 63); return Nu(r, Roche(n, p).Lerp(new Color(0.235f, 0.185f, 0.18f), 0.55f + 0.35f * k), 0.16f); }
        for (int i = 0; i < nu; i++) for (int j = 0; j < nv; j++) { Vector3 A = S(i, j), B = S(i + 1, j), C = S(i, j + 1), D = S(i + 1, j + 1); f.TriDehors(A, B, C, ce, Teint(A, ez)); f.TriDehors(B, D, C, ce, Teint(D, ez)); }
        // Côtes sous la peau, échine qui crève la roche.
        for (int i = 3; i < 13; i += 2) { var l = new List<Vector3>(); var t = new List<float>(); for (int j = 1; j < nv - 1; j++) { l.Add(S(i, j) + ez * 0.02f); t.Add(0.16f * Mathf.Sin(j / (float)nv * Mathf.Pi) + 0.03f); } f.Tube(l, t, 5, Nu(r, new Color(0.30f, 0.25f, 0.235f)), r, 0.12f, 0.12f); }
        for (int i = 1; i < nu; i++) { var p = S(i, nv) - Vector3.Up * 0.12f; float t = R(r, 0.10f, 0.19f); f.Tube(new[] { p, p + Vector3.Up * t * 1.6f + ez * 0.05f, p + Vector3.Up * t * 3.4f - ex * t * 1.2f }, new[] { t * 1.5f, t, 0f }, 5, Nu(r, Os.Lerp(Peau, 0.45f), 0.15f), r, 0.14f); }
        // La paupière : deux lèvres de peau ; entre elles, éteinte tant qu'elle dort, la fente.
        var oe = S(14, 4) + ez * 0.06f; var no = (S(15, 4) - S(13, 4)).Cross(S(14, 5) - S(14, 3)).Normalized(); if (no.Dot(ez) < 0) no = -no; var lo = ex.Slide(no).Normalized(); var ha = no.Cross(lo).Normalized(); if (ha.Y < 0) ha = -ha; float to = 0.62f; const int np = 7;
        for (int s = -1; s <= 1; s += 2) for (int i = 0; i < np; i++)
        {
            Vector3 L(int k, float e, float z) { float a = k / (float)np * 2 - 1; return oe + lo * a * to * (1f + 0.25f * e) + ha * (s * to * (0.05f + e * 0.42f) * Mathf.Sqrt(Mathf.Max(0, 1 - a * a * 0.96f)) - 0.12f * a) + no * z; }
            var pc = new Color(0.27f, 0.20f, 0.19f); f.TriDehors(L(i, 0, 0.16f), L(i + 1, 0, 0.16f), L(i, 1, -0.05f), ce, Nu(r, pc), Nu(r, pc), Nu(r, Peau)); f.TriDehors(L(i + 1, 0, 0.16f), L(i + 1, 1, -0.05f), L(i, 1, -0.05f), ce, Nu(r, pc), Nu(r, Peau), Nu(r, Peau));
            var feu = new Color(0.78f, 0.34f, 0.16f); float x = 1f - Mathf.Abs((i + 0.5f) / np * 2 - 1); var cf = new Color(feu.R * (0.4f + 0.8f * x), feu.G * (0.4f + 0.8f * x), feu.B * 0.8f, 1f - (0.35f + 0.6f * x)); var mi = oe + no * 0.05f; f.TriDehors(L(i, 0, 0.14f), L(i + 1, 0, 0.14f), mi + lo * ((i + 0.5f) / np * 2 - 1) * to * 0.8f, ce, cf);
        }
        // Des fils de champignons lui sont venus dessus : elle dort depuis longtemps.
        for (int i = 0; i < 9; i++) { var p = S(r.Next(2, nu - 2), r.Next(1, 6)); Etagere(f, r, p - ez * 0.05f, ez, R(r, 0.10f, 0.26f), Froid.Lerp(Vert, 0.3f)); }
        var z = new Piece(); var pres = Foyers.Where(q => new Vector2(q.P.X, q.P.Z).DistanceTo(mur) < q.Portee + 8f).ToList(); Cuit(z, f, pres, 0); siege = M.Plan.De(mur - u * 3.2f) * (Pl.Rayon + c.F); centre = M.Plan.De(new Vector2(ce.X, ce.Z)) * (Pl.Rayon + ce.Y); return z;
    }
}
