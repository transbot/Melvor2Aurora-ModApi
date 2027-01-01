using Godot;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

namespace AuroraModApi.Core;

/// <summary>Uses the unmodified registry entry point. Never look for DLLs on the search path.</summary>
public static class Entry
{
    private static int started;

    public static void OnStandaloneLoad()
    {
        if (Interlocked.Exchange(ref started,1)!=0) return;
        var assembly=typeof(Entry).Assembly;
        var context=AssemblyLoadContext.GetLoadContext(assembly)!;
        var boot=context.Assemblies.Single(a=>a.GetName().Name=="Aurora.Bootstrapper");
        var data=Path.GetDirectoryName(boot.Location) ?? throw new DirectoryNotFoundException();
        string root=Directory.GetParent(data)!.FullName;
        if (context.Assemblies.Any(a=>a.GetName().Name=="Aurora.ModApi"))
            throw new InvalidOperationException("Duplicate API");
        using var stream=assembly.GetManifestResourceStream("Aurora.Api")!;
        var api=context.LoadFromStream(stream);
        if (api.GetName().Name!="Aurora.ModApi" || api.GetName().Version!=new Version(1,0,0,0))
            throw new InvalidDataException("API mismatch");
        Attach(Path.Combine(root,"mods","AuroraModApi"));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Attach(string folder) => Callable.From(()=>GameHost.Start(folder)).CallDeferred();
}
