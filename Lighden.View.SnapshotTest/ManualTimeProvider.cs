using System.Diagnostics;

namespace Lighden.View.SnapshotTest;

/// <summary>テストから進める時刻源。タイムスタンプは <see cref="Stopwatch"/> 互換の単位で返します。</summary>
public sealed class ManualTimeProvider(long initialTimestamp = 0) : TimeProvider
{
    private long _timestamp = initialTimestamp;

    public override long TimestampFrequency => Stopwatch.Frequency;

    public override long GetTimestamp() => _timestamp;

    public void Advance(TimeSpan duration)
    {
        _timestamp += (long)(duration.TotalSeconds * Stopwatch.Frequency);
    }
}
