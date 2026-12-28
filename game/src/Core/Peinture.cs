using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Core;

public enum Outil { Pot, Pinceau, Gomme, Motif }

public enum Motif { Aucun, Tigre, Zebre, Rosettes, Taches, Pie, Girafe, Ecailles, Marbrure, Craquelures, Ventre, Echine, Extremites, Chaussettes, Masque }

/// <summary>Bord d'un coup de pinceau : coupé net à travers les facettes, par facettes entières, ou fondu de facette en facette.</summary>
public enum Bord { Net, Facettes, Fondu }

public enum Effet { Mat, Luisant, Lueur, Usure, Cicatrice }

/// <summary>Matières visées. La corne regroupe tout ce qui est dur : cornes, griffes, sabots, dents, yeux.</summary>
[Flags] public enum Matieres { Chair = 1, Poil = 2, Corne = 4, Robe = Chair | Poil }

/// <summary>
/// Point d'un coup de pinceau, dans le repère de repos de la pièce (unités du modèle, avant l'échelle du joueur) : place,
/// normale de la peau, et « Saut » si le trait ne le relie pas au point précédent. Entiers : ce qu'on peint est exactement ce qu'on relit.
/// </summary>
public readonly struct Touche
{
    public const float Pas = 0.0002f;   // 0,2 mm, soit ± 6,5 m
    public readonly short X, Y, Z; public readonly sbyte Nx, Ny, Nz; public readonly byte Saut;
    public Touche(Vector3 p, Vector3 n, bool saut)
    {
        short S(float v) => (short)Mathf.Clamp(Mathf.RoundToInt(v / Pas), short.MinValue, short.MaxValue);
        sbyte B(float v) => (sbyte)Mathf.Clamp(Mathf.RoundToInt(v * 127f), -127, 127);
        (X, Y, Z, Nx, Ny, Nz, Saut) = (S(p.X), S(p.Y), S(p.Z), B(n.X), B(n.Y), B(n.Z), (byte)(saut ? 1 : 0));
    }
    Touche(byte[] b, int i) => (X, Y, Z, Nx, Ny, Nz, Saut) = (BitConverter.ToInt16(b, i), BitConverter.ToInt16(b, i + 2), BitConverter.ToInt16(b, i + 4), (sbyte)b[i + 6], (sbyte)b[i + 7], (sbyte)b[i + 8], b[i + 9]);
    public Vector3 Pos => new Vector3(X, Y, Z) * Pas;
    public Vector3 Normale => new Vector3(Nx, Ny, Nz) / 127f;

    const int Taille = 10;
    public static string Ecrit(IReadOnlyList<Touche> l)
    {
        var b = new byte[l.Count * Taille];
        for (int i = 0; i < l.Count; i++)
        {
            var t = l[i]; int o = i * Taille;
            BitConverter.TryWriteBytes(b.AsSpan(o), t.X); BitConverter.TryWriteBytes(b.AsSpan(o + 2), t.Y); BitConverter.TryWriteBytes(b.AsSpan(o + 4), t.Z);
            (b[o + 6], b[o + 7], b[o + 8], b[o + 9]) = ((byte)t.Nx, (byte)t.Ny, (byte)t.Nz, t.Saut);
        }
        return Convert.ToBase64String(b);
    }
    public static List<Touche> Lit(string s)
    {
        var l = new List<Touche>(); byte[] b;
        try { b = Convert.FromBase64String(s); } catch (FormatException) { return l; }
        for (int i = 0; i + Taille <= b.Length; i += Taille) l.Add(new Touche(b, i));
        return l;
    }
}

/// <summary>Part d'un coup de pinceau qui revient à une pièce.</summary>
public class Trait
{
    /// <summary>Emplacement de la pièce (« corps », « avant », « oreilles#2 »).</summary>
    public string Piece = "";
    /// <summary>Pièce présente quand on a peint : si une autre la remplace, le trait est ramené à ses proportions.</summary>
    public string Sur = "";
    /// <summary>Pour une pièce de paire peinte sans symétrie : 1 à gauche, -1 à droite ; 0 pour les deux.</summary>
    public int Cote;
    /// <summary>Rayon, en unités du modèle : la peinture grandit avec sa pièce.</summary>
    public float R { get => _r; set => _r = (float)Math.Round(value, 4); }
    float _r;
    public List<Touche> P = new();
}

