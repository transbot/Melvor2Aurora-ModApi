using System.Collections.Concurrent;
using System.Globalization;
using Aurora.ModApi;

namespace Aurora.Runtime;

internal sealed class Handle(Action unsubscribe,Action? check=null) : IDisposable
{
    private Action? detach=unsubscribe;
    public void Dispose()
    {
        if (Volatile.Read(ref detach)==null) return;
        check?.Invoke();
        Interlocked.Exchange(ref detach,null)?.Invoke();
    }
}

/// <summary>Keep the author-facing surface free of scene objects, mutable saves and other plug-ins.</summary>
internal sealed class Module(Kernel kernel,Package package) : IModContext
{
    private sealed class Store(Module owner,string path,long? generation) : IStorage
    {
        private readonly Values values=new(path);
        private void Check(bool writing)
        {
            owner.Alive();
            owner.Allow("storage");
            if (generation!=null && (!owner.Bound || generation!=owner.Generation || owner.slot==Guid.Empty))
                throw new InvalidOperationException("stale");
            if (writing && owner.State is PlayState.Paused or PlayState.Offline)
                throw new InvalidOperationException("suspended");
        }
        public string? Get(string key) { Check(false); return values.Get(key); }
        public void Set(string key,string? value) { Check(true); values.Set(key,value); }
    }

    private sealed class Job(long generation,Action action)
    {
        public readonly long Generation=generation;
        public Action? Callback=action;
    }
    private readonly ConcurrentQueue<Job> pending=new();
    private int queued;
    private Action<double>? frames;
    private Action<OfflineProgress>? updates;
    private Action<IStorage>? enter;
    private Action? leave;
    private IMod? mod;
    private volatile bool ended;
    private IStorage? character;
    private IStorage? settings;
    private Guid slot;

    internal bool Bound=>character!=null;
    private long Generation=>kernel.Generation;
    public string Id=>package.Info.Id;
    public Version ApiVersion=>Format.Api;
    public PlayState State {get{ Alive(); return kernel.Phase; }}
    public string Locale {get{ Alive(); return kernel.Locale; }}
    public BankSlots? Bank {get{ Alive(); Allow("bank.read"); return Bound?kernel.Bank:null; }}
    public IStorage Settings
    {
        get
        {
            Alive();
            Allow("storage");
            return settings??=new Store(this,Path.Combine(kernel.Data,Id,"settings.json"),null);
        }
    }

    private void Alive()
    {
        kernel.MainThread();
        if (ended) throw new InvalidOperationException("unloaded");
    }
    private void Allow(string permission)
    {
        if (!package.Info.Permissions.Contains(permission)) throw new UnauthorizedAccessException(permission);
    }

    public string Text(string key,params object[] args)=>package.Words.Get(Locale,key,args);
    public string Number(long value)
    {
        var locale=Locale;
        try { return value.ToString("N0",CultureInfo.GetCultureInfo(locale.Replace('_','-'))); }
        catch (CultureNotFoundException) { return value.ToString("N0",CultureInfo.InvariantCulture); }
    }
    public void Log(Severity severity,string code,string detail)
    {
        Format.Need(Enum.IsDefined(severity) && Format.Key(code) && detail is {Length:<=2048},"log");
        kernel.Log(severity,Id,code,detail);
    }

    internal void Start(IMod value)
    {
        mod=value;
        mod.Load(this);
    }
    internal void Enter(Guid id)
    {
        slot=id;
        character=new Store(this,Path.Combine(kernel.Data,Id,id.ToString("N")+".json"),Generation);
        enter?.Invoke(character);
    }
    internal void Leave()
    {
        if (character==null) return;
        character=null;
        slot=Guid.Empty;
        leave?.Invoke();
    }
    internal void End()
    {
        if (ended) return;
        ended=true;
        try { Leave(); } catch(Exception e) { kernel.Log(Severity.Error,Id,"leave",e.GetType().Name); }
        try { mod?.Dispose(); } catch(Exception e) { kernel.Log(Severity.Error,Id,"dispose",e.GetType().Name); }
        pending.Clear();
        enter=null;
        leave=null;
        frames=null;
        updates=null;
        mod=null;
    }
    public IDisposable OnCharacter(Action<IStorage> onEnter,Action onLeave)
    {
        Alive();
        ArgumentNullException.ThrowIfNull(onEnter);
        ArgumentNullException.ThrowIfNull(onLeave);
        enter+=onEnter;
        leave+=onLeave;
        if (character!=null) onEnter(character);
        return new Handle(()=>{ enter-=onEnter; leave-=onLeave; },kernel.MainThread);
    }
    public IDisposable OnFrame(Action<double> callback)
    {
        Alive();
        ArgumentNullException.ThrowIfNull(callback);
        frames+=callback;
        return new Handle(()=>frames-=callback,kernel.MainThread);
    }
    public IDisposable OnProgress(Action<OfflineProgress> callback)
    {
        Alive();
        Allow("offline.read");
        ArgumentNullException.ThrowIfNull(callback);
        updates+=callback;
        return new Handle(()=>updates-=callback,kernel.MainThread);
    }
    public IDisposable Post(Action callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        if (ended) throw new InvalidOperationException("unloaded");
        if (Interlocked.Increment(ref queued)>512)
        {
            Interlocked.Decrement(ref queued);
            throw new InvalidOperationException("queue");
        }
        var job=new Job(Generation,callback);
        pending.Enqueue(job);
        return new Handle(()=>Interlocked.Exchange(ref job.Callback,null));
    }
    internal void Progress(OfflineProgress value) => updates?.Invoke(value);
    internal void Frame(double dt)
    {
        int count=Math.Min(Volatile.Read(ref queued),64);
        while(count-->0 && pending.TryDequeue(out var job))
        {
            Interlocked.Decrement(ref queued);
            var callback=Interlocked.Exchange(ref job.Callback,null);
            if (job.Generation==Generation) callback?.Invoke();
        }
        frames?.Invoke(dt);
    }
    public IDisposable Panel(string id,string titleKey,Func<string> content,Shortcut shortcut=Shortcut.None)
    {
        Alive();
        ArgumentNullException.ThrowIfNull(content);
        return kernel.Register(new(this,id,titleKey,shortcut,content,null));
    }
    public IDisposable Command(string id,string titleKey,Action run,Shortcut shortcut=Shortcut.None)
    {
        Alive();
        ArgumentNullException.ThrowIfNull(run);
        return kernel.Register(new(this,id,titleKey,shortcut,null,run));
    }
}
