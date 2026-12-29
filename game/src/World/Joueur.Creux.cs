using Godot;

namespace Chimere.World;

/// <summary>
/// Le joueur dans les galeries : une bête plus grosse que le passage s'arrête devant et baisse la tête, sans jamais entrer
/// dans la roche ni rester prise. La mesure tient compte des pièces gonflées par le joueur.
/// </summary>
public partial class Joueur
{
    /// <summary>Arrêtée devant un passage trop étroit.</summary>
    public bool Coincee { get; private set; }

    /// <summary>Éclat de voix ou de colère qui retombe ; et le bruit que fait la bête, de 0 (immobile) à 1 (lancée ou criant). Au fond des montagnes, on n'est que cela.</summary>
    public float Vacarme; public float Tapage => EnVol ? Mathf.Max(Vacarme, 0.35f) : Mathf.Clamp(Mathf.Max(Vacarme, Mathf.Pow(Mathf.Clamp((VitesseSol - 0.5f) / Mathf.Max(1f, Course - 0.5f), 0, 1), 1.3f) * Mathf.Clamp(0.72f + 0.10f * Longueur, 0.75f, 1.15f) * (Furtive ? 0.5f : 1f)), 0, 1.15f);   // à pas de loup, moitié moins de bruit

    /// <summary>Demi-largeur et hauteur dont la bête a besoin, tête baissée.</summary>
    public const float Jeu = 0.96f;
    public float GabaritLarge => Mathf.Max(_rayon, Largeur * 0.42f);
    public float GabaritHaut => Mathf.Max(HauteurCorps + 0.6f * _rayon, Mathf.Min(Sommet * 0.80f, HauteurCorps * 1.9f)) + 0.15f;
    /// <summary>La galerie autour d'elle (essais).</summary>
    public bool Boyau(out Passage b) => _ile.Boyau(GlobalPosition, out b);
    /// <summary>Envergure à garder pour voler.</summary>
    float Envergure => Mathf.Max(Largeur, Bete?.BodyLength ?? 1f) * 1.1f;

    /// <summary>Ce qui reste de place dans un passage ; négatif : elle n'y tient pas. Devant la bouche, la place ne manque pas.</summary>
    public float Aise(in Passage b) => b.Profond < 0.3f ? 99f : Mathf.Min(b.Large * Jeu - GabaritLarge, b.Haut * 0.94f - GabaritHaut);

    /// <summary>Sous la roche : une paroi touchée en vol ne la fait plus monter, elle glisserait sans fin contre la voûte.</summary>
    bool _souterrain;

    Vector3 Serre(Vector3 vel, in Passage b, float dt)
    {
        var pos = GlobalPosition; var plat = new Vector3(vel.X, 0, vel.Z); float v = plat.Length(); Coincee = false; _souterrain = b.Profond > 6f;
        if (b.Profond > 58.5f && b.Haut > 14f && b.Paroi > GabaritLarge + 2f && !EnVol) return vel;   // au large dans la grande salle
        if (v > 0.05f)
        {
            // Le passage se juge un pas devant l'épaule : trop étroit et pire qu'ici, elle n'avance plus ; reculer reste toujours permis.
            var devant = plat / v; float ici = Aise(b), l = Mathf.Max(_rayon, Longueur * 0.3f) + 0.3f + v * 0.15f;
            if (_ile.Boyau(pos + devant * l, out var d) && Aise(d) is var la && la < 0 && la < ici - 0.03f) { Coincee = !EnVol; vel.X = vel.Z = 0; _vitesse = Mathf.MoveToward(_vitesse, 0, 30f * dt); }
        }
        // La capsule est plus mince que le corps : une bête large se tient à distance des parois, tant que la galerie le permet.
        float veut = Mathf.Min(GabaritLarge, b.Large * Jeu);
        // Repoussée par les bords d'un passage qui ne la laissera pas entrer : elle s'arrête, au lieu de piétiner.
        if (!Coincee && !EnVol && v > 0.05f && b.Paroi < veut && (plat / v).Dot(b.Dedans) < -0.25f && _ile.Boyau(pos + plat / v * (veut + _rayon + 1f), out var fond) && fond.Paroi > 0 && Aise(fond) < 0) { Coincee = true; vel.X = vel.Z = 0; _vitesse = Mathf.MoveToward(_vitesse, 0, 30f * dt); }
        else if (b.Paroi < veut && !Nage)
        {
            // Jamais à la bouche : elle retiendrait celle qui sort. Et une bosse de la paroi la dévie sans l'arrêter.
            var pousse = b.Dedans * (Mathf.Min((veut - b.Paroi) * 5f, 3.5f) * Bruit.Lisse(1.5f, 6f, b.Profond));
            if (v > 0.3f && (plat / v) is var sens && pousse.Dot(sens) < 0 && _ile.Boyau(pos + sens * 2f, out var plus) && plus.Paroi > b.Paroi - 0.7f && plus.Paroi > veut * 0.75f) pousse -= sens * pousse.Dot(sens);
            vel += pousse;
        }
        // En vol, la voûte borne la montée ; un boyau oblige à se poser.
        float voute = _ile.Plafond(pos.X, pos.Z, pos.Y);
        if (EnVol)
        {
            if (_souterrain && IsOnWall()) vel += b.Dedans * 1.6f;
            float reste = voute - pos.Y - Mathf.Max(Sommet, HauteurCorps + 0.4f) - 0.3f; if (reste < 1.5f) vel.Y = Mathf.Min(vel.Y, reste * 2.5f);
            if (b.Large < Envergure * 0.5f || b.Haut < Sommet * 1.7f + 1.2f) vel.Y = Mathf.MoveToward(vel.Y, -5f, 60f * dt);
        }
        else if (vel.Y > 0 && voute - pos.Y < Sommet + 0.3f) vel.Y = Mathf.Min(vel.Y, Mathf.Max(0.5f, (voute - pos.Y - HauteurCorps - 0.5f) * 4f));
        return vel;
    }
}
