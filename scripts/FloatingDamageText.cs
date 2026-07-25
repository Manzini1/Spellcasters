using Godot;

namespace Spellcasters;

public partial class FloatingDamageText : Label3D
{
    private const float Lifetime = 1.25f;
    private const float RiseSpeed = 1.45f;

    private float _age;
    private Color _baseColor = new(1.0f, 0.88f, 0.32f, 1.0f);

    public void Initialize(int damage)
    {
        Text = $"-{damage}";
        FontSize = 42;
        PixelSize = 0.014f;
        Billboard = BaseMaterial3D.BillboardModeEnum.Enabled;
        Modulate = _baseColor;
        OutlineSize = 10;
        OutlineModulate = new Color(0.08f, 0.02f, 0.0f, 1.0f);
    }

    public void InitializeHealing(int amount)
    {
        _baseColor = new Color(0.42f, 1.0f, 0.35f, 1.0f);
        Text = $"+{amount}";
        FontSize = 42;
        PixelSize = 0.014f;
        Billboard = BaseMaterial3D.BillboardModeEnum.Enabled;
        Modulate = _baseColor;
        OutlineSize = 10;
        OutlineModulate = new Color(0.02f, 0.08f, 0.02f, 1.0f);
    }

    public override void _Process(double delta)
    {
        var step = (float)delta;
        _age += step;
        Position += Vector3.Up * RiseSpeed * step;

        var t = Mathf.Clamp(_age / Lifetime, 0.0f, 1.0f);
        var scale = Mathf.Lerp(1.15f, 0.82f, t);
        Scale = Vector3.One * scale;
        Modulate = new Color(_baseColor.R, _baseColor.G, _baseColor.B, 1.0f - t);

        if (_age >= Lifetime)
            QueueFree();
    }
}
