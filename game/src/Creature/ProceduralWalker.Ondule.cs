using System.Collections.Generic;
using System.Linq;
using Godot;
using Chimere.Core;

namespace Chimere.Creatures;

/// <summary>
/// Corps qui ondule : murène, anguille, serpent, et toute longue queue à file d'os (« queue souple », nœuds Seg2 à SegN vides sous Seg1).
/// Chaque tronçon a un cap et une pente. Le cap est celui qu'avait l'animal quand il est passé là (la queue passe où la tête est passée),
/// plus une onde qui court de la tête à la pointe. Dans l'eau, l'onde recule plus vite que l'animal n'avance et s'amplifie vers la pointe ;
/// à terre, elle est fixe dans le monde : chaque anneau glisse dans la trace du précédent, et la file épouse le relief.
/// Sans pattes, le tronc ondule avec la queue. À l'arrêt, le corps se love. Rien ici ne suppose une murène.
/// </summary>
public partial class ProceduralWalker
{
    static readonly float[] Boucle = { 0.10f, 0.18f, 0.32f, 0.42f, 0.46f, 0.42f, 0.30f, 0.18f, 0.06f };   // angle pris par articulation, corps lové
    const float BoucleTronc = 0.50f;

    Node3D[] _file = System.Array.Empty<Node3D>();   // articulations de la queue ; la dernière n'est que la pointe
    Vector3[] _filePas; Vector3[] _fileAt; float[] _fileBas, _fileSol, _filePente;
    bool _serpent;                 // sans pattes : le tronc fait partie de l'onde
    float _fileL, _fileDemi, _fileEch;
    readonly List<(float s, float cap, float tangage)> _trace = new();   // abscisse parcourue, cap et tangage de l'animal à cet endroit
    float _chemin, _capFile, _capVu = float.NaN, _onde, _love, _eau, _allant;
    int _tourFile;
    Spring _ressort;               // attaque : 1 ramassé en S, -1 tendu comme un fouet

    void PrepareFile()
    {
        _file = _c.QueueSouple ? _c.TailSegments.ToArray() : System.Array.Empty<Node3D>();
        _serpent = _file.Length > 0 && _c.Legs.Count == 0;
        PrepareSpire(); _trace.Clear(); _capVu = float.NaN; _ressort = default; _love = 1; _onde = 0; _eau = 0; _allant = 0;
        if (_file.Length == 0) return;
        int n = _file.Length - 1;
        var racine = PartValidator.RelativeTransform((Node3D)_file[0].GetParent(), _c);
        _fileEch = Mathf.Abs(racine.Basis.Scale.Y); _fileDemi = 0.5f * _c.Living.BackLength;
        _filePas = Enumerable.Range(0, n).Select(i => _file[i + 1].Position * _fileEch).ToArray();
        _fileL = _filePas.Sum(p => p.Length());
        _fileAt = new Vector3[n + 1]; _filePente = new float[n]; _fileSol = new float[n + 1]; System.Array.Fill(_fileSol, float.NaN);
        // Ventre sous chaque articulation : de combien elle se tient au-dessus du sol.
        _fileBas = new float[n + 1]; float pas = _fileL / n / _fileEch;
        if (_file[0] is MeshInstance3D { Mesh: { } m })
            foreach (var v in m.GetFaces()) { int k = Mathf.RoundToInt(-v.Z / pas); if (k >= 0 && k <= n) _fileBas[k] = Mathf.Max(_fileBas[k], -v.Y * _fileEch); }
        for (int k = 0; k <= n; k++) _fileBas[k] = Mathf.Max(0.012f, _fileBas[k]);
    }

    /// <summary>Longueur sur laquelle l'onde court : le corps entier d'un serpent, la queue seule d'une bête à pattes.</summary>
    float LongueurOnde => _serpent ? _fileL + 2f * _fileDemi : _fileL;

    /// <summary>Cap d'un point du corps, à « s » mètres derrière le milieu du tronc, par rapport à celui de l'animal (hors trace).</summary>
    float Onde(float s)
    {
        float L = LongueurOnde, u = Mathf.Clamp(_serpent ? (s + _fileDemi) / L : (s - _fileDemi) / L, 0, 1);
        float k = Mathf.Tau / (L * Mathf.Lerp(0.62f, 0.85f, _eau));
        float serre = 0.75f * Mathf.Max(0, _ressort.X) * Mathf.Sin(Mathf.Tau * 1.25f * u) * Mathf.Min(1f, 4f * u);
        float repos = _serpent ? 0 : 0.30f * (1f - _allant) * u * Mathf.Sin(_time * 0.55f - 2.5f * u);   // la queue d'une bête à l'arrêt se balance lentement
        return Ampleur(u) * Mathf.Sin(_onde - k * s) + serre + repos;
    }

