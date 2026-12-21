using Godot;

namespace Sandbreaker.Game.Match;

/// <summary>Paints smoke, dust and debris over the units.</summary>
public partial class SmokeLayer : Node2D
{
    private readonly SpriteBatch _batch = new(ArtLibrary.Instance);
    private readonly ParticleList _particles;

    public SmokeLayer(ParticleList particles)
    {
        _particles = particles;
        SpriteBatch.Prepare(this, TextureFilterEnum.Linear);
    }

    public void Refresh(Rect2 view)
    {
        _batch.Area = view;
        QueueRedraw();
    }

    public override void _Draw()
    {
        _batch.Clear();
        _particles.DrawSolid(_batch);
        _batch.Flush(this);
    }
}
