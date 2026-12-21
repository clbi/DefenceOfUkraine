using System.Diagnostics.CodeAnalysis;

namespace Sandbreaker.Net;

/// <summary>
/// Protects the host from clients that send garbage or far too much. Packets that break the rules
/// are thrown away, and a client that keeps doing it is <see cref="IsHopeless"/>.
/// </summary>
internal sealed class PeerGuard
{
    private const int MaxStrikes = 10;
    private const double PacketsPerSecond = 100;
    private const double Burst = 300;

    private readonly Dictionary<int, Record> _records = [];

    private sealed class Record
    {
        public int Strikes;
        public double Allowance = Burst;
    }

    public void Update(double deltaSeconds)
    {
        foreach (Record record in _records.Values)
        {
            record.Allowance = Math.Min(Burst, record.Allowance + deltaSeconds * PacketsPerSecond);
        }
    }

    public void Forget(int peer) => _records.Remove(peer);
    public bool IsHopeless(int peer) => _records.TryGetValue(peer, out Record? record) && record.Strikes >= MaxStrikes;
    public void Strike(int peer) => RecordOf(peer).Strikes++;

    public bool TryParse(int peer, byte[] packet, [NotNullWhen(true)] out Message? message)
    {
        message = null;
        Record record = RecordOf(peer);
        record.Allowance--;
        if (record.Allowance < 0 || packet.Length > Message.MaxClientPacket)
        {
            record.Strikes++;
            return false;
        }
        try
        {
            message = Message.Parse(packet);
            return true;
        }
        catch (InvalidDataException)
        {
            record.Strikes++;
            return false;
        }
    }

    private Record RecordOf(int peer)
    {
        if (!_records.TryGetValue(peer, out Record? record))
        {
            _records[peer] = record = new Record();
        }
        return record;
    }
}
