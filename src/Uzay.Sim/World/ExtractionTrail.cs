using System.Numerics;

namespace Uzay.Sim.World;

public enum ExtractionKind { Stream, Fracture, Release, Collection }

/// <summary>Transient observations of completed transactions. Distances are in simulation units.</summary>
public readonly record struct Extraction(ExtractionKind Kind, long Tick, int ShipId, int ObjectId,
    string Good, Vector2 From, Vector2 To, float Amount, bool Exhausted);

/// <summary>Presentation history, independent of render cadence, not part of saved or replayed state.</summary>
public sealed class ExtractionTrail
{
    private const int Limit = 192;
    private const int Lifetime = 2 * SimClock.TicksPerSecond;
    private readonly List<Extraction> _recent = new(32);
    private long _tick;
    public IReadOnlyList<Extraction> Recent => _recent;

    internal void Reset(long tick)
    {
        _recent.Clear();
        _tick = tick;
    }

    internal void Advance(long tick)
    {
        _tick = tick;
        int expired = 0;
        while (expired < _recent.Count && tick - _recent[expired].Tick >= Lifetime) expired++;
        if (expired > 0) _recent.RemoveRange(0, expired);
    }

    internal void Record(ExtractionKind kind, int ship, int id, string good, Vector2 from, Vector2 to, float amount, bool exhausted = false)
    {
        if (_recent.Count >= Limit) _recent.RemoveAt(0);
        _recent.Add(new(kind, _tick, ship, id, good, from, to, amount, exhausted));
    }

    internal void Mined(Asteroid rock, int shipId, ReadOnlySpan<AsteroidGrid.Cell> before, float previous)
    {
        var after = AsteroidGrid.Remaining(rock);
        // The number of glints follows extracted mass, never the number of frames rendered.
        if (MathF.Ceiling(previous * 5) > MathF.Ceiling(rock.Amount * 5))
            Record(ExtractionKind.Stream, shipId, rock.Id, rock.Good,
                AsteroidGrid.Contact(rock, before), rock.Position, previous - rock.Amount);
        for (int i = before.Length; i > after.Length; i--)
            Record(ExtractionKind.Fracture, shipId, rock.Id, rock.Good,
                AsteroidGrid.Contact(rock, before[..i]), rock.Position, previous - rock.Amount, i == 1);
    }
}
