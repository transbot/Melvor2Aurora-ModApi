namespace Aurora.Runtime;

internal sealed record Registration(string Id,string Version,string Digest,string Source,bool Disabled,
    string[] Owners,Package? Package,string? Problem);

/// <summary>One atomic index contains the exact reviewed bytes, digests and install owners.</summary>
internal sealed class Catalog(string folder,string game,Action? beforeCommit=null)
{
    internal string Path { get; }=System.IO.Path.Combine(folder,"library.json");
    private const int Limit=64*1024*1024;
    private sealed record Item(string Id,string Version,string Digest,string Source,bool Disabled,string[] Owners,byte[] Bytes);
    private sealed record Library(int Version,List<Item> Items);
    private static bool Owner(string? owner) => owner=="manual" ||
        (Format.Id(owner) && owner!.StartsWith("collection.",StringComparison.Ordinal));

    internal string Stamp()
    {
        try { return Format.Hash(Disk.Read(Path,Limit)); }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException) { return ""; }
    }

    internal void InstallReviewed(string owner, string stamp, byte[][] packages)
    {
        Disk.Update(Path,Limit,()=>{
            Format.Need(stamp==Stamp(),"stale");
            return Proposed(owner,packages);
        },beforeCommit);
    }

    internal void RemoveSet(string owner,string stamp)
    {
        Format.Need(Owner(owner) && owner!="manual","owner");
        Disk.Update(Path,Limit,()=>{
            Format.Need(stamp==Stamp(),"stale");
            var db=Load();
            Format.Need(db.Items.Any(x=>x.Owners.Contains(owner)),"stale");
            Drop(db.Items,owner,null,null);
            return db;
        },beforeCommit);
    }

    private Library Load()
    {
        var db=Disk.Load(Path,Limit,()=>new Library(1,[]));
        Format.Need(db.Version==1 && db.Items.Count<=128 && db.Items.All(x=>x!=null && Format.Id(x.Id) &&
            Format.ValidVersion(x.Version) && Format.Url(x.Source) && x.Digest.Length==64 &&
            x.Digest.All(Uri.IsHexDigit) && x.Owners.Length>0 && x.Owners.All(Owner) &&
            x.Owners.Distinct().Count()==x.Owners.Length) &&
            db.Items.Select(x=>x.Id).Distinct().Count()==db.Items.Count,"registry");
        return db;
    }

    private Package Verify(Item item)
    {
        Format.Need(Format.Hash(item.Bytes)==item.Digest,"digest");
        var pkg=Package.Read(item.Bytes,game);
        Format.Need(pkg.Info.Id==item.Id && pkg.Info.Version==item.Version && pkg.Info.Source==item.Source,"identity");
        return pkg;
    }

    private static void Unique(IEnumerable<Package> packages)
    {
        var seen=new List<Manifest>();
        foreach(var pkg in packages)
        {
            Format.Need(!seen.Any(p=>p.Excludes(pkg.Info)),"conflict");
            seen.Add(pkg.Info);
        }
    }

    internal IReadOnlyList<Registration> All()
    {
        var result=new List<Registration>();
        foreach(var item in Load().Items.OrderBy(x=>x.Id,StringComparer.Ordinal))
        {
            Package? pkg=null;
            string? problem=null;
            try { pkg=Verify(item); }
            catch (Exception e) { problem=e is InvalidDataException { Message: "api" or "game" or "digest" } ? e.Message : "package"; }
            result.Add(new(item.Id,item.Version,item.Digest,item.Source,item.Disabled,item.Owners,pkg,problem));
        }
        // Do not pick an arbitrary winner by registration order if a record was edited.
        var active=result.Where(x=>x.Package!=null && !x.Disabled).ToArray();
        foreach(var entry in active)
            if (active.Any(x=>x!=entry && x.Package!.Info.Excludes(entry.Package!.Info)))
                result[result.IndexOf(entry)]=entry with { Package=null, Problem="conflict" };
        return result;
    }

    private static void Drop(List<Item> rows,string owner,string? id,string? expected)
    {
        foreach(var old in rows.ToArray())
        {
            if (id!=null && old.Id!=id || !old.Owners.Contains(owner)) continue;
            Format.Need(expected==null || expected==old.Digest,"stale");
            rows.Remove(old);
            var rest=old.Owners.Where(s=>s!=owner).ToArray();
            if (rest.Length>0) rows.Add(old with { Owners=rest });
        }
    }

    internal void Remove(string owner,string? id=null,string? expected=null)
    {
        Format.Need(Owner(owner) && (id!=null?Format.Id(id):owner!="manual"),"owner");
        Disk.Update(Path,Limit,()=>{
            var db=Load();
            Drop(db.Items,owner,id,expected);
            return db;
        },beforeCommit);
    }

    internal void Disable(string id,bool disabled,string expected)
    {
        Disk.Update(Path,Limit,()=>{
            var db=Load();
            var old=db.Items.Single(x=>x.Id==id);
            Format.Need(old.Digest==expected,"stale");
            if (!disabled) Unique(db.Items.Where(x=>!x.Disabled || x.Id==id).Select(Verify));
            db.Items[db.Items.IndexOf(old)]=old with { Disabled=disabled };
            return db;
        },beforeCommit);
    }

    private Library Proposed(string owner,byte[][] archives)
    {
        Format.Need(Owner(owner) && archives.Length is >0 and <=128 &&
            archives.Sum(x=>(long)x.Length)<=Limit,"batch");
        var planned=archives.Select(bytes=>(pkg:Package.Read(bytes,game),bytes)).ToArray();
        Unique(planned.Select(p=>p.pkg));
        var db=Load();
        var initial=db.Items.ToDictionary(x=>x.Id);
        if (owner!="manual") Drop(db.Items,owner,null,null);
        foreach(var (pkg,bytes) in planned)
        {
            var info=pkg.Info;
            initial.TryGetValue(info.Id,out var old);
            if (old!=null)
            {
                Format.Need(info.Source==old.Source,"source");
                Format.Need(pkg.Digest==old.Digest || Version.Parse(info.Version)>Version.Parse(old.Version),"version");
            }
            var kept=db.Items.SingleOrDefault(i=>i.Id==info.Id);
            var owners=(kept?.Owners??[]).Append(owner).Distinct().Order(StringComparer.Ordinal).ToArray();
            if (kept!=null) db.Items.Remove(kept);
            db.Items.Add(new(info.Id,info.Version,pkg.Digest,info.Source,old?.Disabled??false,owners,bytes));
        }
        Format.Need(db.Items.Count<=128,"size");
        Unique(db.Items.Select(Verify));
        return db;
    }

    internal void Preview(string owner,params byte[][] bytes) => Proposed(owner,bytes);
    internal void Install(string owner,params byte[][] bytes) =>
        Disk.Update(Path,Limit,()=>Proposed(owner,bytes),beforeCommit);
}