    /// <summary>Fait avancer l'onde et la trace, puis donne au tronc d'un serpent sa part du mouvement.</summary>
    void AvanceFile(Transform3D xf, float dt, float speed)
    {
        if (_file.Length == 0) return;
        float cap = Mathf.Atan2(xf.Basis.Z.X, xf.Basis.Z.Z), tourne = float.IsNaN(_capVu) ? 0 : Mathf.AngleDifference(_capVu, cap);
        _capVu = cap; _capFile += tourne;
        float devant = Mathf.Clamp(new Vector3(Velocity.X, Velocity.Y, Velocity.Z).Dot(xf.Basis.Z.Normalized()), -2f, 14f);
        // Sur place, la trace s'oublie peu à peu : la queue finit par se ranger derrière.
        _chemin += dt * (Mathf.Abs(devant) + 0.35f * Mathf.Sqrt(_fileEch));
        _trace.Add((_chemin, _capFile, Mathf.Asin(Mathf.Clamp(xf.Basis.Z.Normalized().Y, -1, 1))));
        int vieux = 0; while (vieux + 2 < _trace.Count && _trace[vieux + 1].s < _chemin - LongueurOnde - 0.5f) vieux++;
        if (vieux > 40) _trace.RemoveRange(0, vieux);

        _eau = Mathf.MoveToward(_eau, Swimming ? 1f : 0f, dt * 2.5f);
        _allant = Mathf.Lerp(_allant, Mathf.Clamp(speed * 2.2f, 0, 1), 1f - Mathf.Exp(-5f * dt));
        bool calme = speed < 0.30f && Mathf.Abs(_turn.X) < 0.5f && !Striking && !Airborne && _reachHold <= 0;
        _love = Mathf.MoveToward(_love, calme ? 1f : 0f, dt * (calme ? 0.35f : 1.6f));
        _ressort.Step(!Striking ? 0 : _strikeT < Windup ? 1f : _strikeT < Impact + 0.10f ? -1f : 0f, Striking ? 20f : 6f, dt);
        float k = Mathf.Tau / (LongueurOnde * Mathf.Lerp(0.62f, 0.85f, _eau));
        // À terre l'onde avance juste autant que le corps ; dans l'eau elle glisse d'un bon tiers, et ne s'éteint jamais.
        _onde = Mathf.PosMod(_onde + dt * Mathf.Lerp(k * devant, k * Mathf.Max(0, devant) * 1.35f + 1.5f / Mathf.Sqrt(Mathf.Max(0.4f, LongueurOnde * 0.5f)), _eau), Mathf.Tau);
        AvanceSpire(dt);
        if (!_serpent) return;
        float love = Mathf.SmoothStep(0, 1, _love), calmeOnde = 1f - 0.45f * love;
        _hipYaw = new Spring { X = Onde(_fileDemi) * calmeOnde + love * BoucleTronc * 0.5f }; _chestYaw = new Spring { X = Onde(-_fileDemi) * calmeOnde - love * BoucleTronc * 0.5f };
        // Le milieu du tronc va et vient de travers, juste ce qu'il faut pour que l'animal file droit.
        _sway = new Spring { X = -Ampleur(_fileDemi / LongueurOnde) * calmeOnde / k * Mathf.Cos(_onde) };
    }

    /// <summary>Amplitude de l'onde (radians) à la part « u » de sa longueur. Dans l'eau elle monte vers la pointe ; à terre elle est la même partout, sinon la trace déraperait.</summary>
    float Ampleur(float u)
    {
        float eau = (_serpent ? 0.16f + 0.50f * u : 0.55f * u) * (0.42f + 0.58f * _ardeur), sol = (_serpent ? 0.62f : 0.30f * Mathf.Min(1f, 2f * u)) * _allant;
        return Mathf.Lerp(sol, eau, _eau) * Mathf.Clamp(1f + 0.9f * Mathf.Min(0, _ressort.X), 0, 1);
    }

    /// <summary>Tronc posé au sol d'une bête sans pattes : il suit la pente sous lui.</summary>
    void TroncAuSol(Transform3D xf, ref float haut, ref float tangage)
    {
        float av = Ground(xf * new Vector3(0, 0, _fileDemi + 0.10f), xf.Origin.Y).Y - xf.Origin.Y, ar = Ground(xf * new Vector3(0, 0, -_fileDemi), xf.Origin.Y).Y - xf.Origin.Y;
        av = Mathf.Clamp(av, -0.6f, 0.6f); ar = Mathf.Clamp(ar, -0.6f, 0.6f);
        haut += Mathf.Max(0.5f * (av + ar), 0); tangage -= Mathf.Atan2(av - ar, 2f * _fileDemi + 0.10f);
    }

