using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Chimere.Creatures;

/// <summary>
/// Soudure en couches. Deux pièces sans articulation commune (queue inclinée et pattes, deux cuisses énormes, bras et ventre) peuvent se
/// traverser dans la pose d'assemblage. Soudées, elles partagent une peau, qui se tend en nappe dès que l'une bouge. Une fois la bête
/// debout, on regarde donc de combien chaque contact de ce genre s'ouvre, au repos et au pas. S'il s'ouvre, la peau est refaite : ces
/// deux pièces vont dans des unions différentes, et chacune garde son congé avec la pièce qui la porte. Sans contact qui s'ouvre,
/// rien ne change, ni la peau ni le temps d'assemblage.
/// </summary>
public partial class LivingSkin
{
    /// <summary>
    /// Ouverture tolérée d'un contact, en part de la taille de la bête. Le pli de l'aine ou du coude d'une bête d'origine s'ouvre de 0,04 au
    /// plus au repos et de 0,27 au pas : c'est une peau souple, on n'y touche pas. Une nappe commence vers 0,4 (E2E.tscn -- --peaux).
    /// </summary>
    const float Ouverture = 0.13f, OuvertureAuPas = 0.34f;

    readonly HashSet<(Group, Group)> _separes = new();
    readonly List<(Group a, Group b, Vector3[] p)> _contacts = new();
    List<Lue> _relus;
    List<(List<SkinWelder.Shell> volumes, HashSet<int> invites)> _couches;

    /// <summary>Contacts qui s'ouvraient et que la seconde soudure a séparés, pour les contrôles.</summary>
    public int Separations => _separes.Count;

    /// <summary>Vrai si la première pièce est la seconde, ou la porte de près ou de loin.</summary>
    static bool Porte(Group p, Group g) { for (; g != null; g = g.Up?.Parent) if (g == p) return true; return false; }
    static bool Voisins(Group a, Group b) => a == b || a.Up?.Parent == b || b.Up?.Parent == a;
    bool Fache(Group a, Group b) => _separes.Contains((a, b)) || _separes.Contains((b, a));

    /// <summary>Répartit les volumes en couches où nulle paire séparée ne se retrouve. Une pièce emmène celle qui la porte, en invitée.</summary>
    void Etage()
    {
        _couches = new();
        if (_separes.Count == 0) { _couches.Add((_volumes, new())); return; }
        int Rang(Group g) { int n = 0; for (; g.Up != null; g = g.Up.Parent) n++; return n; }
        var groupes = _maitres.Select(m => m.g).Distinct().OrderBy(Rang).ToList();   // tri stable : qui porte passe avant qui est porté
        var chez = new Dictionary<Group, int>(); var membres = new List<(HashSet<Group> tous, HashSet<Group> invites)>();
        foreach (var g in groupes)
        {
            var porteur = g.Up?.Parent; if (porteur != null && !groupes.Contains(porteur)) porteur = null;
            int k = porteur == null ? 0 : chez[porteur];
            bool Va(int i) => !membres[i].tous.Any(m => Fache(m, g)) && (porteur == null || membres[i].tous.Contains(porteur) || !membres[i].tous.Any(m => Fache(m, porteur)));
            if (k >= membres.Count || !Va(k)) k = Enumerable.Range(0, membres.Count).Where(Va).DefaultIfEmpty(membres.Count).First();
            if (k == membres.Count) membres.Add((new(), new()));
            if (porteur != null && membres[k].tous.Add(porteur)) membres[k].invites.Add(porteur);
            membres[k].tous.Add(g); membres[k].invites.Remove(g); chez[g] = k;
        }
        foreach (var (tous, invites) in membres)
            _couches.Add((_volumes.Where(v => tous.Contains(_maitres[v.Tag].g)).ToList(), _volumes.Where(v => invites.Contains(_maitres[v.Tag].g)).Select(v => v.Tag).ToHashSet()));
    }

    /// <summary>Une seule peau à partir des couches. Une couche que le moteur n'a pas su unir fait renoncer à la soudure, comme avant.</summary>
    SkinWelder.Result Reunit(List<SkinWelder.Result> couches)
    {
        if (couches.Any(c => c == null)) return null;
        for (int i = 1; i < couches.Count; i++) { var invites = _couches[i].invites; SkinWelder.Ajoute(couches[0], couches[i], invites.Contains, tag => _maitres[tag].g.Up == null); }
        return couches[0];
    }

    /// <summary>Relève où se touchent des pièces qui ne sont pas voisines.</summary>
    void Contacts(SkinWelder.Result r, List<(string key, Group g)> owners)
    {
        _contacts.Clear(); var premier = new Dictionary<(int, int), int>(); var vus = new Dictionary<(Group, Group), HashSet<int>>(); var rang = new Dictionary<Group, int>();
        int Rang(Group g) { if (!rang.TryGetValue(g, out int k)) rang[g] = k = rang.Count; return k; }
        foreach (var (a, b, c, src) in r.T)
            foreach (var (x, y) in new[] { (a, b), (b, c), (c, a) })
            {
                var k = x < y ? (x, y) : (y, x); int tag = r.Tag(src);
                if (!premier.TryGetValue(k, out int o)) { premier[k] = tag; continue; }
                Group g = owners[tag].g, h = owners[o].g; if (Voisins(g, h) || _files.Any(f => f.g == g) && _files.Any(f => f.g == h)) continue;   // entre bras de poulpe, la nappe est voulue
                var paire = Rang(g) < Rang(h) ? (g, h) : (h, g);
                if (!vus.TryGetValue(paire, out var l)) vus[paire] = l = new();
                l.Add(x); l.Add(y);
            }
        foreach (var ((g, h), l) in vus) _contacts.Add((g, h, l.Select(i => r.P[i]).ToArray()));
    }

