using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// La toile : la peau d'une créature vue par le peintre. Chaque facette porte un semis de points (trois au moins, plus si elle est
/// grande) ; chaque point garde une teinte, sa couverture et sa distance au bord de la zone peinte. Le shader retrouve ce bord
/// entre les points et le trace en ligne droite : la peinture se coupe net, comme une facette de plus, à toute distance.
/// Peindre ne touche jamais au maillage : seules deux petites images de données changent. Hors <see cref="Images"/>, calcul pur.
/// </summary>
public sealed class Toile
{
    public const int Large = 1024;
    /// <summary>Mailles visées pour une bête entière : à l'atelier et pour le joueur, puis pour une bête sauvage, vue de plus loin et assemblée en pleine partie.</summary>
    const int Cible = 42000, CibleSauvage = 15000;

    /// <summary>Une surface de la peau continue : trois coins par facette, espace créature.</summary>
    public record Etoffe(string Cle, bool Dur, Vector3[] P, Color[] C, float[] Repos, float[] Face, int[] Os, float[] Poids);

    const int PlusDePoints = (1 << 24) / 32 - 64;
    static int Finesse(Vector3[] p, int i, float maille) => Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(p[i].DistanceTo(p[i + 1]), Mathf.Max(p[i + 1].DistanceTo(p[i + 2]), p[i + 2].DistanceTo(p[i]))) / maille), 1, 31);
    static int Semis(int n) => (n + 1) * (n + 2) / 2;

    /// <summary>
    /// Donne à chaque facette son rang dans la toile et sa finesse, écrits dans le quatrième nombre de la place au repos (CUSTOM0).
    /// Ne dépend que de la géométrie : deux bêtes de même forme partagent leur maillage, quelle que soit leur peinture.
    /// </summary>
    public static void Numerote(IReadOnlyList<Etoffe> l, bool sauvage = false)
    {
        double aire = 0; foreach (var e in l) for (int i = 0; i < e.P.Length; i += 3) aire += (e.P[i + 1] - e.P[i]).Cross(e.P[i + 2] - e.P[i]).Length() * 0.5;
        float maille = Mathf.Clamp(Mathf.Sqrt((float)aire / (0.433f * (sauvage ? CibleSauvage : Cible))), 0.011f, 0.08f); int debut = 0;
        // Le rang et la finesse tiennent dans un seul nombre à virgule, exact jusqu'à 2^24 : une très grande peau prend une maille plus lâche.
        int Total() { long t = 0; foreach (var e in l) for (int i = 0; i < e.P.Length; i += 3) t += Semis(Finesse(e.P, i, maille)); return (int)Math.Min(t, int.MaxValue); }
        while (Total() > PlusDePoints && maille < 10f) maille *= 1.15f;
        foreach (var e in l)
            for (int i = 0; i < e.P.Length; i += 3)
            {
                int n = Finesse(e.P, i, maille); float code = debut * 32 + n; debut += Semis(n);
                for (int j = 0; j < 3; j++) e.Repos[4 * (i + j) + 3] = code;
            }
    }

    public readonly struct Facette
    {
        public readonly int Debut, Piece; public readonly byte N; public readonly Matieres Mat; public readonly bool Pupille; public readonly float Maille, Rayon, A; public readonly Vector3 Centre, Face, FaceLocale; public readonly Color Nature;
        public Facette(int debut, int piece, byte n, Matieres mat, bool pupille, float maille, float rayon, float a, Vector3 centre, Vector3 face, Vector3 faceLocale, Color nature)
            => (Debut, Piece, N, Mat, Pupille, Maille, Rayon, A, Centre, Face, FaceLocale, Nature) = (debut, piece, n, mat, pupille, maille, rayon, a, centre, face, faceLocale, nature);
        public int Fin => Debut + Semis(N);
    }

    public readonly Gabarit G;
    public readonly Facette[] F; public readonly int Points;
    readonly Gabarit.Repere[] _pieces; readonly int[][] _de;    // facettes de chaque pièce
    readonly Vector3[] _local;                                   // points, repère de leur pièce ; les centres des facettes suivent
    readonly Motifs.Lieu[] _lieu; readonly Motifs.Mesures _m = new();
    readonly Vector3[] _coin; readonly int[] _os; readonly float[] _poids;
    readonly byte[] _teinte, _enduit;                            // RVB couverture ; bord, lueur, lustre, nuance de la facette

    public Toile(Gabarit g, IReadOnlyList<Etoffe> l)
    {
        G = g; int nf = l.Sum(e => e.P.Length / 3); F = new Facette[nf]; _coin = new Vector3[3 * nf]; _os = new int[12 * nf]; _poids = new float[12 * nf];
        _pieces = l.Select(e => e.Cle).Distinct().Where(g.Reperes.ContainsKey).Select(k => g.Reperes[k]).ToArray(); var rang = _pieces.Select((r, i) => (r.Cle, i)).ToDictionary(x => x.Cle, x => x.i);
        int f = 0; var tri = new (Etoffe e, int i)[nf];
        foreach (var e in l) for (int i = 0; i < e.P.Length; i += 3) { tri[f] = (e, i); Points += Semis((int)e.Repos[4 * i + 3] & 31); f++; }
        _local = new Vector3[Points + nf]; _lieu = new Motifs.Lieu[Points + nf]; _teinte = new byte[4 * Points]; _enduit = new byte[4 * Points];
        Parallel.For(0, nf, k =>
        {
            var (e, i) = tri[k]; int code = (int)e.Repos[4 * i + 3], debut = code >> 5, n = code & 31; Vector3 a = e.P[i], b = e.P[i + 1], c = e.P[i + 2], m = (a + b + c) / 3;
            int p = rang.GetValueOrDefault(e.Cle, 0); var r = _pieces[p]; var face = new Vector3(e.Face[4 * i], e.Face[4 * i + 1], e.Face[4 * i + 2]);
            var mat = e.Dur ? Matieres.Corne : e.Face[4 * i + 3] > 2.5f ? Matieres.Poil : Matieres.Chair; var nature = e.C[i]; float clair = nature.R * 0.21f + nature.G * 0.72f + nature.B * 0.07f;
            float cote = Mathf.Max(a.DistanceTo(b), Mathf.Max(b.DistanceTo(c), c.DistanceTo(a))), alea = Motifs.Bruit(m * 911.7f + new Vector3(0.37f, 0.71f, 0.13f), 5);
            F[k] = new Facette(debut, p, (byte)n, mat, Slots.Base(r.Slot) == Slots.Yeux && clair < 0.03f, Mathf.Max(cote / n, 0.004f), Mathf.Max(m.DistanceTo(a), Mathf.Max(m.DistanceTo(b), m.DistanceTo(c))), alea, m, face, r.Sens(face), nature);
            for (int j = 0, o = debut; j <= n; j++) for (int q = 0; q + j <= n; q++, o++) { var x = a + (b - a) * ((float)q / n) + (c - a) * ((float)j / n); _local[o] = r.Local(x); _lieu[o].Q = x; }
            _local[Points + k] = r.Local(m); _lieu[Points + k].Q = m;
            Array.Copy(e.P, i, _coin, 3 * k, 3); if (e.Os != null) { Array.Copy(e.Os, 4 * i, _os, 12 * k, 12); Array.Copy(e.Poids, 4 * i, _poids, 12 * k, 12); }
            // Nuance de la facette : la couleur posée reste vivante, jamais un aplat de plastique.
            byte ton = (byte)(alea * 255); for (int o = debut; o < debut + Semis(n); o++) _enduit[4 * o + 3] = ton;
        });
        _de = Enumerable.Range(0, _pieces.Length).Select(_ => Array.Empty<int>()).ToArray();
        foreach (var x in Enumerable.Range(0, nf).GroupBy(k => F[k].Piece)) _de[x.Key] = x.ToArray();
        Situe();
        // Points de la pièce de repère inconnue : jamais peints, mais présents.
        Compose();
    }

    // ------------------------------------------------------------------ anatomie

    void Situe()
    {
        var zone = _pieces.Select(r => r.Slot switch
        {
            Slots.Corps => Motifs.Zone.Corps, Slots.Cou => Motifs.Zone.Cou, Slots.Tete or Slots.Bouche => Motifs.Zone.Tete, Slots.Queue => Motifs.Zone.Queue, Slots.Dos => Motifs.Zone.Dos,
            Slots.Avant or Slots.Milieu or Slots.Arriere or Slots.PiedAvant or Slots.PiedMilieu or Slots.PiedArriere => Motifs.Zone.Membre, _ => Motifs.Zone.Detail,
        }).ToArray();
        var haut = new float[_lieu.Length];
        Parallel.For(0, F.Length, k => { for (int o = F[k].Debut; o < F[k].Fin; o++) (_lieu[o].S, haut[o]) = G.Long(_lieu[o].Q, zone[F[k].Piece] == Motifs.Zone.Queue); int c = Points + k; (_lieu[c].S, haut[c]) = G.Long(_lieu[c].Q, zone[F[k].Piece] == Motifs.Zone.Queue); });

        // Du ventre au dos : épaisseur du tronc, relevée tranche par tranche sur la chair seule.
        const int tranches = 44; float s0 = float.MaxValue, s1 = float.MinValue, nez = float.MinValue; bool Tronc(int k) => F[k].Mat == Matieres.Chair && zone[F[k].Piece] is Motifs.Zone.Corps or Motifs.Zone.Cou or Motifs.Zone.Tete or Motifs.Zone.Queue;
        for (int k = 0; k < F.Length; k++) if (Tronc(k)) { float s = _lieu[Points + k].S; s0 = Mathf.Min(s0, s); s1 = Mathf.Max(s1, s); if (zone[F[k].Piece] == Motifs.Zone.Tete) nez = Mathf.Max(nez, s); }
        if (s1 <= s0) (s0, s1) = (-1, 1); float pas = (s1 - s0) / (tranches - 1);
        var lo = Enumerable.Repeat(float.MaxValue, tranches).ToArray(); var hi = Enumerable.Repeat(float.MinValue, tranches).ToArray();
        for (int k = 0; k < F.Length; k++) if (Tronc(k)) { int c = Points + k, i = Mathf.Clamp(Mathf.RoundToInt((_lieu[c].S - s0) / pas), 0, tranches - 1); lo[i] = Mathf.Min(lo[i], haut[c]); hi[i] = Mathf.Max(hi[i], haut[c]); }
        for (int i = 0; i < tranches; i++) if (lo[i] > hi[i]) (lo[i], hi[i]) = i > 0 ? (lo[i - 1], hi[i - 1]) : (-0.1f, 0.1f);
        for (int t = 0; t < 3; t++) foreach (var v in new[] { lo, hi }) { var o = (float[])v.Clone(); for (int i = 0; i < tranches; i++) v[i] = (o[Mathf.Max(i - 1, 0)] + 2 * o[i] + o[Mathf.Min(i + 1, tranches - 1)]) / 4; }

        // Derrière les hanches, le tronc se referme : le bas du ventre reste celui des flancs, sinon toute la croupe passerait pour du ventre.
        int han = Mathf.Clamp(Mathf.RoundToInt((0.22f * G.Dos - s0) / pas), 0, tranches - 1); for (int i = 0; i < han; i++) lo[i] = Mathf.Min(lo[i], lo[han]);

        _m.Dos = G.Dos; _m.Nez = nez > float.MinValue ? nez : s1; _m.Croupe = 0; _m.Yeux = G.Yeux.ToArray(); _m.Nuque = G.ATete ? G.Long(G.Tete, false).s : _m.Nez - 0.3f * G.Dos;
        var loin = new float[_pieces.Length]; for (int k = 0; k < F.Length; k++) loin[F[k].Piece] = Mathf.Max(loin[F[k].Piece], F[k].Centre.DistanceTo(_pieces[F[k].Piece].Attache));
        var hanche = _pieces.Select(r => G.Membres.TryGetValue(r.Cle, out var m) ? G.Long(m[0], false).s : 0f).ToArray();
        Parallel.For(0, F.Length, k =>
        {
            ref readonly var f = ref F[k]; int p = f.Piece; var r = _pieces[p]; float alea = f.A; var face = f.Face;
            void Un(int o)
            {
                ref var l = ref _lieu[o]; l.Z = zone[p]; l.A = alea; l.N = face; float u = Mathf.Clamp((l.S - s0) / pas, 0, tranches - 1.001f); int i = (int)u; u -= i; float a = Mathf.Lerp(lo[i], lo[i + 1], u), b = Mathf.Lerp(hi[i], hi[i + 1], u);
                l.H = Mathf.Clamp((haut[o] - a) / Mathf.Max(b - a, 0.02f), 0, 1);
                switch (l.Z)
                {
                    case Motifs.Zone.Membre when G.Membres.TryGetValue(r.Cle, out var m):
                    {
                        // Du haut du membre vers le bas : les rayures, verticales sur le flanc, tournent pour devenir des anneaux.
                        var (d, total, axe) = Gabarit.Membre(m, l.Q); l.L = Mathf.Clamp(d / total, 0, 1); float w = Mathf.SmoothStep(0.08f, 0.52f, l.L), vers = Mathf.Clamp((r.Droite ? axe.X - l.Q.X : l.Q.X - axe.X) / (0.035f * G.Dos), -1, 1);
                        l.S = Mathf.Lerp(l.S, hanche[p] - d, w); float flanc = 0.42f + 0.30f * vers; l.H = Mathf.Lerp(Mathf.Max(l.H, flanc), flanc, Mathf.SmoothStep(-0.02f, 0.16f, l.L)); l.E = Mathf.SmoothStep(0.15f, 1f, l.L); break;
                    }
                    case Motifs.Zone.Queue: l.L = G.QueueBase > s0 ? Mathf.Clamp((G.QueueBase - l.S) / Mathf.Max(G.QueueBase - s0, 0.05f), 0, 1) : 0; l.E = l.L; l.H = 0.30f + 0.70f * l.H; break;   // le dessous de la queue reste une fine bande
                    case Motifs.Zone.Detail: l.L = l.Q.DistanceTo(r.Attache) / Mathf.Max(loin[p], 0.01f); l.E = 0.25f + 0.75f * l.L; l.H = Mathf.Lerp(l.H, 0.8f, 0.7f); break;
                    case Motifs.Zone.Tete: l.E = Mathf.SmoothStep(0.35f, 1f, (l.S - _m.Nuque) / Mathf.Max(_m.Nez - _m.Nuque, 0.05f)); break;
                }
            }
            for (int o = f.Debut; o < f.Fin; o++) Un(o); Un(Points + k);
        });
    }

    // ------------------------------------------------------------------ zones d'une couche

    /// <summary>Points touchés par une couche : teinte (0 : aucune), proximité du bord, force. « I » nul : toute la toile.</summary>
    internal class Depot { public int[] I; public byte[] N, B, O; }
    readonly Dictionary<Couche, Depot> _depots = new(ReferenceEqualityComparer.Instance);

    bool Vise(Couche c, int k) => (c.Sur & F[k].Mat) != 0 && !F[k].Pupille && (c.Pieces.Length == 0 || Array.IndexOf(c.Pieces, _pieces[F[k].Piece].Slot) >= 0) && (Slots.Base(_pieces[F[k].Piece].Slot) != Slots.Yeux || c.Pieces.Length > 0);

    static byte Oct(float v) => (byte)Mathf.Clamp((int)(v * 255f + 0.5f), 0, 255);

    /// <summary>Usure : la teinte s'est écaillée par endroits, surtout au bord.</summary>
    static void Use(ref byte n, ref float bord, Vector3 q, float dos)
    {
        if (n == 0) return; float s = Motifs.Bruit(q / (dos * 0.035f), 71) * 0.6f + Motifs.Bruit(q / (dos * 0.11f), 72) * 0.4f, f = (s - 0.44f + Mathf.Min(bord / dos, 0.05f) * 1.6f) * dos * 0.06f;
        if (f < 0) { n = 0; bord = Mathf.Max(-f, 0.0005f); } else bord = Mathf.Min(bord, f);
    }

    Depot Calcule(Couche c)
    {
        if (c.Outil is Outil.Pinceau or Outil.Gomme) { var e = new Geste(this, c); e.Tout(); return e.Fini(); }
        var d = new Depot { N = new byte[Points], B = new byte[Points], O = new byte[Points] }; bool plat = c.Outil == Outil.Pot, facette = !plat && Motifs.De(c.Motif).ParFacette;
        Parallel.For(0, F.Length, k =>
        {
            ref readonly var f = ref F[k]; if (!Vise(c, k)) { for (int o = f.Debut; o < f.Fin; o++) d.B[o] = 255; return; }
            if (facette)
            {
                var (n, _, w) = Motifs.Champ(_lieu[Points + k], c, _m); float b = 1; if (c.Effet == Effet.Usure) Use(ref n, ref b, f.Centre, G.Dos);
                for (int o = f.Debut; o < f.Fin; o++) (d.N[o], d.B[o], d.O[o]) = (n, 255, Oct(w)); return;
            }
            for (int o = f.Debut; o < f.Fin; o++)
            {
                var (n, b, w) = plat ? ((byte)1, 1f, 1f) : Motifs.Champ(_lieu[o], c, _m); if (c.Effet == Effet.Usure) Use(ref n, ref b, _lieu[o].Q, G.Dos);
                (d.N[o], d.B[o], d.O[o]) = (n, Oct(b / f.Maille), Oct(w));
            }
        });
        return d;
    }

    /// <summary>Coup de pinceau ou de gomme en cours : la toile n'évalue que ce que chaque nouveau point ajoute.</summary>
    public sealed class Geste
    {
        readonly Toile _t; public readonly Couche C; readonly float[] _d; readonly float[] _r; readonly HashSet<int> _faits = new();
        public Geste(Toile t, Couche c) { _t = t; C = c; _d = new float[t._local.Length]; Array.Fill(_d, float.MinValue); _r = new float[t.F.Length]; }

        public void Tout() { foreach (var t in C.Traits) Ajoute(t, 0); }

        /// <summary>Prend en compte les points d'un trait à partir du rang « de ».</summary>
        public void Ajoute(Trait t, int de)
        {
            for (int p = 0; p < _t._pieces.Length; p++)
            {
                var r = _t._pieces[p]; if (r.Slot != t.Piece) continue;
                bool milieu = !r.Paire && !r.Droite; if (!milieu && t.Cote != 0 && !C.Miroir && (t.Cote < 0) != r.Droite) continue;
                float rayon = t.R; var pts = t.P.Skip(de > 0 ? de - 1 : 0).Select(q => (p: q.Pos, n: q.Normale, saut: q.Saut != 0)).ToArray();
                if (_t.G.Transpose(t.Sur, r.Id) is { } autre) { rayon *= autre.rapport; for (int i = 0; i < pts.Length; i++) pts[i].p = _t.Pose(p, autre.place(pts[i].p)); }
                Passe(p, pts, rayon, r.Echelle);
                if (milieu && C.Miroir) { for (int i = 0; i < pts.Length; i++) { pts[i].p.X = -pts[i].p.X; pts[i].n.X = -pts[i].n.X; } Passe(p, pts, rayon, r.Echelle); }
            }
        }

        void Passe(int piece, (Vector3 p, Vector3 n, bool saut)[] pts, float r, float ech)
        {
            var lo = pts[0].p; var hi = lo; foreach (var q in pts) { lo = lo.Min(q.p); hi = hi.Max(q.p); }
            var facettes = _t._de[piece]; var touchees = new bool[facettes.Length]; float marge = r * 1.25f;
            Parallel.For(0, facettes.Length, x =>
            {
                int k = facettes[x]; ref readonly var f = ref _t.F[k]; if ((C.Sur & f.Mat) == 0 || f.Pupille) return;
                var c = _t._local[_t.Points + k]; float loin = marge + f.Rayon / ech + f.Maille / ech;
                if (c.X < lo.X - loin || c.Y < lo.Y - loin || c.Z < lo.Z - loin || c.X > hi.X + loin || c.Y > hi.Y + loin || c.Z > hi.Z + loin) return;
                float dos = f.Mat == Matieres.Poil ? -0.75f : -0.25f;
                for (int i = 0; i < pts.Length; i++)
                {
                    var b = pts[i]; var a = i == 0 || b.saut ? b : pts[i - 1]; if (i == 0 && pts.Length > 1 && !pts[1].saut) continue;
                    if (Segment(c, a.p, b.p) > loin || f.FaceLocale.Dot(b.n) < dos) continue;   // l'autre face d'une oreille ou d'une patte reste intacte
                    touchees[x] = true; _r[k] = r * ech;
                    for (int o = f.Debut; o < f.Fin; o++) { float d = (r - Segment(_t._local[o], a.p, b.p)) * ech; if (d > _d[o]) _d[o] = d; }
                    float m = (r - Segment(c, a.p, b.p)) * ech; if (m > _d[_t.Points + k]) _d[_t.Points + k] = m;
                }
            });
            for (int x = 0; x < facettes.Length; x++) if (touchees[x]) _faits.Add(facettes[x]);
        }

        static float Segment(Vector3 p, Vector3 a, Vector3 b) { var e = b - a; float l = e.LengthSquared(); return l < 1e-12f ? p.DistanceTo(a) : p.DistanceTo(a + e * Mathf.Clamp((p - a).Dot(e) / l, 0, 1)); }

        internal Depot Fini()
        {
            var l = _faits.OrderBy(k => _t.F[k].Debut).ToArray(); var debuts = new int[l.Length + 1]; for (int i = 0; i < l.Length; i++) debuts[i + 1] = debuts[i] + Semis(_t.F[l[i]].N);
            int n = debuts[^1]; var s = new Depot { I = new int[n], N = new byte[n], B = new byte[n], O = new byte[n] }; float dos = _t.G.Dos; bool cicatrice = C.Effet == Effet.Cicatrice && C.Outil == Outil.Pinceau;
            Parallel.For(0, l.Length, x =>
            {
                ref readonly var f = ref _t.F[l[x]]; int c = _t.Points + l[x], z = debuts[x]; float r = Mathf.Max(_r[l[x]], 0.004f), dm = _d[c];
                float Tremble(Vector3 q) => (Motifs.Bruit(q / Mathf.Max(r * 0.55f, 0.012f), 61) - 0.5f) * 0.34f * r;   // la main n'est jamais parfaitement droite
                for (int o = f.Debut; o < f.Fin; o++, z++)
                {
                    var q = _t._lieu[o].Q; byte t; float b = 1, w = 1;
                    if (cicatrice)
                    {
                        float d = _d[o] - r * 0.28f + Tremble(q) * 1.5f, coeur = d - r * 0.24f; (t, b) = coeur > 0 ? ((byte)1, coeur) : d > 0 ? ((byte)2, Mathf.Min(d, -coeur)) : ((byte)0, -d); b /= f.Maille;
                    }
                    else if (C.Bord == Bord.Net) { float d = _d[o] + Tremble(q); t = (byte)(d > 0 ? 1 : 0); b = Mathf.Abs(d); if (C.Effet == Effet.Usure) Use(ref t, ref b, q, dos); b /= f.Maille; }
                    else
                    {
                        float d = dm + Tremble(f.Centre) * 0.5f; w = C.Bord == Bord.Facettes ? (d > 0 ? 1 : 0) : Mathf.SmoothStep(0f, 1f, Mathf.Clamp(d / r * 1.7f + (f.A - 0.5f) * 0.45f, 0, 1)); t = (byte)(w > 0.02f ? 1 : 0);
                        if (C.Effet == Effet.Usure) Use(ref t, ref b, f.Centre, dos); b = 1;
                    }
                    s.I[z] = o; s.N[z] = t; s.B[z] = Oct(b); s.O[z] = Oct(w);
                }
            });
            return s;
        }
    }

    /// <summary>Point ramené sur la peau de la pièce : celle qui remplace n'a pas exactement la même forme.</summary>
    Vector3 Pose(int piece, Vector3 p)
    {
        float best = float.MaxValue; var at = p; foreach (int k in _de[piece]) { float d = _local[Points + k].DistanceSquaredTo(p); if (d < best) { best = d; at = _local[Points + k]; } }
        return at;
    }

    // ------------------------------------------------------------------ composition

    void Applique(Couche c, Depot d)
    {
        bool gomme = c.Outil == Outil.Gomme; float force = Mathf.Clamp(c.Force, 0, 1); byte lueur = (byte)(c.Effet == Effet.Lueur ? 255 : 0), lustre = (byte)(c.Effet == Effet.Luisant ? 255 : c.Effet == Effet.Usure ? 0 : 0);
        (byte r, byte v, byte b) T(Color q) => (Oct(q.R), Oct(q.G), Oct(q.B)); var t1 = T(c.C1); var t2 = T(c.Effet == Effet.Cicatrice ? c.C1.Lerp(new Color(0.10f, 0.035f, 0.03f), 0.78f) : c.C2);
        int n = d.N.Length;
        void Un(int z)
        {
            int o = 4 * (d.I?[z] ?? z); byte k = d.N[z], bord = d.B[z];
            if (k == 0) { if (bord < _enduit[o]) _enduit[o] = bord; return; }
            float a = force * d.O[z] / 255f, sous = _teinte[o + 3] / 255f;
            _enduit[o] = a > 0.985f ? bord : Math.Min(_enduit[o], bord);
            if (gomme) { _teinte[o + 3] = Oct(sous * (1 - a)); _enduit[o + 1] = (byte)(_enduit[o + 1] * (1 - a)); _enduit[o + 2] = (byte)(_enduit[o + 2] * (1 - a)); return; }
            var (r, v, b) = k == 1 ? t1 : t2; float reste = sous * (1 - a), total = a + reste; if (total < 0.004f) return; float w = a / total;
            _teinte[o] = (byte)(_teinte[o] + (r - _teinte[o]) * w + 0.5f); _teinte[o + 1] = (byte)(_teinte[o + 1] + (v - _teinte[o + 1]) * w + 0.5f); _teinte[o + 2] = (byte)(_teinte[o + 2] + (b - _teinte[o + 2]) * w + 0.5f); _teinte[o + 3] = Oct(total);
            _enduit[o + 1] = (byte)(_enduit[o + 1] + (lueur - _enduit[o + 1]) * a + 0.5f); _enduit[o + 2] = (byte)(_enduit[o + 2] + (lustre - _enduit[o + 2]) * a + 0.5f);
        }
        if (n > 20000) Parallel.For(0, 1 + n / 8192, q => { for (int z = q * 8192; z < Math.Min(n, (q + 1) * 8192); z++) Un(z); }); else for (int z = 0; z < n; z++) Un(z);
    }

    void Compose() { Array.Clear(_teinte); for (int o = 0; o < _enduit.Length; o += 4) { _enduit[o] = 255; _enduit[o + 1] = _enduit[o + 2] = 0; } }

    byte[] _dessousT, _dessousE;   // tout sauf le geste en cours

    /// <summary>Recalcule la peinture entière. Seules les couches nouvelles ou déplacées sont évaluées.</summary>
    public void Peint(Peinture p, Couche apercu = null)
    {
        var garde = p.Couches.Append(apercu).Where(c => c != null).ToHashSet(ReferenceEqualityComparer.Instance);
        foreach (var c in p.Couches.Append(apercu)) if (c != null && !_depots.ContainsKey(c)) _depots[c] = _depots.FirstOrDefault(k => k.Key.MemesZones(c)).Value ?? Calcule(c);
        foreach (var c in _depots.Keys.Where(k => !garde.Contains(k)).ToList()) _depots.Remove(c);
        Compose(); foreach (var c in p.Couches.Append(apercu)) if (c is { Visible: true }) Applique(c, _depots[c]);
        _dessousT = null;
    }

    /// <summary>Ajoute le geste en cours par-dessus la peinture déjà composée.</summary>
    public void Peint(Geste g)
    {
        if (_dessousT == null) { _dessousT = (byte[])_teinte.Clone(); _dessousE = (byte[])_enduit.Clone(); }
        else { Buffer.BlockCopy(_dessousT, 0, _teinte, 0, _teinte.Length); Buffer.BlockCopy(_dessousE, 0, _enduit, 0, _enduit.Length); }
        Applique(g.C, g.Fini());
    }

    /// <summary>Teinte visible en un point : la peinture, ou la robe d'origine dessous. Pour la pipette.</summary>
    public (Color teinte, float couverture) Teinte(int facette)
    {
        ref readonly var f = ref F[facette]; float r = 0, v = 0, b = 0, a = 0; int n = f.Fin - f.Debut; for (int o = f.Debut; o < f.Fin; o++) { float k = _teinte[4 * o + 3]; r += _teinte[4 * o] * k; v += _teinte[4 * o + 1] * k; b += _teinte[4 * o + 2] * k; a += k; }
        return a < 1 ? (Colors.Black, 0) : (new Color(r / a / 255f, v / a / 255f, b / a / 255f), a / n / 255f);
    }

    /// <summary>Teinte de la facette la plus proche d'un point d'une pièce, serrée dans un nombre négatif que le shader sait lire ; 0 : rien.</summary>
    public float Code(string cle, Vector3 local)
    {
        int p = Array.FindIndex(_pieces, r => r.Cle == cle); if (p < 0) return 0;
        float best = float.MaxValue; int f = -1; foreach (int k in _de[p]) { float d = _local[Points + k].DistanceSquaredTo(local); if (d < best) { best = d; f = k; } }
        if (f < 0) return 0; var (c, a) = Teinte(f); int q = Mathf.RoundToInt(a * 7); if (q == 0) return 0;
        int S(float v) => Mathf.RoundToInt(Mathf.Clamp(v, 0, 1) * 127); return -(1f + (S(c.R) | S(c.G) << 7 | S(c.B) << 14 | q << 21));
    }

    /// <summary>Empreinte de ce qui est affiché, pour les essais.</summary>
    public ulong Empreinte { get { ulong h = 14695981039346656037; foreach (byte b in _teinte) h = (h ^ b) * 1099511628211; foreach (byte b in _enduit) h = (h ^ b) * 1099511628211; return h; } }

    /// <summary>Part de la surface d'une pièce, ou d'un de ses côtés, couverte de peinture (0 à 1), pour les essais.</summary>
    public float Couverture(string slot, Func<Color, bool> teinte = null, int cote = 0)
    {
        double aire = 0, peinte = 0;
        for (int k = 0; k < F.Length; k++)
        {
            if (slot != null && _pieces[F[k].Piece].Slot != slot || F[k].Mat == Matieres.Corne || F[k].Centre.X * cote < 0) continue; float a = (_coin[3 * k + 1] - _coin[3 * k]).Cross(_coin[3 * k + 2] - _coin[3 * k]).Length(); aire += a;
            int n = 0; for (int o = F[k].Debut; o < F[k].Fin; o++) if (_teinte[4 * o + 3] > 127 && (teinte == null || teinte(new Color(_teinte[4 * o] / 255f, _teinte[4 * o + 1] / 255f, _teinte[4 * o + 2] / 255f)))) n++;
            peinte += a * n / (F[k].Fin - F[k].Debut);
        }
        return aire > 0 ? (float)(peinte / aire) : 0;
    }

    // ------------------------------------------------------------------ images et visée

    int Haut => Math.Max(1, (Points + Large - 1) / Large);

    /// <summary>Met à jour (ou crée) les deux images lues par le shader. Fil du jeu seulement.</summary>
    public void Images(ref ImageTexture teinte, ref ImageTexture enduit)
    {
        int n = Large * Haut * 4; if (_a == null) { _a = new byte[n]; _b = new byte[n]; } Buffer.BlockCopy(_teinte, 0, _a, 0, _teinte.Length); Buffer.BlockCopy(_enduit, 0, _b, 0, _enduit.Length);
        var ia = Image.CreateFromData(Large, Haut, false, Image.Format.Rgba8, _a); var ib = Image.CreateFromData(Large, Haut, false, Image.Format.Rgba8, _b);
        if (teinte == null) { teinte = ImageTexture.CreateFromImage(ia); enduit = ImageTexture.CreateFromImage(ib); } else { teinte.Update(ia); enduit.Update(ib); }
    }
    byte[] _a, _b;

    /// <summary>Les deux images telles que le shader les lit, pour les garder sur le disque.</summary>
    internal (byte[] teinte, byte[] enduit) Octets()
    {
        int n = Large * Haut * 4; var a = new byte[n]; var b = new byte[n]; Buffer.BlockCopy(_teinte, 0, a, 0, _teinte.Length); Buffer.BlockCopy(_enduit, 0, b, 0, _enduit.Length); return (a, b);
    }

    /// <summary>Images d'une peinture relue sur le disque. Fil du jeu seulement.</summary>
    internal static (ImageTexture, ImageTexture) Images((byte[] teinte, byte[] enduit) o)
    {
        ImageTexture Une(byte[] v) => ImageTexture.CreateFromImage(Image.CreateFromData(Large, v.Length / (4 * Large), false, Image.Format.Rgba8, v)); return (Une(o.teinte), Une(o.enduit));
    }

    public bool CorneTouchee(Peinture p) => p.Couches.Any(c => (c.Sur & Matieres.Corne) != 0);

    public string SlotDe(int facette) => _pieces[F[facette].Piece].Slot;
    public Gabarit.Repere RepereDe(int facette) => _pieces[F[facette].Piece];

    /// <summary>Coins des facettes dans une pose donnée (os par rapport au repos), espace créature.</summary>
    public Vector3[] Pose(Transform3D[] os)
    {
        var r = new Vector3[_coin.Length];
        Parallel.For(0, F.Length, k => { for (int i = 3 * k; i < 3 * k + 3; i++) { var s = Vector3.Zero; for (int j = 0; j < 4; j++) { float w = _poids[4 * i + j]; if (w > 0) s += os[_os[4 * i + j]] * _coin[i] * w; } r[i] = s; } });
        return r;
    }

    /// <summary>Première facette touchée par un rayon (espace créature) et point de la peau au repos.</summary>
    public (int facette, Vector3 repos, float distance)? Rayon(Vector3[] pose, Vector3 de, Vector3 dir)
    {
        int f = -1; float bd = float.MaxValue, bx = 0, by = 0;
        for (int i = 0; i + 2 < pose.Length; i += 3)
        {
            Vector3 a = pose[i], e1 = pose[i + 1] - a, e2 = pose[i + 2] - a, h = dir.Cross(e2); float det = e1.Dot(h); if (Mathf.Abs(det) < 1e-12f) continue;
            var s = de - a; float x = s.Dot(h) / det; if (x < 0 || x > 1) continue; var q = s.Cross(e1); float y = dir.Dot(q) / det; if (y < 0 || x + y > 1) continue;
            float t = e2.Dot(q) / det; if (t > 1e-5f && t < bd) { bd = t; f = i / 3; bx = x; by = y; }
        }
        return f < 0 ? null : (f, _coin[3 * f] + (_coin[3 * f + 1] - _coin[3 * f]) * bx + (_coin[3 * f + 2] - _coin[3 * f]) * by, bd);
    }

    /// <summary>
    /// Pièces sous le pinceau, autour d'un point de la peau au repos : chacune reçoit sa part du trait, dans son propre repère.
    /// Un coup qui passe du flanc à la cuisse reste ainsi attaché aux deux, et les suit si on les sépare.
    /// </summary>
    public IEnumerable<Gabarit.Repere> Sous(Vector3 q, float r, Matieres mat)
    {
        for (int p = 0; p < _pieces.Length; p++)
        {
            bool oui = false; foreach (int k in _de[p]) if ((F[k].Mat & mat) != 0 && F[k].Centre.DistanceTo(q) < r + F[k].Rayon) { oui = true; break; }
            if (oui) yield return _pieces[p];
        }
    }
}
