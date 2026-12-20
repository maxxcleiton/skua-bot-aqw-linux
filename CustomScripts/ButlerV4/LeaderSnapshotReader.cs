using System;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

// Read complete lines independently of NetworkStream.DataAvailable: StreamReader
// may already hold buffered snapshots when the underlying socket has no bytes.
public sealed class LeaderSnapshotReader : IDisposable
{
    private readonly TcpClient client;
    private readonly StreamReader reader;
    private readonly CancellationTokenSource cancellation = new();
    private readonly object gate = new();
    private readonly TimeSpan staleAfter;
    private string latest = "";
    private DateTime receivedAt = DateTime.UtcNow;
    private volatile bool ended;
    // Skua probes included script classes with Activator.CreateInstance.
    // That inspection must be side-effect free and must not open a connection.
    public LeaderSnapshotReader() { ended = true; }
    public LeaderSnapshotReader(TcpClient client, StreamReader reader, TimeSpan staleAfter)
    {
        this.client = client;
        this.reader = reader;
        this.staleAfter = staleAfter;
        _ = Task.Run(ReadLoop);
    }
    public bool HasEnded => ended;
    public bool IsStale { get { lock (gate) return ended || DateTime.UtcNow - receivedAt > staleAfter; } }
    public string TakeLatest()
    {
        lock (gate) { string value = latest; latest = ""; return value; }
    }
    private async Task ReadLoop()
    {
        try
        {
            while (!cancellation.IsCancellationRequested)
            {
                string line = await reader.ReadLineAsync(cancellation.Token);
                if (line == null) break;
                if (line.Split('|').Length < 9) continue;
                lock (gate) { latest = line; receivedAt = DateTime.UtcNow; }
            }
        }
        catch (Exception) { } // EOF, cancellation or socket failure is exposed through IsStale.
        finally { ended = true; }
    }
    public void Dispose()
    {
        ended = true;
        cancellation.Cancel();
        client?.Dispose();
        reader?.Dispose();
    }
}
