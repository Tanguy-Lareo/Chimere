using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Chimere.Son;

/// <summary>
/// Voix mêlées. La gorge de l'un donne la source (hauteur, grain, rugosité), la tête de l'autre donne la forme (timbre,
/// ouverture de gueule, façon de crier). Trame par trame, on retire au cri de la gorge sa propre enveloppe spectrale et on lui
/// donne celle du cri de la tête : une seule voix en sort, et non deux bêtes qui crient ensemble.
/// Calculé une fois par paire, en tâche de fond.
/// </summary>
public static class Greffe
{
    const int N = 1024, Pas = 256;
    static readonly Dictionary<string, AudioStreamWav> _faites = new(); static readonly HashSet<string> _encours = new(); 
    // Une seule greffe à la fois, sur un fil peu pressant : l'arrivée de dix espèces ne doit pas faire hoqueter le jeu.
    static Task _file = Task.CompletedTask; static volatile bool _arret;

    /// <summary>Le cri greffé s'il est prêt ; sinon le met en chantier et rend null.</summary>
    public static AudioStreamWav Cherche(string tete, string gorge, string genre, int variante, AudioStream sonTete, AudioStream sonGorge)
    {
        string cle = $"{tete}+{gorge}_{genre}_{variante}";
        lock (_faites)
        {
            if (_faites.TryGetValue(cle, out var f)) return f;
            if (sonTete == null || sonGorge == null || !_encours.Add(cle)) return null;
            _file = _file.ContinueWith(_ =>
            {
                if (_arret) return; AudioStreamWav w = null;
                try { float sr = AudioServer.GetMixRate(); w = Emballe(Mele(Decode(sonTete), Decode(sonGorge), sr), (int)sr); }
                catch (Exception x) { GD.PushWarning($"greffe de voix {cle} : {x.Message}"); }
                lock (_faites) _faites[cle] = w;
            }, TaskScheduler.Default);
        }
        return null;
    }

    /// <summary>Attend les greffes en chantier (essais).</summary>
    public static void Attend() { Task t; lock (_faites) t = _file; t.Wait(); }
    /// <summary>Abandonne ce qui reste à faire et oublie tout (fermeture).</summary>
    public static void Vide() { _arret = true; Attend(); lock (_faites) { _faites.Clear(); _encours.Clear(); } _arret = false; }

    /// <summary>Un fichier compressé, déroulé en échantillons mono au débit du serveur audio.</summary>
    public static float[] Decode(AudioStream s)
    {
        using var p = s.InstantiatePlayback(); int n = (int)(s.GetLength() * AudioServer.GetMixRate()); var y = new float[n]; p.Start(0); int i = 0;
        while (i < n) { var b = p.MixAudio(1f, Math.Min(4096, n - i)); if (b.Length == 0) break; foreach (var v in b) { if (i >= n) break; y[i++] = 0.5f * (v.X + v.Y); } }
        p.Stop(); return y;
    }