    /// <summary>Pose la file : cap et pente de chaque tronçon, dans l'espace de la créature.</summary>
    void PoseFile(Transform3D xf, float dt)
    {
        if (_file.Length == 0) return;
        int n = _filePas.Length;
        var racine = PartValidator.RelativeTransform((Node3D)_file[0].GetParent(), _c);
        var porte = racine.Basis.Orthonormalized().GetRotationQuaternion();
        float love = _serpent ? Mathf.SmoothStep(0, 1, _love) : 0, calme = 1f - 0.45f * love;
        float maintenant = _trace.Count > 0 ? _trace[^1].cap : 0, incline = _trace.Count > 0 ? _trace[^1].tangage : 0;
        float tronc = _pitch + _lifePitch, sol = Swimming ? 0f : Airborne ? 0f : 1f, oy = xf.Origin.Y;
        Relief(xf, dt);
        var at = racine * _file[0].Position; _fileAt[0] = at;
        float s = _fileDemi, tour = love * BoucleTronc * 0.5f, pente = tronc, avant = float.NaN; int j = _trace.Count - 1;
        const float Pli = 0.42f;
        for (int i = 0; i < n; i++)
        {
            float l = _filePas[i].Length(), u = (i + 0.5f) / n;
            s += 0.5f * l;
            while (j > 0 && _trace[j].s > _chemin - s) j--;
            float suivi = _trace.Count > 0 ? Mathf.Clamp(_trace[j].cap - maintenant, -2.6f, 2.6f) : 0;
            tour += love * Boucle[Mathf.Min(Boucle.Length - 1, i * Boucle.Length / n)];
            float cap = suivi + tour + (dt > 0 ? Onde(s) * calme : 0);
            if (!float.IsNaN(avant)) cap = avant + Mathf.Clamp(cap - avant, -0.62f, 0.62f);
            avant = cap; s += 0.5f * l;
            // Dans l'eau, la queue repasse où le corps est passé ; à terre, elle descend jusqu'au sol, puis le suit.
            float libre = tronc * (1f - u) * (1f - u) + (_trace.Count > 0 ? incline - _trace[j].tangage : 0) - (Airborne ? 0.25f * u : 0), e = libre;
            if (sol > 0)
            {
                float chute = at.Y - (float.IsNaN(_fileSol[i + 1]) ? 0 : _fileSol[i + 1] - oy) - _fileBas[i + 1];
                e = chute <= 0 ? Mathf.Asin(Mathf.Min(0.8f, -chute / l)) : -Mathf.Min(Mathf.Min(0.95f, 0.9f * Mathf.Sqrt(2f * Pli * chute / l)), chute < l ? Mathf.Asin(chute / l) : 2f);
            }
            e = pente + Mathf.Clamp(e - pente, -Pli, Pli);
            _filePente[i] = dt > 0 ? Mathf.Lerp(_filePente[i], e, 1f - Mathf.Exp(-14f * dt)) : e; pente = _filePente[i];
            var q = new Quaternion(Vector3.Up, cap) * new Quaternion(Vector3.Right, pente) * Quaternion.Identity.Slerp(_c.TailBase, (1f - u) * (1f - u));
            if (_spire)
            {
                q = (porte * PlieSpire(i, n, (porte.Inverse() * q).Normalized())).Normalized();
                // Jamais sous terre : l'os qui y entrerait se relève juste assez.
                var d = q * _filePas[i]; float bas = (float.IsNaN(_fileSol[i + 1]) ? 0 : _fileSol[i + 1] - oy) + _fileBas[i + 1] - at.Y, plat = new Vector2(d.X, d.Z).Length();
                if (sol > 0 && d.Y < bas && plat > 1e-4f) q = (new Quaternion(new Vector3(-d.Z, 0, d.X) / plat, Mathf.Asin(Mathf.Clamp(bas / l, -1, 0.95f)) - Mathf.Atan2(d.Y, plat)) * q).Normalized();
            }
            _file[i].Quaternion = (porte.Inverse() * q).Normalized(); porte = q;
            at += q * _filePas[i]; _fileAt[i + 1] = at;
        }
    }

    /// <summary>Hauteur du sol sous chaque articulation, relevée à tour de rôle et suivie en douceur.</summary>
    void Relief(Transform3D xf, float dt)
    {
        if (dt <= 0 || Swimming || Airborne) { System.Array.Fill(_fileSol, float.NaN); return; }
        int n = _fileSol.Length;
        for (int i = 1; i < n; i++)
        {
            bool neuf = float.IsNaN(_fileSol[i]);
            if (!neuf && i % 3 != _tourFile % 3) continue;
            float y = Ground(xf * _fileAt[i], xf.Origin.Y).Y;
            _fileSol[i] = neuf ? y : Mathf.Lerp(_fileSol[i], y, 1f - Mathf.Exp(-36f * dt));
        }
        _tourFile++;
    }

    /// <summary>Pose de repos : corps lové, sans onde.</summary>
    void PoseFileRepos()
    {
        if (_file.Length == 0) return;
        _love = 1; _trace.Clear();
        if (_serpent && _c.Living.Mesh != null) _c.Living.BendSpine(new Vector3(0, -BoucleTronc, 0), 0);
        PoseFile(Transform3D.Identity, 0);
    }
}
