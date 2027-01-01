using System.Reflection;
using System.Runtime.Loader;
using Aurora.ModApi;
using Aurora.Runtime;

namespace AuroraModApi.Core;

// Dependency separation only. Community code runs in-process with normal user privileges.
internal sealed class PluginLoader : AssemblyLoadContext
{
    protected override Assembly? Load(AssemblyName name)
    {
        var api=typeof(IMod).Assembly;
        if (name.FullName==api.FullName) return api;
        if (name.Name=="netstandard" || name.Name?.StartsWith("System.",StringComparison.Ordinal)==true) return null;
        throw new FileNotFoundException("Unsupported dependency");
    }

    internal static IMod Create(Package package)
    {
        var loader=new PluginLoader();
        using var stream=new MemoryStream(package.Code,false);
        var assembly=loader.LoadFromStream(stream);
        var type=assembly.ExportedTypes.Single(t=>t.IsClass && !t.IsAbstract && !t.ContainsGenericParameters &&
            t.GetConstructor(Type.EmptyTypes)!=null && typeof(IMod).IsAssignableFrom(t));
        return (IMod)Activator.CreateInstance(type)!;
    }
}
