using Aurora.ModApi;

public sealed class Probe : IMod
{
    private IModContext? context;

    public void Load(IModContext ctx)
    {
        context=ctx;
        ctx.Log(Severity.Info,"start",ctx.Id);
        if (ctx.Id=="example.badstart") throw new InvalidOperationException("startup fixture");
        ctx.OnCharacter(s=>{
            string last=s.Get("bound")??"0";
            s.Set("bound",last=="0"?"1":"2");
            ctx.Log(Severity.Info,"bind",last);
        },()=>ctx.Log(Severity.Info,"leave","-"));
        int frames=0;
        ctx.OnFrame(_=>{
            if (ctx.State!=PlayState.Running || ctx.Bank==null)
                throw new InvalidOperationException("ordinary frame outside active character");
            if (++frames==1) ctx.Log(Severity.Info,"first","-");
            if (ctx.Id=="example.badframe") throw new InvalidOperationException("frame fixture");
        });
        bool notified=false;
        ctx.OnProgress(p=>{
            if (ctx.State!=PlayState.Offline || ctx.Bank!=null) throw new InvalidOperationException("offline snapshot");
            if (notified) return;
            ctx.Log(Severity.Info,"progress",p.Fraction.HasValue?"value":"busy");
            notified=true;
        });
        ctx.Command("probe","title",()=>ctx.Log(Severity.Info,"click","-"),Shortcut.F2);
    }
    public void Dispose() => context?.Log(Severity.Info,"dispose","-");
}
