using System.Net;
using System.Net.Sockets;
using System.Text;

static async Task Until(Func<bool> condition)
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
    while (!condition()) await Task.Delay(10, timeout.Token);
}
static void Assert(bool value, string message) { if (!value) throw new Exception(message); }
using (var probe = new LeaderSnapshotReader()) Assert(probe.IsStale, "Skua include probing must not create an active connection");
const string first = "towerofdoom|123|Prison|Right|0|0|1|1|0|towerofdoom-1315";
const string newest = "hydrachallenge|456|h25|Left|0|0|1|1|0|hydrachallenge-1315";
using var listener = new TcpListener(IPAddress.Loopback, 0);
listener.Start();
using var client = new TcpClient();
var connection = client.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port);
using var server = await listener.AcceptTcpClientAsync();
await connection;
using var input = new StreamReader(client.GetStream(), Encoding.UTF8);
await server.GetStream().WriteAsync(Encoding.UTF8.GetBytes("WELCOME\n" + first + "\n" + newest + "\n"));
Assert(await input.ReadLineAsync() == "WELCOME", "handshake");
using var reader = new LeaderSnapshotReader(client, input, TimeSpan.FromMilliseconds(200));
string last = "";
await Until(() => { var next = reader.TakeLatest(); if (next != "") last = next; return last == newest; });
Assert(last == newest, "must drain StreamReader's buffered lines even without DataAvailable");
await Until(() => reader.IsStale);
Console.WriteLine("PASS buffered snapshots are consumed; silent connected stream becomes stale");
await server.GetStream().WriteAsync(Encoding.UTF8.GetBytes("invalid line\n"));
await Task.Delay(25);
Assert(reader.IsStale, "invalid data must not refresh heartbeat");
await server.GetStream().WriteAsync(Encoding.UTF8.GetBytes(newest[..20]));
await Task.Delay(25);
Assert(reader.TakeLatest() == "", "partial line must not be published");
await server.GetStream().WriteAsync(Encoding.UTF8.GetBytes(newest[20..] + "\n"));
await Until(() => reader.TakeLatest() == newest);
Assert(!reader.IsStale, "fresh complete snapshot must restore freshness");
Console.WriteLine("PASS invalid and partial lines do not corrupt the latest snapshot");
server.Dispose();
await Until(() => reader.HasEnded);
Assert(reader.IsStale, "EOF must invalidate freshness immediately");
Console.WriteLine("PASS EOF is detected without waiting for socket DataAvailable");
