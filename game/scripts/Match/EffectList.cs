using Godot;

namespace Sandbreaker.Game.Match;

public enum EffectLayer { Ground, Low, High }

/// <summary>Short-lived pictures: explosions, smoke, tracers and marks on the ground.</summary>
public sealed class EffectList
{
    private const int MaxMarks = 900;
    private const int MaxEffects = 1500;

    private struct Effect
    {
        public Sprite Sprite;
        public Vector2 From;
        public Vector2 To;
        public float Rotation;
        public float Scale;
        public double Start;
        public float Duration;
        /// <summary>Fixed frame, or -1 to animate.</summary>
        public int Frame;
        public bool Fade;
        public Color Color;
        public EffectLayer Layer;
    }

    private readonly List<Effect> _effects = [];
    private readonly List<Effect> _marks = [];
    private double _time;

    public void Advance(double delta)
    {
        _time += delta;
        _effects.RemoveAll(effect => _time >= effect.Start + effect.Duration);
        _marks.RemoveAll(mark => _time >= mark.Start + mark.Duration);
    }

    /// <summary>Plays an animation once. Looping sheets need a <paramref name="duration"/>.</summary>
    public void Play(Sprite sprite, Vector2 position, EffectLayer layer = EffectLayer.High, float rotation = 0,
        float scale = 1, float delay = 0, float duration = 0)
    {
        if (_effects.Count < MaxEffects)
        {
            _effects.Add(new Effect
            {
                Sprite = sprite, From = position, To = position, Rotation = rotation, Scale = scale, Start = _time + delay,
                Duration = duration > 0 ? duration : sprite.Duration, Frame = -1, Fade = duration > 0, Color = Colors.White, Layer = layer,
            });
        }
    }

    /// <summary>A picture that flies from one point to another.</summary>
    public void Fly(Sprite sprite, Vector2 from, Vector2 to, float seconds, float scale = 1, float delay = 0)
    {
        if (_effects.Count < MaxEffects)
        {
            _effects.Add(new Effect
            {
                Sprite = sprite, From = from, To = to, Rotation = (to - from).Angle(), Scale = scale, Start = _time + delay,
                Duration = seconds, Frame = sprite.Loop ? -1 : 0, Color = Colors.White, Layer = EffectLayer.High,
            });
        }
    }

    /// <summary>Leaves a mark on the ground that fades away.</summary>
    public void Mark(Sprite sprite, int frame, Vector2 position, float rotation, float seconds, Color color)
    {
        if (_marks.Count >= MaxMarks)
        {
            _marks.RemoveAt(0);
        }
        _marks.Add(new Effect
        {
            Sprite = sprite, From = position, To = position, Rotation = rotation, Scale = 1, Start = _time,
            Duration = seconds, Frame = frame, Fade = true, Color = color, Layer = EffectLayer.Ground,
        });
    }

    public void Draw(SpriteBatch batch, EffectLayer layer)
    {
        foreach (Effect effect in layer == EffectLayer.Ground ? _marks : _effects)
        {
            float age = (float)(_time - effect.Start);
            if (effect.Layer != layer || age < 0)
            {
                continue;
            }
            float progress = age / effect.Duration;
            Color color = effect.Color;
            if (effect.Fade)
            {
                color.A *= Math.Min(1, (1 - progress) * 3);
            }
            batch.Add(effect.Sprite, effect.Frame >= 0 ? effect.Frame : effect.Sprite.FrameAt(age),
                effect.From.Lerp(effect.To, progress), effect.Rotation, color, effect.Scale);
        }
    }
}
