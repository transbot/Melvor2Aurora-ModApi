namespace Aurora.Runtime;

internal sealed record Offer(string File,Package Module,string Stamp);
internal sealed record SetOffer(string File,string Owner,string Digest,Package[] Modules,string Stamp);

internal sealed class Inbox(string folder,Catalog catalog,string game)
{
    private readonly string inbox=Path.GetFullPath(Path.Combine(folder,"inbox"));
    internal void Prepare()
    {
        Disk.Ordinary(inbox);
        Directory.CreateDirectory(inbox);
    }
    internal IEnumerable<string> Files()
    {
        Disk.Ordinary(inbox);
        if (!Directory.Exists(inbox)) return [];
        return Directory.EnumerateFiles(inbox,"*.auroramod",SearchOption.TopDirectoryOnly)
            .Order(StringComparer.Ordinal).ToArray();
    }
    private sealed record Member(string Id,string Sha256);
    private sealed record Descriptor(string Id,Member[] Modules);

    internal IEnumerable<string> Sets()
    {
        Disk.Ordinary(inbox);
        if (!Directory.Exists(inbox)) return [];
        return Directory.EnumerateFiles(inbox,"*.auroraset",SearchOption.TopDirectoryOnly)
            .Order(StringComparer.Ordinal).ToArray();
    }

    private (SetOffer Offer,byte[][] Bytes) ReadSet(string file)
    {
        string path=Path.GetFullPath(file);
        Format.Need(Path.GetDirectoryName(path)==inbox && Path.GetExtension(path)==".auroraset" &&
            !Path.GetFileName(path).Contains(':'),"path");
        byte[] data=Disk.Read(path,16384);
        var info=Format.Decode<Descriptor>(data);
        Format.Need(Format.Id(info.Id) && info.Id.StartsWith("collection.",StringComparison.Ordinal) &&
            Path.GetFileNameWithoutExtension(path)==info.Id && info.Modules.Length is >0 and <=32 &&
            info.Modules.All(m=>m!=null && Format.Id(m.Id) && m.Sha256 is {Length:64}) &&
            info.Modules.Select(m=>m.Id).Distinct().Count()==info.Modules.Length,"collection");
        var all=new List<byte[]>();
        var modules=new List<Package>();
        long size=0;
        foreach(var item in info.Modules)
        {
            var bytes=Content(Path.Combine(inbox,item.Id+".auroramod"));
            size+=bytes.Length;
            Format.Need(size<=32*1024*1024,"size");
            Format.Need(Format.Hash(bytes).Equals(item.Sha256,StringComparison.OrdinalIgnoreCase),"digest");
            var module=Package.Read(bytes,game);
            Format.Need(module.Info.Id==item.Id,"identity");
            all.Add(bytes);
            modules.Add(module);
        }
        return (new SetOffer(path,info.Id,Format.Hash(data),modules.ToArray(),catalog.Stamp()),all.ToArray());
    }

    internal SetOffer ReviewSet(string file) => ReadSet(file).Offer;

    internal void Apply(SetOffer review,string[] selected)
    {
        var (current,bytes)=ReadSet(review.File);
        Format.Need(current.Digest==review.Digest && current.Owner==review.Owner,"stale");
        var selection=bytes.Where((_,i)=>selected.Contains(current.Modules[i].Info.Id)).ToArray();
        Format.Need(selection.Length>0 && selection.Length==selected.Length,"selection");
        catalog.InstallReviewed(review.Owner,review.Stamp,selection);
    }

    private byte[] Content(string file)
    {
        string target=Path.GetFullPath(file);
        Format.Need(Path.GetDirectoryName(target)==inbox &&
            Path.GetExtension(target).Equals(".auroramod",StringComparison.OrdinalIgnoreCase) &&
            !Path.GetFileName(target).Contains(':'),"path");
        return Disk.Read(target,Package.Limit);
    }
    internal Offer Preview(string file)
    {
        byte[] bytes=Content(file);
        catalog.Preview("manual",bytes);
        return new(file,Package.Read(bytes,game),catalog.Stamp());
    }
    internal void Confirm(Offer offer)
    {
        var bytes=Content(offer.File);
        Format.Need(Format.Hash(bytes)==offer.Module.Digest,"stale");
        catalog.InstallReviewed("manual",offer.Stamp,[bytes]);
    }
}