    static AudioStreamWav Emballe(float[] y, int sr)
    {
        var o = new byte[y.Length * 2];
        for (int i = 0; i < y.Length; i++) { short v = (short)Math.Clamp(y[i] * 32767f, -32767f, 32767f); o[2 * i] = (byte)v; o[2 * i + 1] = (byte)(v >> 8); }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = sr, Data = o };
    }

    // ---------- Synthèse croisée ----------

    /// <param name="a">Cri de la tête : la forme.</param>
    /// <param name="b">Cri de la gorge : la source.</param>
    public static float[] Mele(float[] a, float[] b, float sr)
    {
        a = Rogne(a); b = Rogne(b);
        // Durée entre les deux, plus proche de la tête : c'est elle qui mène la phrase.
        int n = (int)Math.Clamp(a.Length * 0.6 + b.Length * 0.4, 0.15 * sr, 4.5 * sr), trames = n / Pas + 1, m = N / 2 + 1;
        var fen = new double[N]; for (int i = 0; i < N; i++) fen[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / N);
        var y = new double[n + N]; var pese = new double[n + N];
        double[] re = new double[N], im = new double[N], ea = new double[m], eb = new double[m];
        var va = new Etire(a, m); var vb = new Etire(b, m);
        // Largeur de lissage de l'enveloppe : assez pour effacer les harmoniques, pas les formants.
        int large = Math.Max(3, (int)(260f / sr * N));
        for (int t = 0; t < trames; t++)
        {
            double u = t / (double)Math.Max(1, trames - 1); va.Trame(u, fen); vb.Trame(u, fen); double na = Enveloppe(va.Mag, ea, large), nb = Enveloppe(vb.Mag, eb, large);
            for (int k = 0; k < m; k++)
            {
                // L'enveloppe de la tête, aux trois quarts, posée sur la gorge…
                double veut = Math.Pow(ea[k] / (na + 1e-9) + 1e-7, 0.74) * Math.Pow(eb[k] / (nb + 1e-9) + 1e-7, 0.26), vient = eb[k] / (nb + 1e-9) + 1e-7, g = Math.Min(veut / vient, 5), fait = vient * g;
                // …sans pousser à toute force ce que la gorge n'a pas : là, c'est la voix de la tête qui complète.
                double manque = Math.Sqrt(Math.Max(0, veut * veut - fait * fait)), q = vb.Mag[k] / (nb + 1e-9) * g, h = va.Mag[k] / (na + 1e-9) * manque / (ea[k] / (na + 1e-9) + 1e-7);
                re[k] = q * Math.Cos(vb.Ph[k]) + h * Math.Cos(va.Ph[k]); im[k] = q * Math.Sin(vb.Ph[k]) + h * Math.Sin(va.Ph[k]);
            }
            for (int k = 1; k < N / 2; k++) { re[N - k] = re[k]; im[N - k] = -im[k]; } im[0] = im[N / 2] = 0;
            Fft(re, im, true);
            // Intensité : moyenne géométrique des deux cris, la tête d'abord.
            double e = 0; for (int i = 0; i < N; i++) e += re[i] * re[i]; double k2 = Math.Min(Math.Pow(na + 1e-9, 0.65) * Math.Pow(nb + 1e-9, 0.35) / (Math.Sqrt(e / N) + 1e-9), 400);
            for (int i = 0; i < N; i++) { y[t * Pas + i] += re[i] * k2 * fen[i]; pese[t * Pas + i] += fen[i] * fen[i]; }
        }
        var z = new float[n]; double max = 1e-9, somme = 0, sa = 0;
        for (int i = 0; i < n; i++) { y[i] /= Math.Max(pese[i], 0.2); }
        // Un peu de grain : deux larynx ne s'accordent jamais tout à fait. Puis même niveau que le cri de la tête.
        for (int i = 0; i < n; i++) { y[i] *= 1 + 0.16 * Math.Sin(2 * Math.PI * 37 * i / sr + 2.2 * Math.Sin(2 * Math.PI * 5.3 * i / sr)); somme += y[i] * y[i]; }
        foreach (var v in a) sa += v * v; double niv = Math.Sqrt(sa / a.Length) / Math.Sqrt(somme / n + 1e-12);
        for (int i = 0; i < n; i++) { y[i] *= niv; max = Math.Max(max, Math.Abs(y[i])); } double c = max > 0.8 ? 0.8 / max : 1; int f = (int)(0.006 * sr), g2 = (int)(0.05 * sr);
        for (int i = 0; i < n; i++) z[i] = (float)(y[i] * c * Math.Min(1, i / (double)f) * Math.Min(1, (n - 1 - i) / (double)g2));
        return z;
    }

    static float[] Rogne(float[] x)
    {
        float m = 0; foreach (var v in x) m = Math.Max(m, Math.Abs(v)); int i = 0, j = x.Length - 1; while (i < j && Math.Abs(x[i]) < m * 0.03f) i++; while (j > i && Math.Abs(x[j]) < m * 0.03f) j--;
        return x[Math.Max(0, i - 200)..Math.Min(x.Length, j + 400)];
    }

    /// <summary>Vocodeur de phase : lit un son à la vitesse voulue sans en changer la hauteur.</summary>
    class Etire
    {
        readonly float[] _x; readonly double[] _re = new double[N], _im = new double[N], _tr = new double[N], _ti = new double[N], _avance; bool _debut = true; public readonly double[] Mag, Ph;
        public Etire(float[] x, int m) { _x = x; Mag = new double[m]; Ph = new double[m]; _avance = new double[m]; }
        public void Trame(double u, double[] fen)
        {
            int p = (int)(u * Math.Max(0, _x.Length - N - Pas)); Lit(_x, p, fen, _re, _im); Lit(_x, p + Pas, fen, _tr, _ti);
            for (int k = 0; k < Mag.Length; k++)
            {
                Mag[k] = Math.Sqrt(_re[k] * _re[k] + _im[k] * _im[k]); double p0 = Math.Atan2(_im[k], _re[k]), p1 = Math.Atan2(_ti[k], _tr[k]);
                if (_debut) Ph[k] = p0; else Ph[k] += _avance[k]; _avance[k] = p1 - p0;
            }
            _debut = false;
        }
    }

    static void Lit(float[] x, int d, double[] fen, double[] re, double[] im) { for (int i = 0; i < N; i++) { int k = d + i; re[i] = k >= 0 && k < x.Length ? x[k] * fen[i] : 0; im[i] = 0; } Fft(re, im, false); }

    /// <summary>Enveloppe spectrale lissée ; rend l'intensité de la trame.</summary>
    static double Enveloppe(double[] mag, double[] e, int large)
    {
        int m = e.Length; double s = 0; var c = new double[m + 1];
        for (int k = 0; k < m; k++) { double p = mag[k] * mag[k]; s += p; c[k + 1] = c[k] + p; }
        for (int k = 0; k < m; k++) { int l = Math.Max(large, k / 7), i = Math.Max(0, k - l), j = Math.Min(m, k + l + 1); e[k] = Math.Sqrt((c[j] - c[i]) / (j - i)); }
        return Math.Sqrt(2 * s) / N;
    }

    static void Fft(double[] re, double[] im, bool inverse)
    {
        int n = re.Length;
        for (int i = 1, j = 0; i < n; i++) { int b = n >> 1; for (; (j & b) != 0; b >>= 1) j ^= b; j ^= b; if (i < j) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); } }
        for (int l = 2; l <= n; l <<= 1)
        {
            double a = 2 * Math.PI / l * (inverse ? 1 : -1), wr = Math.Cos(a), wi = Math.Sin(a);
            for (int i = 0; i < n; i += l)
            {
                double cr = 1, ci = 0;
                for (int k = 0; k < l / 2; k++)
                {
                    int p = i + k, q = p + l / 2; double xr = re[q] * cr - im[q] * ci, xi = re[q] * ci + im[q] * cr;
                    re[q] = re[p] - xr; im[q] = im[p] - xi; re[p] += xr; im[p] += xi; (cr, ci) = (cr * wr - ci * wi, cr * wi + ci * wr);
                }
            }
        }
        if (inverse) for (int i = 0; i < n; i++) { re[i] /= n; im[i] /= n; }
    }
}
