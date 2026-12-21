using System.Runtime.CompilerServices;
using System.Text;

namespace Sandbreaker.Simulation.Core;

/// <summary>
/// One visitor for saving, loading, hashing and dumping state. Every state class has a single
/// <c>Sync</c> method that lists its fields, so the checksum always covers exactly what is saved.
/// </summary>
public abstract class StateSync
{
    /// <summary>Upper bound for any list read from a file or the network.</summary>
    public const int MaxListLength = 1 << 20;

    public virtual bool IsReading => false;

    public abstract void Int(ref int value, [CallerArgumentExpression(nameof(value))] string name = "");
    public abstract void ULong(ref ulong value, [CallerArgumentExpression(nameof(value))] string name = "");
    public abstract void Bytes(ref byte[] value, [CallerArgumentExpression(nameof(value))] string name = "");

    public virtual void Section(string name)
    {
    }

    public virtual void Bool(ref bool value, [CallerArgumentExpression(nameof(value))] string name = "")
    {
        int raw = value ? 1 : 0;
        Int(ref raw, name);
        value = raw != 0;
    }

    public void Enum<T>(ref T value, [CallerArgumentExpression(nameof(value))] string name = "") where T : struct, System.Enum
    {
        int raw = Unsafe.SizeOf<T>() == 1 ? Unsafe.As<T, byte>(ref value) : Unsafe.As<T, int>(ref value);
        Int(ref raw, name);
        if (!IsReading)
        {
            return;
        }
        T parsed = (T)System.Enum.ToObject(typeof(T), raw);
        if (!System.Enum.IsDefined(parsed))
        {
            throw new InvalidDataException($"{raw} is not a valid {typeof(T).Name}.");
        }
        value = parsed;
    }

    public void String(ref string value, [CallerArgumentExpression(nameof(value))] string name = "")
    {
        byte[] raw = IsReading ? [] : Encoding.UTF8.GetBytes(value);
        Bytes(ref raw, name);
        if (IsReading)
        {
            value = Encoding.UTF8.GetString(raw);
        }
    }

    public void IntArray(int[] values, [CallerArgumentExpression(nameof(values))] string name = "")
    {
        int count = values.Length;
        Int(ref count, name);
        if (count != values.Length)
        {
            throw new InvalidDataException($"{name} has {count} entries, expected {values.Length}.");
        }
        for (int i = 0; i < values.Length; i++)
        {
            Int(ref values[i], name);
        }
    }

    public void IntList(List<int> values, [CallerArgumentExpression(nameof(values))] string name = "")
    {
        int count = ListHeader(values.Count, name);
        if (IsReading)
        {
            values.Clear();
            for (int i = 0; i < count; i++)
            {
                int item = 0;
                Int(ref item, name);
                values.Add(item);
            }
            return;
        }
        for (int i = 0; i < count; i++)
        {
            int item = values[i];
            Int(ref item, name);
        }
    }

    public void ObjectList<T>(List<T> values, Func<T> create, Action<T, StateSync> sync,
        [CallerArgumentExpression(nameof(values))] string name = "")
    {
        int count = ListHeader(values.Count, name);
        if (IsReading)
        {
            values.Clear();
        }
        for (int i = 0; i < count; i++)
        {
            Section($"{name}[{i}]");
            if (IsReading)
            {
                T item = create();
                sync(item, this);
                values.Add(item);
            }
            else
            {
                sync(values[i], this);
            }
        }
    }

    private int ListHeader(int count, string name)
    {
        Int(ref count, name);
        if (count < 0 || count > MaxListLength)
        {
            throw new InvalidDataException($"{name} has an invalid length ({count}).");
        }
        return count;
    }
}

/// <summary>Writes little-endian binary data.</summary>
public sealed class StateWriter : StateSync
{
    private readonly MemoryStream _stream = new();
    private readonly BinaryWriter _writer;

    public StateWriter() => _writer = new BinaryWriter(_stream);

    public override void Int(ref int value, string name = "") => _writer.Write(value);
    public override void ULong(ref ulong value, string name = "") => _writer.Write(value);
    public override void Bool(ref bool value, string name = "") => _writer.Write(value);

    public override void Bytes(ref byte[] value, string name = "")
    {
        _writer.Write(value.Length);
        _writer.Write(value);
    }

    public byte[] ToArray()
    {
        _writer.Flush();
        return _stream.ToArray();
    }
}

/// <summary>Reads what <see cref="StateWriter"/> wrote. Throws <see cref="InvalidDataException"/> on bad input.</summary>
public sealed class StateReader(byte[] data) : StateSync
{
    private int _position;

    public override bool IsReading => true;
    public bool AtEnd => _position == data.Length;

    private ReadOnlySpan<byte> Take(int count)
    {
        if (count < 0 || count > data.Length - _position)
        {
            throw new InvalidDataException("Unexpected end of data.");
        }
        var span = data.AsSpan(_position, count);
        _position += count;
        return span;
    }

    public override void Int(ref int value, string name = "") =>
        value = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(Take(4));

    public override void ULong(ref ulong value, string name = "") =>
        value = System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(Take(8));

    public override void Bool(ref bool value, string name = "") => value = Take(1)[0] != 0;

    public override void Bytes(ref byte[] value, string name = "")
    {
        int length = 0;
        Int(ref length);
        value = Take(length).ToArray();
    }
}

/// <summary>64-bit FNV-style hash over all synced values.</summary>
public sealed class StateHasher : StateSync
{
    private const ulong Prime = 1099511628211UL;

    public ulong Hash { get; private set; } = 14695981039346656037UL;

    private void Mix(ulong value)
    {
        ulong h = (Hash ^ value) * Prime;
        Hash = h ^ (h >> 32);
    }

    public override void Int(ref int value, string name = "") => Mix((uint)value);
    public override void ULong(ref ulong value, string name = "") => Mix(value);

    public override void Bytes(ref byte[] value, string name = "")
    {
        Mix((ulong)value.Length);
        foreach (byte b in value)
        {
            Mix(b);
        }
    }
}

/// <summary>Readable dump for desync logs. Two dumps can be compared line by line.</summary>
public sealed class StateDumper : StateSync
{
    private readonly StringBuilder _text = new();

    public override void Section(string name) => _text.Append("## ").Append(name).Append('\n');
    public override void Int(ref int value, string name = "") => _text.Append(name).Append('=').Append(value).Append('\n');
    public override void ULong(ref ulong value, string name = "") => _text.Append(name).Append('=').Append(value).Append('\n');
    public override void Bytes(ref byte[] value, string name = "") =>
        _text.Append(name).Append('=').Append(Convert.ToHexString(value)).Append('\n');

    public override string ToString() => _text.ToString();
}
