using System.IO.Compression;
using System.Text;
using Aurora.Runtime;

static partial class Spec
{
    const string GameBuild = "0.11.9-alpha.7";
    static byte[] Sample => File.ReadAllBytes("sample/bin/Release/net10.0/demo.bankspace.dll");
    static string Names => File.ReadAllText("sample/words.tsv");
    static string Definition => File.ReadAllText("sample/manifest.json");
    static byte[] Bundle(string? json=null, byte[]? dll=null, string? text=null, string? extra=null)
    {
        using var buffer=new MemoryStream();
        using(var zip=new ZipArchive(buffer,ZipArchiveMode.Create,true))
        {
            void Entry(string name, byte[] bytes)
            {
                var e=zip.CreateEntry(name);
                e.LastWriteTime=new DateTimeOffset(2000,1,1,0,0,0,TimeSpan.Zero);
                using var data=e.Open();
                data.Write(bytes);
            }
            Entry("manifest.json",Encoding.UTF8.GetBytes(json??Definition));
            Entry("plugin.dll",dll??Sample);
            Entry("words.tsv",Encoding.UTF8.GetBytes(text??Names));
            if (extra!=null) Entry(extra,[]);
        }
        return buffer.ToArray();
    }
    static Package Read(byte[] bytes) => Package.Read(bytes,GameBuild);

    static partial void Run()
    {
        Case("reject an assembly without a public plug-in entry before installation",()=>
        {
            var sample=Sample;
            int index=sample.AsSpan().IndexOf("IMod\0"u8);
            Require(index>0);
            sample[index+1]=(byte)'N';
            Reject(()=>Read(Bundle(dll:sample)));
        });
        Case("no control characters or directional overrides in labels",()=>
        {
            Reject(()=>Read(Bundle(text:Names.Replace("Bank space","Bank \u202espace"))));
            Reject(()=>Read(Bundle(text:Names.Replace("Bank space","Bank \u2028space"))));
        });
        Case("metadata vetting does not load code", () =>
        {
            var package=Read(Bundle());
            Require(package.Info.Id=="demo.bankspace" && package.Digest.Length==64 &&
                package.Words.Get("zh_CN","title")=="仓库空间" && package.Words.Get("xx","title")=="Bank space");
            Require(package.Words.Get("ko_KR","usage","7","20","13").Contains("20칸"));
            Require(!AppDomain.CurrentDomain.GetAssemblies().Any(a=>a.GetName().Name==package.Info.Id));
        });
        Case("identity, source, schema and API compatibility", () =>
        {
            foreach (var id in new[]{"Bank","demo/evil","demo.","a.b.c","aurora.offline","con.mod","/a/../b","demo.bankspace "})
                Reject(()=>Read(Bundle(Definition.Replace("demo.bankspace",id))));
            foreach (var x in new[]{("1.0.0","v1.2"),("https://",Uri.UriSchemeFile+Uri.SchemeDelimiter),("example.org","name:pass@example.org"),
                        ("\"1.0\"","\"2.0\""),("\"1.0\"","\"1.1\""),("bank.read","write.game"),
                        ("bank.read","bank.read\", \"bank.read"),("demo.bankmeter","aurora.offline"),("0.11.9","0.12.0"),
                        ("\"id\":","\"id\":\"x.a\",\"id\":"),("\"source\":","\"other\":1,\"source\":")})
                Reject(()=>Read(Bundle(Definition.Replace(x.Item1,x.Item2))));
        });
        Case("archive paths, assembly, size, localizations", () =>
        {
            foreach(var extra in new[]{"../escape","plugin.dll","PLUGIN.DLL","helper.exe","/a","game.pck"})
                Reject(()=>Read(Bundle(extra:extra)));
            Reject(()=>Read(Bundle(dll:File.ReadAllBytes(typeof(Spec).Assembly.Location))));
            Reject(()=>Read(Bundle(dll:[1,2,3])));
            Reject(()=>Read(Bundle(text:Names.Replace("已用 {0}","已用 {9}"))));
            Reject(()=>Read(Bundle(text:Names.Replace("en_GB","zh_CN"))));
            Reject(()=>Read(Bundle(text:Names.Replace("Bank space",""))));
            Reject(()=>Read(Bundle(text:Names.Replace("Bank space",new string('x',300000)))));
            Reject(()=>Read(Bundle(Definition.Replace("bank.read","bank.read\\n"))));
        });
        TestCatalog();
        TestRuntime();
    }
    static partial void TestCatalog();
    static partial void TestRuntime();
}