/// <summary>Un geste de peinture : coup de pinceau ou de gomme, pot, motif. Jamais modifié une fois posé : on le remplace par une copie.</summary>
public class Couche
{
    public Outil Outil;
    public Color C1 = Colors.Black, C2 = Colors.Black;
    /// <summary>Certains motifs ont une seconde teinte facultative (cœur d'une rosette, joints d'une girafe).</summary>
    public bool Deux;
    public float Force { get => _force; set => _force = Net(value); }
    public Effet Effet;
    public bool Visible = true, Miroir = true;
    /// <summary>Emplacements couverts par un pot ou un motif ; vide : toute la bête.</summary>
    public string[] Pieces = Array.Empty<string>();
    public Matieres Sur = Matieres.Robe;
    // motif
    public Motif Motif;
    public float Taille { get => _taille; set => _taille = Net(value); }
    public float Densite { get => _densite; set => _densite = Net(value); }
    public float Etendue { get => _etendue; set => _etendue = Net(value); }
    public int Graine;
    // pinceau et gomme
    public Bord Bord;
    public List<Trait> Traits = new();

    public Couche Avec(Action<Couche> f) { var c = (Couche)MemberwiseClone(); f(c); return c; }

    static Effet Forme(Effet e) => e is Effet.Usure or Effet.Cicatrice ? e : Effet.Mat;
    /// <summary>Vrai si les zones touchées sont les mêmes : seules les teintes ou la force ont changé.</summary>
    public bool MemesZones(Couche o) => o.Outil == Outil && o.Motif == Motif && o.Taille == Taille && o.Densite == Densite && o.Etendue == Etendue && o.Graine == Graine && o.Bord == Bord
        && ReferenceEquals(o.Traits, Traits) && o.Sur == Sur && o.Miroir == Miroir && o.Pieces.SequenceEqual(Pieces) && Forme(o.Effet) == Forme(Effet);

    /// <summary>Trois décimales : un réglage relu est exactement celui qu'on a posé.</summary>
    static float Net(float v) => (float)Math.Round(v, 3);
    float _force = 1f, _taille = 0.5f, _densite = 0.5f, _etendue = 0.6f;

    public Godot.Collections.Dictionary Ecrit()
    {
        var d = new Godot.Collections.Dictionary { ["outil"] = Outil.ToString().ToLowerInvariant(), ["c1"] = C1.ToHtml(false), ["force"] = Force };
        if (Effet != Effet.Mat) d["effet"] = Effet.ToString().ToLowerInvariant();
        if (!Visible) d["cachee"] = true;
        if (!Miroir) d["libre"] = true;
        if (Sur != Matieres.Robe) d["matieres"] = (int)Sur;
        if (Pieces.Length > 0) d["pieces"] = string.Join(",", Pieces);
        if (Outil == Outil.Motif)
        {
            d["motif"] = Motif.ToString().ToLowerInvariant(); d["taille"] = Taille; d["densite"] = Densite; d["etendue"] = Etendue; d["graine"] = Graine;
            if (Deux) d["c2"] = C2.ToHtml(false);
        }
        if (Outil is Outil.Pinceau or Outil.Gomme)
        {
            d["bord"] = Bord.ToString().ToLowerInvariant();
            var l = new Godot.Collections.Array();
            foreach (var t in Traits)
            {
                var e = new Godot.Collections.Dictionary { ["piece"] = t.Piece, ["sur"] = t.Sur, ["r"] = t.R, ["p"] = Touche.Ecrit(t.P) };
                if (t.Cote != 0) e["cote"] = t.Cote;
                l.Add(e);
            }
            d["traits"] = l;
        }
        return d;
    }

    public static Couche Lit(Godot.Collections.Dictionary d)
    {
        bool Nom<T>(string cle, out T v) where T : struct, Enum { v = default; return d.TryGetValue(cle, out var s) && Enum.TryParse(s.AsString(), true, out v) && Enum.IsDefined(v); }
        float F(string cle, float sinon) => d.TryGetValue(cle, out var v) ? Mathf.Clamp(v.AsSingle(), 0f, 1f) : sinon;
        Color T(string cle) => d.TryGetValue(cle, out var v) && Color.HtmlIsValid(v.AsString()) ? Color.FromHtml(v.AsString()) : Colors.Black;
        if (!Nom("outil", out Outil o)) return null;
        var c = new Couche { Outil = o, C1 = T("c1"), Force = F("force", 1f), Visible = !d.ContainsKey("cachee"), Miroir = !d.ContainsKey("libre") };
        if (Nom("effet", out Effet ef)) c.Effet = ef;
        if (d.TryGetValue("matieres", out var m)) c.Sur = (Matieres)(m.AsInt32() & 7);
        if (d.TryGetValue("pieces", out var ps)) c.Pieces = ps.AsString().Split(',', StringSplitOptions.RemoveEmptyEntries);
        if (o == Outil.Motif)
        {
            if (!Nom("motif", out Motif mo) || mo == Motif.Aucun) return null;   // motif d'une version plus récente
            c.Motif = mo; c.Taille = F("taille", 0.5f); c.Densite = F("densite", 0.5f); c.Etendue = F("etendue", 0.6f);
            c.Graine = d.TryGetValue("graine", out var g) ? g.AsInt32() : 0;
            if (d.ContainsKey("c2")) { c.Deux = true; c.C2 = T("c2"); }
        }
        if (o is Outil.Pinceau or Outil.Gomme)
        {
            if (Nom("bord", out Bord b)) c.Bord = b;
            if (d.TryGetValue("traits", out var l) && l.VariantType == Variant.Type.Array)
                foreach (var v in l.AsGodotArray())
                {
                    if (v.VariantType != Variant.Type.Dictionary) continue;
                    var e = v.AsGodotDictionary();
                    var t = new Trait
                    {
                        Piece = e.TryGetValue("piece", out var a) ? a.AsString() : "", Sur = e.TryGetValue("sur", out var s) ? s.AsString() : "",
                        R = e.TryGetValue("r", out var r) ? Mathf.Clamp(r.AsSingle(), 0.001f, 5f) : 0.05f, Cote = e.TryGetValue("cote", out var k) ? Math.Sign(k.AsInt32()) : 0,
                        P = e.TryGetValue("p", out var p) ? Touche.Lit(p.AsString()) : new(),
                    };
                    if (t.Piece != "" && t.P.Count > 0) c.Traits.Add(t);
                }
            if (c.Traits.Count == 0) return null;
        }
        return c;
    }
}

