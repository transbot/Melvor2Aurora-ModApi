using Aurora.Runtime;

static partial class Spec
{
    static byte[] Another(string capability="example.observer-ui",string[]? conflicts=null)
    {
        string json=Definition.Replace("demo.bankspace","example.observer")
            .Replace("demo.bankmeter",capability).Replace("[\"bank.read\"]","[\"bank.read\",\"storage\",\"offline.read\"]")
            .Replace("\"conflicts\": []","\"conflicts\": "+System.Text.Json.JsonSerializer.Serialize(conflicts??[]));
        return Bundle(json,File.ReadAllBytes("fixtures/bin/Release/net10.0/example.observer.dll"));
    }

    static void Workspace(Action<string> body)
    {
        var dir=Directory.CreateTempSubdirectory("aurora-api-");
        try { body(dir.FullName); }
        finally { dir.Delete(true); }
    }

    static partial void TestCollections();

    static partial void TestCatalog()
    {
        TestCollections();
        Case("single and bundled installs share one handler in both orders", () =>
        {
            foreach(bool singleFirst in new[]{true,false}) Workspace(root=>
            {
                var db=new Catalog(root,GameBuild);
                var mod=Bundle();
                if (singleFirst) db.Install("manual",mod);
                db.Install("collection.starter",mod,Another());
                db.Install("manual",mod);
                Require(db.All().Count==2 && db.All().Single(x=>x.Id=="demo.bankspace").Owners.Length==2);
                db.Remove("collection.starter");
                Require(db.All().Single().Id=="demo.bankspace");
                db.Install("collection.starter",mod);
                db.Remove("manual","demo.bankspace");
                Require(db.All().Single().Owners.Single()=="collection.starter");
                db.Remove("collection.starter");
                Require(db.All().Count==0);
            });
        });
        Case("conflict and duplicate package checks precede activation", () => Workspace(root=>
        {
            var db=new Catalog(root,GameBuild);
            Reject(()=>db.Install("manual",Bundle(),Bundle()));
            Reject(()=>db.Install("manual",Bundle(),Another("demo.bankmeter")));
            Reject(()=>db.Install("manual",Another(conflicts:["demo.bankspace"]),Bundle()));
            Reject(()=>db.Install("manual",Bundle(),Another(conflicts:["demo.bankmeter"])));
            Reject(()=>db.Install("../owner",Bundle()));
            Require(db.All().Count==0);
        }));
        Case("pin source, version and previous bytes during replacement", () => Workspace(root=>
        {
            var db=new Catalog(root,GameBuild);
            var v1=Bundle();
            var v2=Bundle(Definition.Replace("1.0.0","1.0.1"));
            db.Install("manual",v1);
            Reject(()=>db.Install("manual",Bundle(Definition.Replace("example.org","other.example").Replace("1.0.0","1.2.0"))));
            Reject(()=>db.Install("manual",Bundle(text:Names.Replace("Bank space","Other"))));
            db.Install("manual",v2);
            Reject(()=>db.Install("manual",v1));
            Reject(()=>db.Remove("manual","demo.bankspace",Read(v1).Digest));
            Require(db.All().Single().Version=="1.0.1");
            db.Disable("demo.bankspace",true,Read(v2).Digest);
            Require(new Catalog(root,GameBuild).All().Single().Disabled);
        }));
        Case("bad write and malformed registry never overwrite a valid package", () => Workspace(root=>
        {
            var db=new Catalog(root,GameBuild);
            db.Install("manual",Bundle());
            var before=File.ReadAllBytes(db.Path);
            var failing=new Catalog(root,GameBuild,()=>throw new IOException("disk full"));
            Reject(()=>failing.Install("collection.starter",Bundle(),Another()));
            Require(File.ReadAllBytes(db.Path).SequenceEqual(before));
            File.WriteAllText(db.Path,"{\"version\":999,\"items\":[]}");
            Reject(()=>db.Install("manual",Another()));
            Require(File.ReadAllText(db.Path).Contains("999"));
        }));
        Case("one changed payload is skipped without loading it", () => Workspace(root=>
        {
            var db=new Catalog(root,GameBuild);
            db.Install("manual",Bundle(),Another());
            string hash=Read(Bundle()).Digest;
            File.WriteAllText(db.Path,File.ReadAllText(db.Path).Replace(hash,new string('0',64)));
            Require(db.All().Count(x=>x.Package==null)==1);
            Require(db.All().Single(x=>x.Package!=null).Id=="example.observer");
        }));
        Case("inbox requires explicit consent tied to the bytes and path",()=>Workspace(root=>
        {
            var shop=new Catalog(root,GameBuild);
            var inbox=new Inbox(root,shop,GameBuild);
            inbox.Prepare();
            var file=Path.Combine(root,"inbox","meter.auroramod");
            File.WriteAllBytes(file,Bundle());
            File.WriteAllBytes(Path.Combine(root,"inbox","ignore.dll"),Sample);
            Require(inbox.Files().Single()==file);
            var item=inbox.Preview(file);
            Require(shop.All().Count==0 && !File.Exists(shop.Path));
            File.WriteAllBytes(file,Another());
            Reject(()=>inbox.Confirm(item));
            Require(!File.Exists(shop.Path));
            var elsewhere=Path.Combine(root,"outside.auroramod");
            File.WriteAllBytes(elsewhere,Bundle());
            Reject(()=>inbox.Preview(elsewhere));
            File.WriteAllBytes(file,Bundle());
            inbox.Confirm(item);
            Require(shop.All().Single().Digest==item.Module.Digest);
        }));
        Case("single-writer settings are bounded, atomic and scoped", () => Workspace(root=>
        {
            var f=Path.Combine(root,"state.json");
            var storage=new Values(f);
            storage.Set("mode","before");
            Reject(()=>storage.Set("../bad","x"));
            Reject(()=>storage.Set("mode",new string('x',17000)));
            Require(new Values(f).Get("mode")=="before");
            storage.Set("mode",null);
            Require(storage.Get("mode")==null);
            File.WriteAllText(f,"{broken");
            Reject(()=>new Values(f).Set("mode","new"));
            Require(File.ReadAllText(f)=="{broken");
        }));
    }
}
