using Aurora.ModApi;
using Aurora.Runtime;

static partial class Spec
{
    private sealed class Fake(Action<IModContext> loader,Action? dispose=null) : IMod
    {
        public void Load(IModContext context) => loader(context);
        public void Dispose() => dispose?.Invoke();
    }

    private static void Live(string folder,Action<Kernel,Registration,Registration> action)
    {
        var db=new Catalog(folder,GameBuild);
        db.Install("manual",Bundle(),Another());
        using var host=new Kernel(folder,(level,module,code,detail)=>{});
        var mods=db.All();
        action(host,mods[0],mods[1]);
    }

    private static void TestHost(string name,Action<Kernel,Registration,Registration> test) =>
        Case(name,()=>Workspace(d=>Live(d,test)));

    private static readonly Guid First=Guid.NewGuid(),Second=Guid.NewGuid();
    private static readonly object Player=new(), Other=new();

    private static void Play(Kernel k,PlayState state=PlayState.Running,bool second=false) =>
        k.Tick(second ? Other : Player,second ? Second : First,state,new BankSlots(7,100),"en_GB",0.016,0.5);

    static partial void TestRuntime()
    {
        TestHost("delay binding until a save has an identity", (host,unused,b)=>
        {
            int binds=0,frames=0,exits=0;
            host.Load(b,()=>new Fake(c=>{
                c.OnCharacter(s=>{ binds++; s.Set("count","1"); },()=>exits++);
                c.OnFrame(_=>frames++);
            }));
            host.Tick(Player,Guid.Empty,PlayState.Running,null,"zh_CN",0.01,null);
            Require(binds==0 && frames==0 && host.Problem(b.Id)==null && host.Bank==null);
            Play(host);
            host.Tick(Player,Guid.Empty,PlayState.Running,null,"en_GB",0.01,null);
            Require(binds==1 && exits==1 && frames==1 && host.Problem(b.Id)==null);
            Play(host,second:true);
            Require(binds==2 && frames==2);
        });
        TestHost("a throwing panel cannot replace a healthy panel", (host,a,b)=>
        {
            host.Load(a,()=>new Fake(c=>c.Panel("one","title",()=>throw new Exception())));
            host.Load(b,()=>new Fake(c=>c.Panel("two","title",()=>"OK")));
            Play(host);
            Require(host.Render(host.Entries[0])==null && host.Render(host.Entries.Single())=="OK");
        });
        TestHost("bind once, frame gating, close and dispose", (host,unused,b)=>
        {
            var events=new List<string>();
            int loaded=0;
            host.Load(b,()=>new Fake(c=>{
                ++loaded;
                c.OnCharacter(s=>events.Add("bind"),()=>events.Add("leave"));
                c.OnFrame(dt=>{ Require(dt>0 && c.Bank!.Value.Used==7); events.Add("frame"); });
                c.OnProgress(p=>{ Require(c.Bank==null && p.Fraction==0.5); events.Add("progress"); });
            },()=>events.Add("dispose")));
            host.Load(b,()=>throw new Exception());
            Play(host,PlayState.Offline);
            Play(host);
            Play(host,PlayState.Paused);
            Play(host);
            Play(host,PlayState.Offline);
            Play(host,second:true);
            host.Dispose();
            host.Dispose();
            Require(loaded==1 && string.Join(",",events)=="progress,bind,frame,frame,progress,leave,bind,frame,leave,dispose");
        });
        TestHost("save changes revoke stale storage and pending work", (host,unused,b)=>
        {
            IStorage? current=null;
            IModContext? ctx=null;
            host.Load(b,()=>new Fake(c=>{ctx=c;c.OnCharacter(s=>current=s,()=>{});}));
            Play(host);
            var old=current!;
            old.Set("color","green");
            ctx!.Settings.Set("mode","small");
            int count=0;
            var handle=ctx.Post(()=>count++);
            handle.Dispose();
            Task.Run(()=>ctx.Post(()=>count++)).GetAwaiter().GetResult();
            Play(host);
            Require(count==1);
            ctx.Post(()=>count++);
            Play(host,second:true);
            Require(count==1 && current!.Get("color")==null && ctx.Settings.Get("mode")=="small");
            Reject(()=>old.Set("color","red"));
            Play(host);
            Require(current!.Get("color")=="green");
            Play(host,PlayState.Offline);
            Reject(()=>current!.Set("color","red"));
            Reject(()=>ctx.Settings.Set("mode","bad"));
            Play(host);
            Require(ctx.Settings.Get("mode")=="small");
        });
        TestHost("dispose subscriptions, bounded post cycle, worker guard", (host,unused,b)=>
        {
            int frames=0,posts=0;
            IModContext? ctx=null;
            IDisposable? ticket=null;
            host.Load(b,()=>new Fake(c=>{
                ctx=c;
                ticket=c.OnFrame(_=>frames++);
            }));
            Play(host);
            ticket!.Dispose();
            ticket.Dispose();
            Task.Run(()=>Reject(()=>ctx!.Settings.Set("thread","bad"))).GetAwaiter().GetResult();
            ctx!.Post(()=>{posts++;ctx.Post(()=>posts++);});
            Play(host);
            Require(frames==1 && posts==1);
            Play(host);
            Require(posts==2);
            host.Stop(b.Id);
            Reject(()=>ctx.Post(()=>{}));
        });
        TestHost("permissions fail closed", (host,a,unused)=>
        {
            IModContext? ctx=null;
            host.Load(a,()=>new Fake(c=>ctx=c));
            Play(host);
            Reject(()=>ctx!.Settings.Get("unavailable"));
            Reject(()=>ctx!.OnProgress(p=>{}));
            Reject(()=>ctx!.Panel("../name","title",()=>"test"));
            Reject(()=>ctx!.Panel("name","title",()=>"test",(Shortcut)66));
        });
        TestHost("start and dispose failures do not remove good modules", (host,a,b)=>
        {
            int n=0;
            host.Load(a,()=>new Fake(c=>{c.Panel("ghost","title",()=>"");throw new Exception();},()=>throw new Exception()));
            host.Load(b,()=>new Fake(c=>c.OnFrame(_=>n++)));
            Play(host);
            Require(n==1 && host.Problem(a.Id)=="start" && host.Entries.Count==0);
        });
        TestHost("throwing frame only disables its owner", (host,a,b)=>
        {
            int n=0;
            host.Load(a,()=>new Fake(c=>{c.Panel("broken","title",()=>"");c.OnFrame(_=>throw new Exception());}));
            host.Load(b,()=>new Fake(c=>c.OnFrame(_=>n++)));
            Play(host);
            Play(host);
            Require(n==2 && host.Problem(a.Id)=="callback" && host.Entries.Count==0);
        });
        Case("key conflicts, persistence and stale activation",()=>Workspace(root=>
        {
            void Register(Kernel k,Registration a,Registration b)
            {
                k.Load(a,()=>new Fake(c=>c.Panel("view","title",()=>"capacity",Shortcut.F2)));
                k.Load(b,()=>new Fake(c=>c.Command("action","title",()=>{},Shortcut.F2)));
                Play(k);
            }
            Live(root,(k,a,b)=>{
                Register(k,a,b);
                var first=k.Entries[0]; var second=k.Entries[1];
                Require(first.Key==Shortcut.F2 && second.Key==Shortcut.None && second.Collision);
                Reject(()=>k.Rebind(second,Shortcut.F2));
                k.Rebind(first,Shortcut.None);
                k.Rebind(second,Shortcut.F3);
                Require(k.Render(first)=="capacity");
                k.Stop(a.Id);
                Reject(()=>k.Render(first));
            });
            Live(root,(k,a,b)=>{
                Register(k,a,b);
                Require(k.Entries[0].Key==Shortcut.None && k.Entries[1].Key==Shortcut.F3);
                Play(k,PlayState.Paused);
                Reject(()=>k.Execute(k.Entries[1]));
            });
        }));
    }
}
