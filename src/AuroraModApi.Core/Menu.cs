using Aurora.Features;
using Aurora.ModApi;
using Shortcut = Aurora.ModApi.Shortcut;
using Aurora.Runtime;
using Godot;

namespace AuroraModApi.Core;

internal sealed partial class GameHost
{
    private readonly string panelKey;
    private readonly Action dismiss;
    private Control? previous;
    private Sheet? sheet;
    private Action? pending;
    private Action? page;
    private MenuItem? shown;
    private Label? display;
    private ulong nextRefresh;
    private int revision;
    private Words W=>sheet!.Text;
    private static string Tag(string id)=>id.Replace("_","__").Replace('.','_').Replace('/','_');

    private bool CanInteract()
    {
        var (game,phase)=ReadState();
        return !stopped && currentSlot!=Guid.Empty && phase==PlayState.Running && current!=null && ReferenceEquals(current,game) &&
            currentSlot==(Slot?.GetValue(null) is Guid id?id:Guid.Empty);
    }

    private void Input(InputEvent input)
    {
        if (stopped || input is not InputEventKey {Pressed:true,Echo:false} key ||
            key.AltPressed || key.CtrlPressed || key.MetaPressed || key.ShiftPressed ||
            tree.Root.GuiGetFocusOwner() is LineEdit or TextEdit ||
            Window.GetFocusedWindow() is Popup {Visible:true} ||
            tree.Root.GetEmbeddedSubwindows().Any(w=>w.Visible && (w is Popup || w.Exclusive))) return;
        try
        {
            if (!CanInteract()) return;
            if (key.Keycode==Key.F5) pending=sheet==null ? Menu : dismiss;
            else if (key.Keycode==Key.Escape && sheet!=null) pending=dismiss;
            else
            {
                var binding=key.Keycode switch
                {
                    Key.F1=>Shortcut.F1, Key.F2=>Shortcut.F2, Key.F3=>Shortcut.F3,
                    Key.F4=>Shortcut.F4, Key.F10=>Shortcut.F10, _=>Shortcut.None
                };
                if (binding==Shortcut.None) return;
                var item=kernel.Entries.FirstOrDefault(x=>x.Key==binding);
                if (item==null) return;
                pending=item==shown?dismiss:()=>Activate(item);
            }
            tree.Root.SetInputAsHandled();
        }
        catch (Exception ex) { Report(Severity.Warning,"aurora","input",ex.GetType().Name); }
    }

    private void UpdatePanel()
    {
        var run=pending;
        pending=null;
        if (run!=null)
        {
            try { run(); }
            catch (Exception ex)
            {
                Report(Severity.Warning,"aurora","action",ex.GetType().Name);
                issue=ex is InvalidDataException { Message: "hotkey" or "conflict" or "stale" or "selection" or "source" or "version" or "digest" or "game" or "api" }?ex.Message:"blocked";
                Menu();
            }
        }
        if (sheet==null) return;
        if (revision!=kernel.Revision) Menu();
        else if (sheet.Locale!=locale) page?.Invoke();
        sheet?.Layout();
        if (shown==null || display==null || Time.GetTicksMsec()<nextRefresh) return;
        nextRefresh=Time.GetTicksMsec()+250;
        string? value=kernel.Render(shown);
        if (value==null) { Menu(); return; }
        if (display.Text!=value) display.Text=value;
    }

    private void Close(bool restore)
    {
        pending=null;
        if (sheet==null) return;
        if (ReferenceEquals(AppDomain.CurrentDomain.GetData(panelKey),dismiss))
            AppDomain.CurrentDomain.SetData(panelKey,null);
        sheet.Close();
        sheet=null;
        display=null;
        shown=null;
        page=null;
        if (restore && GodotObject.IsInstanceValid(previous) && previous!.IsInsideTree() &&
            previous.IsVisibleInTree() && !previous.IsQueuedForDeletion() && previous.FocusMode!=Control.FocusModeEnum.None)
            previous.GrabFocus();
        previous=null;
    }

    private void Begin(Action reopen)
    {
        if (sheet==null)
        {
            if (AppDomain.CurrentDomain.GetData(panelKey) is Action other) other();
            previous=tree.Root.GuiGetFocusOwner();
        }
        else sheet.Close();
        AppDomain.CurrentDomain.SetData(panelKey,dismiss);
        sheet=new Sheet(tree,"ModApi",Key.F5,locale,()=>pending=dismiss);
        display=null;
        shown=null;
        revision=kernel.Revision;
        page=reopen;
        sheet.Focus();
    }

    private Action Guard(Action action)
    {
        var source=sheet;
        return ()=>{ if (sheet==source && CanInteract()) pending=()=>{
            if (sheet==source && CanInteract()) action();
        }; };
    }

    private Button Button(string id,string label,Action action)
    {
        var button=Sheet.ActionButton(id,Guard(action));
        button.Text=label;
        button.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        return button;
    }

    private static Label Line(Container parent,string text,string? name=null,Color? color=null)
    {
        var label=Sheet.Caption(text,color);
        if (name!=null) label.Name=name;
        parent.AddChild(label);
        return label;
    }
    private static HBoxContainer Row(Container parent)
    {
        var row=new HBoxContainer();
        row.AddThemeConstantOverride("separation",10);
        parent.AddChild(row);
        return row;
    }

    private void Activate(MenuItem item)
    {
        if (item.Content==null)
        {
            kernel.Execute(item);
            if (sheet!=null) Menu();
            return;
        }
        Begin(()=>Activate(item));
        shown=item;
        nextRefresh=0;
        var body=sheet!.Card();
        Line(body,item.Owner.Text(item.Title),color:Sheet.Gold);
        display=Line(body,"","PluginText");
        body.AddChild(Button("Back",W["back"],Menu));
    }
}
