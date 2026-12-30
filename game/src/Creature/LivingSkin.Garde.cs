using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Peaux gardées sur le disque. Souder une bête demande une à deux secondes de calcul ; le résultat ne dépend que de son plan, des modèles
/// de pièces et du programme. La peau finie est donc écrite une fois, reprises comprises, et relue ensuite en quelques millisecondes sur
/// un autre fil. Un fichier absent, abîmé ou d'une autre version n'a
/// pas de conséquence : la peau se calcule comme avant. La peinture des bêtes du monde a son propre fichier ; l'atelier, qui la retouche, la refait.
/// </summary>
public partial class LivingSkin
{
    /// <summary>Dossier des peaux gardées d'une partie à l'autre ; nul : aucune.</summary>
    public static string Dossier = OS.GetCmdlineUserArgs().Contains("--sans-peaux") ? null : ProjectSettings.GlobalizePath("user://peaux");
    /// <summary>Place laissée aux peaux sur le disque ; au-delà, les moins récemment vues s'en vont.</summary>
    const long PlaceSurDisque = 600L << 20;
    /// <summary>Peaux relues et peaux écrites depuis le lancement, pour les contrôles.</summary>
    public static int Relues, Ecrites;

    string _fichier, _fichierTeinte; bool _aLire; (byte[] teinte, byte[] enduit)? _peinte, _teinteAGarder;
    List<int> _matieres;                 // matière de chaque surface relue : rang parmi celles des pièces, -1 pour la chair
    List<Tissu> _aGarder;

    /// <summary>Le programme et les modèles : dès que l'un change, plus aucun nom de fichier ne correspond.</summary>
    static readonly Lazy<string> _version = new(() =>
    {
        var s = new StringBuilder(typeof(LivingSkin).Assembly.ManifestModule.ModuleVersionId.ToString()).Append(Godot.Engine.GetVersionInfo()["string"].AsString());
        string pieces = ProjectSettings.GlobalizePath(PartRegistry.Root);
        if (Directory.Exists(pieces))
            foreach (var f in new DirectoryInfo(pieces).EnumerateFiles("*", SearchOption.AllDirectories).OrderBy(f => f.FullName, StringComparer.Ordinal)) s.Append(f.Name).Append(f.Length).Append('/').Append(f.LastWriteTimeUtc.Ticks);
        else foreach (var f in new[] { OS.GetExecutablePath(), Path.ChangeExtension(OS.GetExecutablePath(), ".pck") }.Where(File.Exists).Select(f => new FileInfo(f))) s.Append(f.Length).Append('/').Append(f.LastWriteTimeUtc.Ticks);   // jeu exporté
        return Hache(s.ToString());
    });