/// <summary>
/// Peinture d'une créature : une pile de couches, de la première posée à la dernière. Ce sont des données, pas une image :
/// chaque coup est attaché à sa pièce, chaque motif est recalculé sur la bête telle qu'elle est. On peut donc changer, déplacer
/// ou agrandir une pièce, et la peau peut être ressoudée ou remodelée, sans rien perdre.
/// </summary>
public class Peinture
{
    public const int MaxCouches = 400, MaxTouches = 24000;
    public readonly List<Couche> Couches = new();

    public bool Vide => Couches.Count == 0;
    public int Touches => Couches.Sum(c => c.Traits.Sum(t => t.P.Count));

    public Peinture Avec(IEnumerable<Couche> l) { Couches.AddRange(l); return this; }

    /// <summary>Copie de la pile ; les couches, jamais modifiées, sont partagées.</summary>
    public Peinture Clone() { var p = new Peinture(); p.Couches.AddRange(Couches); return p; }

    /// <summary>Oublie ce qui est peint sur un emplacement (détail retiré : le suivant ne doit pas en hériter).</summary>
    public void Oublie(string piece)
    {
        for (int i = Couches.Count - 1; i >= 0; i--)
        {
            var c = Couches[i];
            if (c.Traits.Any(t => t.Piece == piece))
            {
                var reste = c.Traits.Where(t => t.Piece != piece).ToList();
                if (reste.Count == 0) { Couches.RemoveAt(i); continue; }
                Couches[i] = c = c.Avec(n => n.Traits = reste);
            }
            if (!c.Pieces.Contains(piece)) continue;
            if (c.Pieces.Length == 1) Couches.RemoveAt(i);
            else Couches[i] = c.Avec(n => n.Pieces = n.Pieces.Where(p => p != piece).ToArray());
        }
    }

    /// <summary>Peint une copie de détail comme son modèle.</summary>
    public void Double(string piece, string copie)
    {
        for (int i = 0; i < Couches.Count; i++)
        {
            var c = Couches[i];
            var plus = c.Traits.Where(t => t.Piece == piece).Select(t => new Trait { Piece = copie, Sur = t.Sur, Cote = t.Cote, R = t.R, P = t.P }).ToList();
            if (plus.Count > 0) c = c.Avec(n => n.Traits = n.Traits.Concat(plus).ToList());
            if (c.Pieces.Contains(piece)) c = c.Avec(n => n.Pieces = n.Pieces.Append(copie).ToArray());
            Couches[i] = c;
        }
    }

    public Godot.Collections.Array Ecrit() { var a = new Godot.Collections.Array(); foreach (var c in Couches) a.Add(c.Ecrit()); return a; }

    public static Peinture Lit(Variant v)
    {
        var p = new Peinture();
        if (v.VariantType != Variant.Type.Array) return p;
        int touches = 0;
        foreach (var e in v.AsGodotArray())
        {
            if (p.Couches.Count >= MaxCouches || e.VariantType != Variant.Type.Dictionary || Couche.Lit(e.AsGodotDictionary()) is not { } c) continue;
            if ((touches += c.Traits.Sum(t => t.P.Count)) > MaxTouches) break;
            p.Couches.Add(c);
        }
        return p;
    }

    /// <summary>Empreinte courte, pour la clé des peaux partagées.</summary>
    public string Empreinte
    {
        get
        {
            if (Vide) return "";
            ulong h = 14695981039346656037; foreach (char k in Json.Stringify(Ecrit())) h = (h ^ k) * 1099511628211;
            return h.ToString("x16");
        }
    }
}
