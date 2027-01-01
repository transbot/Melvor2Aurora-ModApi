using System.Reflection;
using System.Text.Json;
using Aurora.Features;
using Aurora.ModApi;
using Aurora.Runtime;
using GamesByMalcs.Melvor2;
using GamesByMalcs.Melvor2.Core;
using GamesByMalcs.Melvor2.Entities.Bank;
using GamesByMalcs.Melvor2.OfflineProgress;
using GamesByMalcs.Melvor2.Saves;
using Godot;

namespace AuroraModApi.Core;

internal sealed partial class GameHost
{
    private readonly SceneTree tree;
    private readonly string offlineKey;
    private readonly Kernel kernel;
    private readonly Catalog catalog;
    private readonly Inbox inbox;
    private Main? main;
    private Game? current;
    private Guid currentSlot;
    private string rawLanguage="";
    private string locale="en_GB";
    private string? issue;
    private bool stopped;
    private bool restart;

    private static readonly PropertyInfo? Slot=typeof(SaveManager).GetProperty("ActiveSaveId",
        BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);

    private GameHost(SceneTree scene,string folder)
    {
        tree=scene;
        var suffix=scene.GetInstanceId();
        offlineKey="Aurora.Offline.v1."+suffix;
        panelKey="Aurora.Panel.v1."+suffix;
        dismiss=()=>Close(true);
        string game=Constants.GameVersion+"-"+Constants.GameSubversion;
        kernel=new Kernel(Path.Combine(OS.GetUserDataDir(),"mods","aurora_modapi"),Report);
        catalog=new Catalog(folder,game);
        inbox=new Inbox(folder,catalog,game);
    }

    internal static void Start(string folder)
    {
        try
        {
            if (Engine.GetMainLoop() is not SceneTree tree) return;
            var host=new GameHost(tree,folder);
            host.ReadLibrary();
            tree.ProcessFrame+=host.Frame;
            tree.Root.WindowInput+=host.Input;
            tree.Root.TreeExiting+=host.Stop;
        }
        catch (Exception ex) { Report(Severity.Error,"aurora","init",ex.GetType().Name); }
    }

    private static void Report(Severity level,string module,string code,string detail)
    {
        Console.WriteLine("[Aurora.API] "+JsonSerializer.Serialize(new {level=level.ToString(),module,code,detail}));
    }

    private void ReadLibrary()
    {
        try { inbox.Prepare(); }
        catch (Exception e) { Report(Severity.Warning,"aurora","inbox",e.GetType().Name); issue="blocked"; }
        try
        {
            var entries=catalog.All();
            foreach(var row in entries)
                kernel.Load(row,()=>PluginLoader.Create(row.Package!));
        }
        catch (Exception e) { Report(Severity.Error,"aurora","catalog",e.GetType().Name); issue="registry"; }
    }

    private bool Busy(Game g)
    {
        return g.Flags.IsOffline || (AppDomain.CurrentDomain.GetData(offlineKey) is
            Func<Game,(bool Active,bool Busy,double CoveredMs)> owner && owner(g).Busy);
    }

    private (Game? Game,PlayState Phase) ReadState()
    {
        if (!GodotObject.IsInstanceValid(main) || !main!.IsInsideTree() || main.IsQueuedForDeletion())
            main=tree.Root.GetChildren().OfType<Main>().FirstOrDefault(m=>!m.IsQueuedForDeletion());
        if (main?.State is not IGameState state || state.Game is not {IsSaveLoaded:true} game)
            return (null,PlayState.Menu);
        return (game,Busy(game)?PlayState.Offline:tree.Paused?PlayState.Paused:PlayState.Running);
    }

    private double? Fraction()
    {
        if (main?.State is not IGameState state) return null;
        try
        {
            var clock=state.GetType().GetProperty("OfflineCounter",BindingFlags.Public|BindingFlags.NonPublic|
                BindingFlags.Instance)?.GetValue(state) as ProgressCounter;
            if (clock==null) return null;
            var value=clock.GetProgress();
            return value.Max>0?Math.Clamp(value.Current/value.Max,0,1):null;
        }
        catch { return null; }
    }

    private void Frame()
    {
        if (stopped) return;
        try
        {
            var (game,phase)=ReadState();
            var id=game!=null && Slot?.GetValue(null) is Guid uuid ? uuid : Guid.Empty;
            if (!ReferenceEquals(game,current) || id!=currentSlot)
            {
                Close(false);
                current=game;
                currentSlot=id;
            }
            if (phase==PlayState.Running && id==Guid.Empty) phase=PlayState.Menu;
            if (phase!=PlayState.Running) Close(false);
            var language=TranslationServer.GetLocale();
            if (language!=rawLanguage) { rawLanguage=language; locale=Words.Normalize(language); }
            BankSlots? bank=null;
            if (phase==PlayState.Running && game!=null &&
                game.Entities.TryGetObjectById("MelvorBase:Bank",out var entity) && entity is BankEntity storage)
                bank=new BankSlots(storage.Inventory.StackCount,storage.Inventory.MaxStacks);
            kernel.Tick(game,id,phase,bank,locale,tree.Root.GetProcessDeltaTime(),
                phase==PlayState.Offline?Fraction():null);
            if (phase==PlayState.Running) UpdatePanel();
        }
        catch (Exception ex)
        {
            Report(Severity.Error,"aurora","frame",ex.GetType().Name);
            Stop();
        }
    }

    private void Stop()
    {
        if (stopped) return;
        stopped=true;
        tree.ProcessFrame-=Frame;
        tree.Root.WindowInput-=Input;
        tree.Root.TreeExiting-=Stop;
        Close(false);
        kernel.Dispose();
    }
}
