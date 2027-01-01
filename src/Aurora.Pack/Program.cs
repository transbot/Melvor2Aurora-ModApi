using Aurora.Runtime;
using System.IO.Compression;

try
{
    if (args is not [_,_,_,_,_])
        throw new ArgumentException("Aurora.Pack <version-of-game> <manifest.json> <assembly.dll> <words.tsv> <output.auroramod>");
    var target=Path.GetFullPath(args[4]);
    if (Path.GetExtension(target)!=".auroramod") throw new InvalidDataException("extension");
    using var data=new MemoryStream();
    using (var zip=new ZipArchive(data,ZipArchiveMode.Create,true))
    {
        void Entry(string name,string path)
        {
            var content=Disk.Read(path,Package.Limit);
            var part=zip.CreateEntry(name);
            part.LastWriteTime=new DateTimeOffset(2000,1,1,0,0,0,TimeSpan.Zero);
            using var stream=part.Open();
            stream.Write(content);
        }
        Entry("manifest.json",args[1]);
        Entry("plugin.dll",args[2]);
        Entry("words.tsv",args[3]);
    }
    var bytes=data.ToArray();
    var pkg=Package.Read(bytes,args[0]);
    Disk.Ordinary(target);
    if (File.Exists(target))
    {
        if (!Disk.Read(target,Package.Limit).SequenceEqual(bytes))
            throw new IOException("Use a fresh output file for changed content.");
    }
    else
    {
        using var stream=new FileStream(target,FileMode.CreateNew,FileAccess.Write,FileShare.None);
        stream.Write(bytes);
        stream.Flush(true);
    }
    Console.WriteLine($"{pkg.Info.Id} {pkg.Info.Version} SHA-256 {pkg.Digest}");
    return 0;
}
catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
