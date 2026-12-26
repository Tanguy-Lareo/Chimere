using Godot;

namespace Chimere.BuilderUi;

/// <summary>Une stat en barre : libellé, valeur, et écart dû au dernier changement.</summary>
public partial class StatBar : Control
{
    public string Label = "";
    public float Max = 10f;
    float _value, _previous;
    float _shown;   // valeur animée

    public StatBar() { CustomMinimumSize = new Vector2(0, 35); MouseFilter = MouseFilterEnum.Ignore; }

    public void Set(float value, float previous)
    {
        _value = value; _previous = previous;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (Mathf.Abs(_shown - _value) < 0.005f) { if (_shown != _value) { _shown = _value; QueueRedraw(); } return; }
        _shown = Mathf.Lerp(_shown, _value, 1f - Mathf.Exp(-14f * (float)delta));
        QueueRedraw();
    }

    public override void _Draw()
    {
        var font = GetThemeDefaultFont();
        float w = Size.X;
        DrawString(font, new Vector2(0, 15), Label, HorizontalAlignment.Left, w, 15, Ui.Os);

        float d = _value - _previous;
        string val = Ui.Nombre(_value);
        DrawString(font, new Vector2(0, 15), val, HorizontalAlignment.Right, w, 15, Ui.Os);
        if (Mathf.Abs(d) > 0.004f)
        {
            float vw = font.GetStringSize(val, HorizontalAlignment.Left, -1, 15).X;
            string ds = (d > 0 ? "+" : "−") + Ui.Nombre(Mathf.Abs(d), "0.##");
            DrawString(font, new Vector2(0, 15), ds, HorizontalAlignment.Right, w - vw - 10, 14, d > 0 ? Ui.Vert : Ui.Rouge);
        }

        var bar = new Rect2(0, 22, w, 8);
        DrawRect(bar, Ui.FondCreux);
        float cur = Mathf.Clamp(_shown / Max, 0, 1) * w, prev = Mathf.Clamp(_previous / Max, 0, 1) * w;
        float baseW = Mathf.Min(cur, prev);
        DrawRect(new Rect2(0, 22, baseW, 8), Ui.Turquoise.Darkened(0.12f));
        if (cur > prev + 0.5f) DrawRect(new Rect2(prev, 22, cur - prev, 8), Ui.Vert.Lightened(0.1f));
        else if (prev > cur + 0.5f) DrawRect(new Rect2(cur, 22, prev - cur, 8), Ui.Rouge.Darkened(0.15f));
        DrawRect(bar, Ui.BordDoux, false, 1f);
        if (_value > Max) DrawRect(new Rect2(w - 3, 20, 3, 12), Ui.TurquoiseVif);   // dépasse l'échelle
    }
}

/// <summary>Poids contre portance : la barre vire au rouge quand le poids dépasse le repère de portance.</summary>
public partial class ChargeBar : Control
{
    float _weight, _portance, _prevWeight, _prevPortance;

    public ChargeBar() { CustomMinimumSize = new Vector2(0, 52); MouseFilter = MouseFilterEnum.Ignore; }

    public void Set(float weight, float portance, float prevWeight, float prevPortance)
    {
        _weight = weight; _portance = portance; _prevWeight = prevWeight; _prevPortance = prevPortance;
        QueueRedraw();
    }

    static string Delta(float d) => Mathf.Abs(d) < 0.5f ? "" : $"{(d > 0 ? "+" : "−")}{Mathf.RoundToInt(Mathf.Abs(d))} kg";

    public override void _Draw()
    {
        var font = GetThemeDefaultFont();
        float w = Size.X;
        bool over = _weight > _portance + 0.001f;
        var wc = over ? Ui.Rouge.Lightened(0.2f) : Ui.Os;
        DrawString(font, new Vector2(0, 15), $"Poids {Mathf.RoundToInt(_weight)} kg", HorizontalAlignment.Left, w, 15, wc);
        DrawString(font, new Vector2(0, 15), $"Portance {Mathf.RoundToInt(_portance)} kg", HorizontalAlignment.Right, w, 15, Ui.Os);

        var bar = new Rect2(0, 23, w, 10);
        DrawRect(bar, Ui.FondCreux);
        float max = Mathf.Max(Mathf.Max(_weight, _portance) * 1.12f, 1f);
        float ww = Mathf.Clamp(_weight / max, 0, 1) * w, pw = Mathf.Clamp(_portance / max, 0, 1) * w;
        if (over)
        {
            DrawRect(new Rect2(0, 23, pw, 10), Ui.Rouge.Darkened(0.35f));
            DrawRect(new Rect2(pw, 23, ww - pw, 10), Ui.Rouge);
        }
        else DrawRect(new Rect2(0, 23, ww, 10), Ui.Turquoise.Darkened(0.12f));
        DrawRect(bar, Ui.BordDoux, false, 1f);
        DrawRect(new Rect2(pw - 1, 19, 2, 18), Ui.Os);   // repère de portance

        // Écarts dus au dernier changement : plus lourd = défavorable, plus de portance = favorable.
        float dw = _weight - _prevWeight, dp = _portance - _prevPortance;
        if (Delta(dw) != "") DrawString(font, new Vector2(0, 49), Delta(dw), HorizontalAlignment.Left, w, 13, dw > 0 ? Ui.Rouge.Lightened(0.1f) : Ui.Vert);
        if (Delta(dp) != "") DrawString(font, new Vector2(0, 49), Delta(dp), HorizontalAlignment.Right, w, 13, dp > 0 ? Ui.Vert : Ui.Rouge.Lightened(0.1f));
    }
}