    public static string Version => _version.Value;
    public static string Hache(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)))[..32];

    static string Nom(CreatureBlueprint b, bool sauvage)
    {
        var s = new StringBuilder(_version.Value).Append(sauvage ? "|s|" : "|a|").Append($"{b.Skin}|{b.Hue:R}|{b.Saturation:R}|{b.Value:R}"); foreach (float a in b.Spine) s.Append('|').Append(a.ToString("R"));
        foreach (var (k, e) in b.Parts.OrderBy(p => p.Key, StringComparer.Ordinal)) s.Append($"\n{k}|{e.Id}|{e.Scale:R}|{e.Grounded}|{e.Rot.X:R},{e.Rot.Y:R},{e.Rot.Z:R}|{e.Host}|{e.Pos.X:R},{e.Pos.Y:R},{e.Pos.Z:R}");
        // L'ordre des pièces compte aussi : il décide de l'ordre des surfaces.
        return Hache(s.Append('\n').AppendJoin(',', b.Parts.Keys).ToString());
    }

    /// <summary>Vrai si la peau finie de cette bête est sur le disque. Les pièces se cachent alors, comme après une lecture.</summary>
    bool Trouve()
    {
        if (Dossier == null) return false;
        _fichier = Path.Combine(Dossier, Nom(_c.Blueprint, _sauvage) + ".peau");
        if (!GardeToile && !_c.Blueprint.Peinture.Vide) _fichierTeinte = Path.ChangeExtension(_fichier, _c.Blueprint.Peinture.Empreinte + ".teinte");
        if (!File.Exists(_fichier)) return false;
        foreach (var (m, _) in Porteurs()) m.Layers = 0;
        if (!_c.Blueprint.Peinture.Vide) Reperes.Prepare(_c.Blueprint.Peinture);
        return true;
    }

    /// <summary>Maillages des pièces que la peau remplace, dans l'ordre où elle les lit.</summary>
    IEnumerable<(MeshInstance3D m, string key)> Porteurs() { foreach (var (key, piece) in _c.Parts) foreach (var m in SeamFuser.OwnMeshes(piece).ToList()) if (GroupOf(m) != null) yield return (m, key); }

    /// <summary>Matières dures des pièces, dans un ordre qui ne dépend que du plan.</summary>
    List<Material> Dures() => Porteurs().SelectMany(p => Enumerable.Range(0, p.m.Mesh.GetSurfaceCount()).Select(s => p.m.GetSurfaceOverrideMaterial(s))).ToList();

    // ------------------------------------------------------------------ écriture

    /// <summary>La peau est finie, plus rien ne la reprendra : elle part sur le disque, sur un autre fil.</summary>
    public void Garde()
    {
        _relus = null;   // les pièces telles que lues, quelques mégaoctets par bête, ne servaient qu'à une reprise
        if (_teinteAGarder is { } o) { _teinteAGarder = null; string t = _fichierTeinte; Task.Run(() => EcritTeinte(t, o)); }
        var l = _aGarder; _aGarder = null; if (l == null || _fichier == null || _bones.Count > 256) return;   // un os par octet dans le fichier
        var mats = Dures(); var rangs = l.Select(t => t.Mat == _c.SkinMaterial ? -1 : mats.FindIndex(m => ReferenceEquals(m, t.Mat) || m == t.Mat)).ToList();
        for (int i = 0; i < l.Count; i++) if (rangs[i] < 0 && l[i].Mat != _c.SkinMaterial) return;   // matière inconnue des pièces : on ne saurait pas la retrouver
        string f = _fichier; bool soudee = Welded; float relief = Relief; Task.Run(() => Ecrit(f, l, rangs, soudee, relief));
    }

    const int Marque = 0x31504843;

    static void Ecrit(string f, List<Tissu> l, List<int> rangs, bool soudee, float relief)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(f)); string t = $"{f}.{Guid.NewGuid():N}.tmp";
            using (var fs = File.Create(t))
            {
                fs.Write(BitConverter.GetBytes(Marque));
                using var z = new DeflateStream(fs, CompressionLevel.Fastest); using var w = new BinaryWriter(z);
                w.Write(l.Count); w.Write(soudee); w.Write(relief);
                for (int i = 0; i < l.Count; i++)
                {
                    var q = l[i]; w.Write(q.Cle.key); w.Write(q.Cle.hard); w.Write(rangs[i]); w.Write(CreatureAssembler.EstMembrane(q.Mat)); w.Write(q.P.Length); w.Write(q.P2 != null);
                    Points(w, q.P); Normales(w, q.N); Couleurs(w, q.C); Colonnes(w, MemoryMarshal.Cast<Vector2, float>(q.U)); Colonnes(w, MemoryMarshal.Cast<Vector2, float>(q.U2)); Os(w, q.OB, q.OW);
                    var genre = new byte[q.P.Length / 3]; var code = new float[4 * genre.Length];
                    for (int k = 0, m = genre.Length; k < m; k++) (genre[k], code[k], code[m + k], code[2 * m + k], code[3 * m + k]) = ((byte)q.OF[12 * k + 3], q.OP[12 * k + 3], q.OF[12 * k], q.OF[12 * k + 1], q.OF[12 * k + 2]);
                    w.Write(genre); Colonnes(w, code);
                    if (q.P2 != null) { Points(w, q.P2); Normales(w, q.N2); }
                }
            }
            File.Move(t, f, true); System.Threading.Interlocked.Increment(ref Ecrites); Range(Path.GetDirectoryName(f));
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
    }

    static int _rangees;
    static void Range(string dossier)
    {
        if (System.Threading.Interlocked.Increment(ref _rangees) % 40 != 1) return;
        var l = new DirectoryInfo(dossier).GetFiles().OrderByDescending(f => f.LastWriteTimeUtc).ToList(); long total = 0;
        foreach (var f in l) { total += f.Length; if (total > PlaceSurDisque || f.Extension == ".tmp" && f.LastWriteTimeUtc < DateTime.UtcNow.AddHours(-1)) f.Delete(); }
    }

    /// <summary>Nombres rangés octet par octet : les octets de poids fort se ressemblent, et se tassent bien.</summary>
    static void Colonnes(BinaryWriter w, ReadOnlySpan<float> v)
    {
        var o = MemoryMarshal.AsBytes(v); int n = v.Length; var r = new byte[4 * n];
        for (int i = 0; i < n; i++) { r[i] = o[4 * i]; r[n + i] = o[4 * i + 1]; r[2 * n + i] = o[4 * i + 2]; r[3 * n + i] = o[4 * i + 3]; }
        w.Write(r);
    }

    /// <summary>Les coins des triangles partagent leurs points : chacun n'est écrit qu'une fois.</summary>
    static void Points(BinaryWriter w, Vector3[] p)
    {
        var vus = new Dictionary<Vector3, int>(); var l = new List<Vector3>(); var ecart = new byte[4 * p.Length]; int avant = 0;
        for (int i = 0; i < p.Length; i++)
        {
            if (!vus.TryGetValue(p[i], out int k)) { vus[p[i]] = k = l.Count; l.Add(p[i]); }
            uint e = (uint)((k - avant) << 1 ^ (k - avant) >> 31); avant = k; for (int b = 0; b < 4; b++) ecart[b * p.Length + i] = (byte)(e >> 8 * b);
        }
        w.Write(l.Count); Colonnes(w, MemoryMarshal.Cast<Vector3, float>(CollectionsMarshal.AsSpan(l))); w.Write(ecart);
    }

    static void Courts(BinaryWriter w, ushort[] v) { int n = v.Length; var r = new byte[2 * n]; for (int i = 0; i < n; i++) { r[i] = (byte)v[i]; r[n + i] = (byte)(v[i] >> 8); } w.Write(r); }
    static void Normales(BinaryWriter w, Vector3[] v) { var r = new ushort[3 * v.Length]; for (int i = 0; i < v.Length; i++) for (int k = 0; k < 3; k++) r[k * v.Length + i] = (ushort)Mathf.RoundToInt((Mathf.Clamp(v[i][k], -1f, 1f) + 1f) * 32767f); Courts(w, r); }
    static void Couleurs(BinaryWriter w, Color[] v) { var r = new ushort[4 * v.Length]; for (int i = 0; i < v.Length; i++) for (int k = 0; k < 4; k++) r[k * v.Length + i] = (ushort)Mathf.RoundToInt(Mathf.Clamp(v[i][k], 0f, 1f) * 65535f); Courts(w, r); }
    static void Os(BinaryWriter w, int[] os, float[] poids)
    {
        int n = os.Length / 4; var o = new byte[os.Length]; var p = new ushort[os.Length];
        for (int i = 0; i < n; i++) for (int k = 0; k < 4; k++) { o[k * n + i] = (byte)os[4 * i + k]; p[k * n + i] = (ushort)Mathf.RoundToInt(Mathf.Clamp(poids[4 * i + k], 0f, 1f) * 65535f); }
        w.Write(o); Courts(w, p);
    }

    // ------------------------------------------------------------------ lecture

    /// <summary>Relit la peau et refait sa peinture. Calcul pur : tourne hors du fil du jeu. Laisse « _tissus » nul si le fichier ne vaut rien.</summary>
    void Relit()
    {
        try
        {
            byte[] tout = File.ReadAllBytes(_fichier); if (tout.Length < 8 || BitConverter.ToInt32(tout, 0) != Marque) return;
            var plat = new MemoryStream(tout.Length * 6); using (var z = new DeflateStream(new MemoryStream(tout, 4, tout.Length - 4), CompressionMode.Decompress)) z.CopyTo(plat, 1 << 16); plat.Position = 0;
            using var r = new BinaryReader(plat);
            int nb = r.ReadInt32(); bool soudee = r.ReadBoolean(); float relief = r.ReadSingle(); var l = new List<Tissu>(); var mats = new List<int>();
            for (int i = 0; i < nb; i++)
            {
                string cle = r.ReadString(); bool dur = r.ReadBoolean(); mats.Add(r.ReadInt32()); var mat = r.ReadBoolean() ? CreatureAssembler.MembraneFaite : null; int n = r.ReadInt32(); bool plis = r.ReadBoolean();
                var p = Points(r, n); var no = Normales(r, n); var c = Couleurs(r, n); var u = new Vector2[n]; Colonnes(r, MemoryMarshal.Cast<Vector2, float>(u.AsSpan())); var u2 = new Vector2[n]; Colonnes(r, MemoryMarshal.Cast<Vector2, float>(u2.AsSpan()));
                var (os, poids) = Os(r, n); var genre = Octets(r, n / 3); var code = new float[4 * (n / 3)]; Colonnes(r, code.AsSpan()); var op = new float[4 * n]; var of = new float[4 * n];
                for (int o = 0; o < n; o++) (op[4 * o], op[4 * o + 1], op[4 * o + 2], op[4 * o + 3]) = (p[o].X, p[o].Y, p[o].Z, code[o / 3]);
                for (int t = 0; t < n / 3; t++)
                {
                    for (int o = 12 * t; o < 12 * t + 12; o += 4) (of[o], of[o + 1], of[o + 2], of[o + 3]) = (code[n / 3 + t], code[2 * (n / 3) + t], code[n + t], genre[t]);
                }
                l.Add(new Tissu((cle, dur), mat, p, no, c, u, u2, os, poids, op, of, plis ? Points(r, n) : null, plis ? Normales(r, n) : null));
            }
            (_tissus, _matieres, Welded, Relief) = (l, mats, soudee, relief); if (!RelitTeinte()) Enduis(); Moule(); System.Threading.Interlocked.Increment(ref Relues);
            try { File.SetLastWriteTimeUtc(_fichier, DateTime.UtcNow); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or OverflowException) { _tissus = null; _toile = null; _peinte = null; }
    }

    /// <summary>Peinture gardée ; faux s'il faut la refaire. Une bête sans peinture n'a rien à relire.</summary>
    bool RelitTeinte()
    {
        if (_fichierTeinte == null || !File.Exists(_fichierTeinte)) return _c.Blueprint.Peinture.Vide;
        try
        {
            using var r = new BinaryReader(new DeflateStream(File.OpenRead(_fichierTeinte), CompressionMode.Decompress)); if (r.ReadInt32() != Marque) return false;
            int n = r.ReadInt32(); if (n <= 0 || n % (4 * Toile.Large) != 0) return false; _peinte = (Octets(r, n), Octets(r, n)); return true;
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException or InvalidDataException) { return false; }
    }

    static void EcritTeinte(string f, (byte[] teinte, byte[] enduit) o)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(f)); string tmp = $"{f}.{Guid.NewGuid():N}.tmp";
            using (var w = new BinaryWriter(new DeflateStream(File.Create(tmp), CompressionLevel.Fastest))) { w.Write(Marque); w.Write(o.teinte.Length); w.Write(o.teinte); w.Write(o.enduit); }
            File.Move(tmp, f, true);
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
    }

    static byte[] Octets(BinaryReader r, int n) { var b = new byte[n]; r.BaseStream.ReadExactly(b); return b; }

    static void Colonnes(BinaryReader r, Span<float> v)
    {
        int n = v.Length; var b = Octets(r, 4 * n); var o = MemoryMarshal.AsBytes(v);
        for (int i = 0; i < n; i++) { o[4 * i] = b[i]; o[4 * i + 1] = b[n + i]; o[4 * i + 2] = b[2 * n + i]; o[4 * i + 3] = b[3 * n + i]; }
    }

    static Vector3[] Points(BinaryReader r, int n)
    {
        var l = new Vector3[r.ReadInt32()]; Colonnes(r, MemoryMarshal.Cast<Vector3, float>(l.AsSpan())); var e = Octets(r, 4 * n); var p = new Vector3[n]; int k = 0;
        for (int i = 0; i < n; i++) { uint z = e[i] | (uint)e[n + i] << 8 | (uint)e[2 * n + i] << 16 | (uint)e[3 * n + i] << 24; k += (int)(z >> 1) ^ -(int)(z & 1); if ((uint)k >= (uint)l.Length) throw new InvalidDataException(); p[i] = l[k]; }
        return p;
    }

    static ushort[] Courts(BinaryReader r, int n) { var b = Octets(r, 2 * n); var v = new ushort[n]; for (int i = 0; i < n; i++) v[i] = (ushort)(b[i] | b[n + i] << 8); return v; }
    static Vector3[] Normales(BinaryReader r, int n) { var v = Courts(r, 3 * n); var p = new Vector3[n]; for (int i = 0; i < n; i++) p[i] = new Vector3(v[i] / 32767f - 1f, v[n + i] / 32767f - 1f, v[2 * n + i] / 32767f - 1f).Normalized(); return p; }
    static Color[] Couleurs(BinaryReader r, int n) { var v = Courts(r, 4 * n); var p = new Color[n]; for (int i = 0; i < n; i++) p[i] = new Color(v[i] / 65535f, v[n + i] / 65535f, v[2 * n + i] / 65535f, v[3 * n + i] / 65535f); return p; }
    static (int[], float[]) Os(BinaryReader r, int n)
    {
        var o = Octets(r, 4 * n); var p = Courts(r, 4 * n); var os = new int[4 * n]; var poids = new float[4 * n];
        for (int i = 0; i < n; i++) for (int k = 0; k < 4; k++) { os[4 * i + k] = o[k * n + i]; poids[4 * i + k] = p[k * n + i] / 65535f; }
        return (os, poids);
    }
}