    /// <summary>Contacts entre pièces non voisines, et leur plus grande ouverture au repos et au pas (part de la taille de la bête).</summary>
    IEnumerable<(Group a, Group b, float repos, float pas)> Ouvertures()
    {
        float taille = Mathf.Max(0.2f, Mathf.Max(BackLength, _c.Walker?.RestHeight ?? 0)); var m = new Mix(); var poses = new[] { Pose(), Pas(1f), Pas(-1f) };
        foreach (var (a, b, p) in _contacts)
        {
            float Pire(Transform3D[] pose)
            {
                Vector3 Va(Group g, Vector3 x) { Weigh(g, x, m); var q = Vector3.Zero; for (int i = 0; i < m.N; i++) q += m.W[i] * (pose[m.I[i]] * x); return q; }
                return p.Max(x => Va(a, x).DistanceTo(Va(b, x))) / taille;
            }
            yield return (a, b, Pire(poses[0]), Mathf.Max(Pire(poses[1]), Pire(poses[2])));
        }
    }

    /// <summary>Pose de repos, un pas en avant ou en arrière : pattes en diagonale, bras à l'opposé, queue de côté.</summary>
    Transform3D[] Pas(float sens)
    {
        var pose = Pose();
        void Tourne(Node3D racine, Vector3 axe, float angle)
        {
            var t = About(Rel(racine).Origin, new Basis(axe, angle));
            for (int i = 0; i < _bones.Count; i++) if (_bones[i].Node is { } n && (n == racine || racine.IsAncestorOf(n))) pose[i] = t * pose[i];
        }
        foreach (var l in _c.Legs) if (!l.Souple) Tourne(l.Upper, Vector3.Right, 0.30f * sens * (l.Front == l.Left ? 1 : -1));
        foreach (var l in _c.Arms) if (!l.Souple) Tourne(l.Upper, Vector3.Right, 0.25f * sens * (l.Left ? 1 : -1));
        if (_c.TailSegments.Count > 0 && !_c.QueueSouple) Tourne(_c.TailSegments[0], Vector3.Up, 0.25f * sens);
        return pose;
    }

    /// <summary>
    /// Sépare deux pièces et ce qu'elles portent. De deux membres différents, les membres entiers : la cuisse écartée, le mollet
    /// toucherait à son tour. D'un membre et du tronc qui le porte, la pièce fautive et sa suite : l'épaule, elle, reste soudée.
    /// </summary>
    void Desunit(Group a, Group b)
    {
        static Group Souche(Group g, Group autre) { while (g.Up != null && !Porte(g.Up.Parent, autre)) g = g.Up.Parent; return g; }
        var tous = _groups.Values.Distinct().ToList(); List<Group> Suite(Group g) => tous.Where(x => Porte(g, x)).ToList();
        if (Porte(a, b)) { foreach (var y in Suite(b)) _separes.Add((a, y)); return; }
        if (Porte(b, a)) { foreach (var x in Suite(a)) _separes.Add((x, b)); return; }
        foreach (var x in Suite(Souche(a, b))) foreach (var y in Suite(Souche(b, a))) _separes.Add((x, y));
    }

    /// <summary>La bête est debout : refait la peau si des pièces étrangères l'une à l'autre se la disputent.</summary>
    public void Separe()
    {
        // Une pièce écartée en découvre parfois une autre : deux reprises au plus.
        for (int tour = 0; tour < 2 && Defait(); tour++) { Trie(); Unit(); Soude(); Finit(); Commit(); }
        _contacts.Clear(); _relus = null; Garde();
    }

    /// <summary>Cherche les contacts qui s'ouvrent ; s'il y en a, retire la peau, qui est alors à recalculer.</summary>
    public bool Defait()
    {
        var lus = _relus; _relus = null; if (lus == null || Mesh == null) return false;
        int avant = _separes.Count;
        foreach (var (a, b, repos, pas) in Ouvertures().ToList()) if (repos > Ouverture || pas > OuvertureAuPas) Desunit(a, b);
        _contacts.Clear(); if (_separes.Count == avant) { Garde(); return false; }
        _aGarder = null; _teinteAGarder = null;
        _c.RemoveChild(_skeleton); _skeleton.Free(); _skeleton = null; Mesh = null; _corne = _outre = null; _toile = null; _teinte = _enduit = null; Surfaces.Clear(); Repliees.Clear();
        foreach (var b in _bones) b.Tendeur = -1;
        _lus = lus; return true;
    }
}
