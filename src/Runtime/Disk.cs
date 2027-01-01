using System.Text.Json;
using Aurora.ModApi;

namespace Aurora.Runtime;

internal static class Disk
{
    internal static void Ordinary(string file)
    {
        string? cursor=Path.GetFullPath(file);
        while (cursor!=null)
        {
            try
            {
                Format.Need(!File.GetAttributes(cursor).HasFlag(FileAttributes.ReparsePoint),"link");
            }
            catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { }
            cursor=Path.GetDirectoryName(cursor);
        }
    }

    internal static byte[] Read(string file,int limit)
    {
        Ordinary(file);
        using var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read);
        Format.Need(stream.Length>0 && stream.Length<=limit,"size");
        var bytes=new byte[stream.Length];
        stream.ReadExactly(bytes);
        return bytes;
    }

    internal static T Load<T>(string file,int limit,Func<T> empty) where T:class
    {
        try { return Format.Decode<T>(Read(file,limit)); }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { return empty(); }
    }

    internal static void Update<T>(string file,int limit,Func<T> next,Action? beforeCommit=null)
    {
        Ordinary(file);
        var parent=Path.GetDirectoryName(file)!;
        Directory.CreateDirectory(parent);
        Ordinary(file+".lock");
        using var lease=new FileStream(file+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        var bytes=JsonSerializer.SerializeToUtf8Bytes(next(),Format.Json);
        Format.Need(bytes.Length<=limit,"size");
        var temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        bool created=false;
        try
        {
            using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                created=true;
                output.Write(bytes);
                output.Flush(true);
            }
            beforeCommit?.Invoke();
            Ordinary(file);
            File.Move(temp,file,true);
            created=false;
        }
        finally { if (created) File.Delete(temp); }
    }
}

internal sealed class Values(string file) : IStorage
{
    private const int Limit=262144;
    private sealed record Data(int Version,Dictionary<string,string> Values);
    private Data Read()
    {
        var data=Disk.Load(file,Limit,()=>new Data(1,new()));
        Format.Need(data.Version==1 && data.Values.All(p=>Format.Key(p.Key) && p.Value is {Length:<=16384}),"state");
        return data;
    }

    public string? Get(string key)
    {
        Format.Need(Format.Key(key),"key");
        return Read().Values.GetValueOrDefault(key);
    }

    public void Set(string key,string? value)
    {
        Format.Need(Format.Key(key) && value is null or {Length:<=16384},"value");
        Disk.Update(file,Limit,()=>{
            var data=Read();
            if (value==null) data.Values.Remove(key);
            else data.Values[key]=value;
            return data;
        });
    }
}
