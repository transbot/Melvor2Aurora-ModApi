using System.Text.Json;
using Aurora.Runtime;

static partial class Spec
{
    static partial void TestCollections()
    {
        Case("collections pin every member, allow selection and preserve independent ownership",()=>Workspace(root=>
        {
            var db=new Catalog(root,GameBuild);
            var inbox=new Inbox(root,db,GameBuild);
            inbox.Prepare();
            string FileFor(string mod)=>Path.Combine(root,"inbox",mod+".auroramod");
            const string a="demo.bankspace",b="example.observer",owner="collection.start";
            var one=Bundle(); var two=Another();
            string listing=Path.Combine(root,"inbox",owner+".auroraset");
            void Set(byte[] mod)=>File.WriteAllText(listing,JsonSerializer.Serialize(new
            {
                id=owner,modules=new[]{new{id=a,sha256=Format.Hash(mod)},new{id=b,sha256=Format.Hash(two)}}
            }));
            Set(one);
            File.WriteAllBytes(FileFor(a),one);
            Reject(()=>inbox.ReviewSet(listing));
            Require(db.All().Count==0);
            File.WriteAllBytes(FileFor(b),two);
            var offer=inbox.ReviewSet(inbox.Sets().Single());
            Require(offer.Owner==owner && offer.Modules.Length==2);
            Reject(()=>inbox.Apply(offer,[]));
            Reject(()=>inbox.Apply(offer,[a,a]));
            Reject(()=>inbox.Apply(offer,["example.other"]));
            File.WriteAllBytes(FileFor(b),one);
            Reject(()=>inbox.Apply(offer,[a,b]));
            Require(db.All().Count==0);
            File.WriteAllBytes(FileFor(b),two);
            db.Install("manual",one);
            Reject(()=>inbox.Apply(offer,[a,b])); // Another installer changed the plan.
            inbox.Apply(inbox.ReviewSet(listing),[a]);
            Require(db.All().Single().Owners.Length==2);
            inbox.Apply(inbox.ReviewSet(listing),[a,b]);
            var before=db.Stamp();
            var upgrade=Bundle(Definition.Replace("1.0.0","1.1.0"));
            var stale=inbox.ReviewSet(listing);
            Set(upgrade);
            File.WriteAllBytes(FileFor(a),upgrade);
            Reject(()=>inbox.Apply(stale,[a,b]));
            Require(db.Stamp()==before);
            inbox.Apply(inbox.ReviewSet(listing),[a,b]);
            Require(db.All().Count==2 && db.All().Single(x=>x.Id==a).Version=="1.1.0");
            Reject(()=>db.RemoveSet(owner,before));
            db.RemoveSet(owner,db.Stamp());
            var left=db.All().Single();
            Require(left.Id==a && left.Version=="1.1.0" && left.Owners.Single()=="manual");
            Reject(()=>db.RemoveSet("manual",db.Stamp()));
        }));
        Case("collections refuse unsafe identity, renamed members and partial updates",()=>Workspace(root=>
        {
            var db=new Catalog(root,GameBuild);
            var inbox=new Inbox(root,db,GameBuild);
            inbox.Prepare();
            var bytes=Bundle();
            var json=JsonSerializer.Serialize(new{id="collection.demo",modules=new[]{new{id="example.fake",sha256=Format.Hash(bytes)}}});
            var file=Path.Combine(root,"inbox","collection.demo.auroraset");
            File.WriteAllBytes(Path.Combine(root,"inbox","example.fake.auroramod"),bytes);
            foreach(var contents in new[]{json,json.Replace("collection.demo","manual"),json.Replace("example.fake","../secret")})
            {
                File.WriteAllText(file,contents);
                Reject(()=>inbox.ReviewSet(file));
            }
            Reject(()=>inbox.ReviewSet(Path.Combine(root,"other.auroraset")));
            Require(!File.Exists(db.Path));
        }));
    }
}
