using Aurora.ModApi;

namespace Aurora.Runtime;

internal sealed class MenuItem(Module owner,string id,string title,Shortcut requested,
    Func<string>? panel,Action? command)
{
    internal Module Owner {get;}=owner;
    internal string Id {get;}=id;
    internal string Title {get;}=title;
    internal Shortcut Requested {get;}=requested;
    internal Func<string>? Content {get;}=panel;
    internal Action? Action {get;}=command;
    internal string FullId => Owner.Id+"/"+Id;
    internal Shortcut Key {get;set;}
    internal bool Collision {get;set;}
}

internal sealed class Kernel : IDisposable
{
    private sealed record KeyMap(int Version,Dictionary<string,Shortcut> Keys);
    private readonly int thread=Environment.CurrentManagedThreadId;
    private readonly Action<Severity,string,string,string> log;
    private readonly Dictionary<string,string?> status=new(StringComparer.Ordinal);
    private readonly List<Module> live=[];
    private readonly List<MenuItem> entries=[];
    private readonly string config;
    private KeyMap bindings;
    private object? instance;
    private Guid slot;
    private bool disposed;

    internal string Data {get;}
    internal int Revision {get;private set;}
    internal IReadOnlyList<MenuItem> Entries=>entries;
    internal string? Problem(string id)=>status.GetValueOrDefault(id);
    internal PlayState Phase {get;private set;}=PlayState.Menu;
    internal string Locale {get;private set;}="en_GB";
    internal BankSlots? Bank {get;private set;}
    internal long Generation {get;private set;}
    internal bool BadKeys {get;private set;}

    internal Kernel(string directory,Action<Severity,string,string,string> logger)
    {
        Data=directory;
        log=logger;
        config=Path.Combine(directory,"keys.json");
        try { bindings=ReadKeys(); }
        catch (Exception ex)
        {
            bindings=new(1,new());
            BadKeys=true;
            Log(Severity.Warning,"aurora","keys",ex.GetType().Name);
        }
    }

    private KeyMap ReadKeys()
    {
        var result=Disk.Load(config,65536,()=>new KeyMap(1,new()));
        foreach(var pair in result.Keys)
        {
            var pieces=pair.Key.Split('/');
            Format.Need(pieces.Length==2 && Format.Id(pieces[0]) && Format.Key(pieces[1]) && Enum.IsDefined(pair.Value),"key");
        }
        Format.Need(result.Version==1,"keys");
        return result;
    }

    internal void MainThread()
    {
        if (Environment.CurrentManagedThreadId!=thread) throw new InvalidOperationException("thread");
    }

    internal void Log(Severity level,string id,string code,string detail)
    {
        MainThread();
        try { log(level,id,code,detail); }
        catch { /* Diagnostic sinks cannot stop dispatch. */ }
    }

    internal void Load(Registration record,Func<IMod> factory)
    {
        MainThread();
        ObjectDisposedException.ThrowIf(disposed,this);
        if (record.Package==null || record.Disabled || !status.TryAdd(record.Id,null)) return;
        var module=new Module(this,record.Package);
        live.Add(module);
        try { module.Start(factory()); }
        catch (Exception ex) { Fail(module,"start",ex); }
    }

    internal void CheckActive(MenuItem entry)
    {
        MainThread();
        if (!entries.Contains(entry) || Phase!=PlayState.Running || !entry.Owner.Bound)
            throw new InvalidOperationException("stale");
    }
    internal void Execute(MenuItem entry)
    {
        CheckActive(entry);
        var run=entry.Action ?? throw new InvalidOperationException("panel");
        try { run(); }
        catch (Exception ex) { Fail(entry.Owner,"callback",ex); }
    }
    internal string? Render(MenuItem entry)
    {
        CheckActive(entry);
        var render=entry.Content ?? throw new InvalidOperationException("action");
        try
        {
            var text=render();
            Format.Need(text is { Length:<=8192 },"content");
            return text;
        }
        catch (Exception ex) { Fail(entry.Owner,"callback",ex); return null; }
    }

    private void AssignKeys()
    {
        var taken=new HashSet<Shortcut>();
        // Explicit player choices take priority over defaults.
        foreach(var item in entries.OrderByDescending(i=>bindings.Keys.ContainsKey(i.FullId)))
        {
            var key=bindings.Keys.GetValueOrDefault(item.FullId,item.Requested);
            item.Collision=key!=Shortcut.None && !taken.Add(key);
            item.Key=item.Collision ? Shortcut.None : key;
        }
        Revision++;
    }

    internal void Rebind(MenuItem item,Shortcut key)
    {
        CheckActive(item);
        Format.Need(Enum.IsDefined(key) && (key==Shortcut.None || entries.All(x=>x==item || x.Key!=key)),"hotkey");
        KeyMap? updated=null;
        Disk.Update(config,65536,()=>{
            updated=ReadKeys();
            updated.Keys[item.FullId]=key;
            return updated;
        });
        bindings=updated!;
        BadKeys=false;
        AssignKeys();
    }

    internal IDisposable Register(MenuItem item)
    {
        Format.Need(Format.Key(item.Id) && Enum.IsDefined(item.Requested) &&
            !entries.Any(x=>x.FullId==item.FullId) && entries.Count(x=>x.Owner==item.Owner)<32,"entry");
        _=item.Owner.Text(item.Title);
        entries.Add(item);
        AssignKeys();
        return new Handle(()=>{if(entries.Remove(item)) AssignKeys();}, MainThread);
    }

    private void Fail(Module mod,string code,Exception error)
    {
        status[mod.Id]=code;
        Log(Severity.Error,mod.Id,code,error.GetBaseException().GetType().Name);
        Stop(mod.Id);
    }
    internal void Stop(string id)
    {
        MainThread();
        var mod=live.Find(x=>x.Id==id);
        if (mod==null) return;
        live.Remove(mod);
        mod.End();
        entries.RemoveAll(e=>e.Owner==mod);
        AssignKeys();
    }

    internal void Tick(object? character,Guid id,PlayState phase,BankSlots? bank,string locale,double dt,double? progress)
    {
        MainThread();
        if (disposed) return;
        Locale=locale;
        Phase=character==null || id==Guid.Empty && phase==PlayState.Running ? PlayState.Menu : phase;
        bool changed=!ReferenceEquals(instance,character) || slot!=id;
        if (changed) { Generation++; instance=character; slot=id; }
        Bank=Phase==PlayState.Running ? bank : null;
        var fraction=progress is >=0 and <=1 ? progress : null;
        for(int n=0;n<live.Count;)
        {
            var mod=live[n];
            try
            {
                if (changed) mod.Leave();
                if (Phase==PlayState.Offline) mod.Progress(new(fraction));
                else if (Phase==PlayState.Running)
                {
                    if (!mod.Bound) mod.Enter(id);
                    mod.Frame(double.IsFinite(dt) && dt>=0 ? dt : 0);
                }
                n++;
            }
            catch (Exception ex) { Fail(mod,"callback",ex); }
        }
    }

    public void Dispose()
    {
        MainThread();
        if (disposed) return;
        disposed=true;
        Generation++;
        while(live.Count>0) Stop(live[^1].Id);
    }
}
