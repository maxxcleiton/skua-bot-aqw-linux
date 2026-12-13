using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Skua.Core.AppStartup;
using Skua.Core.Models;
using Skua.Core.Scripts;

// Isolate the actual compiler/cache from the user's installed scripts.
string sandbox = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME")
    ?? throw new InvalidOperationException("Run this regression through run.sh.");
if (!Path.GetFileName(sandbox).StartsWith("skua-dependency-test-", StringComparison.Ordinal))
    throw new InvalidOperationException("A disposable test directory is required.");
if (!ClientFileSources.SkuaScriptsDIR.StartsWith(sandbox + Path.DirectorySeparatorChar))
    throw new InvalidOperationException("The test must not use the user's cache.");
Directory.CreateDirectory(ClientFileSources.SkuaScriptsDIR);
Ioc.Default.ConfigureServices(new ServiceCollection().AddCompiler().BuildServiceProvider());
try
{
    string child = Path.Combine(ClientFileSources.SkuaScriptsDIR, "Glacera.cs");
    string root = Path.Combine(ClientFileSources.SkuaScriptsDIR, "Daily.cs");
    File.WriteAllText(child, "public class GlaceraStory { public int Value() => 42; }");
    File.WriteAllText(root, "//cs_include Scripts/Glacera.cs\npublic class Daily { public int Run() => new GlaceraStory().Value(); }");

    object cold = Compile(root);
    Require(Value(cold) == 42, "cold compilation executes");
    object warm = Compile(root);
    string cache = Path.Combine(ClientFileSources.SkuaScriptsDIR, "Cached-Scripts");
    foreach (string dll in Directory.GetFiles(cache, "*-Glacera.dll"))
        File.Delete(dll); // Simulate cache eviction after successful compilation.
    Require(Value(warm) == 42, "warm cached dependency survives disk eviction before first invocation");

    // A new session can use another version without changing a running script.
    File.WriteAllText(child, "public class GlaceraStory { public int Value() => 99; }");
    object newer = Compile(root);
    Require(Value(newer) == 99, "new script resolves its own dependency version");
    Require(Value(warm) == 42, "running script retains its original dependency version");
    Console.WriteLine("PASS: 4 script dependency regression checks.");
}
finally
{
    Directory.Delete(sandbox, recursive: true);
}

static object Compile(string path)
{
    // Compilation does not use any game services for these standalone fixtures.
    var manager = new ScriptManager(null!, null!, null!, null!, null!, null!, null!);
    manager.SetLoadedScript(path);
    return manager.Compile(File.ReadAllText(path)) ?? throw new Exception("Compilation returned null.");
}
static int Value(object script) => (int)script.GetType().GetMethod("Run")!.Invoke(script, null)!;
static void Require(bool condition, string message)
{
    if (!condition) throw new Exception(message);
    Console.WriteLine("PASS: " + message);
}
