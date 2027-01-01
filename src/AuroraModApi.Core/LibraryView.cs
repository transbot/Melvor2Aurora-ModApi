using Aurora.Features;
using Aurora.Runtime;
using Godot;
using Shortcut = Aurora.ModApi.Shortcut;

namespace AuroraModApi.Core;

internal sealed partial class GameHost
{
    private void Menu()
    {
        Begin(Menu);
        var body=sheet!.Body;
        if (restart) Line(body,W["restart"],color:Sheet.Mint);
        if (kernel.BadKeys) Line(body,W["badkeys"],color:Sheet.Gold);
        if (issue!=null) Line(body,W[issue],"Issue",Sheet.Gold);
        issue=null;
        IReadOnlyList<Registration> installed;
        try { installed=catalog.All(); }
        catch { Line(body,W["registry"],"RegistryError",Sheet.Gold); return; }
        foreach(var entry in installed) Installed(entry);
        foreach(var owner in installed.SelectMany(i=>i.Owners).Where(s=>s!="manual").Distinct())
        {
            var members=installed.Where(i=>i.Owners.Contains(owner)).ToArray();
            var box=sheet.Card();
            Line(box,W.Format("set",owner),color:Sheet.Gold);
            Line(box,W.Format("members",string.Join(", ",members.Select(x=>x.Id))));
            box.AddChild(Button("Drop_"+Tag(owner),W["remove"],()=>RemoveCollection(owner,members,catalog.Stamp())));
        }
        if (installed.Count==0) Line(body,W["empty"],color:Sheet.Muted);
        Line(body,W.Format("folder","mods/AuroraModApi/inbox"),color:Sheet.Muted);
        int index=0;
        try
        {
            int count=0;
            foreach(var file in inbox.Sets())
            {
                try
                {
                    var offer=inbox.ReviewSet(file);
                    body.AddChild(Button("Set_"+count++,W.Format("review",W.Format("set",offer.Owner)),
                        ()=>Collection(inbox.ReviewSet(file),new HashSet<string>())));
                }
                catch { Line(body,Path.GetFileName(file)+" · "+W["package"],color:Sheet.Gold); }
            }
            foreach(var file in inbox.Files())
            {
                string label;
                try
                {
                    var offer=inbox.Preview(file);
                    if (installed.Any(i=>i.Digest==offer.Module.Digest && i.Package!=null && i.Owners.Contains("manual"))) continue;
                    label=offer.Module.Words.Get(locale,"title")+" · "+offer.Module.Info.Version;
                }
                catch (Exception e)
                {
                    string key=e is InvalidDataException {Message:"conflict" or "api" or "game" or "source" or "version"}
                        ?e.Message:"package";
                    Line(body,Path.GetFileName(file)+" · "+W[key],color:Sheet.Gold);
                    continue;
                }
                body.AddChild(Button("Review_"+index++,W.Format("review",label),()=>Review(inbox.Preview(file))));
            }
        }
        catch { Line(body,W["blocked"],color:Sheet.Gold); }
    }

    private void Installed(Registration record)
    {
        string id=Tag(record.Id);
        var card=sheet!.Card();
        var name=record.Package?.Words.Get(locale,"title")??record.Id;
        Line(card,name+" · "+record.Version,color:Sheet.Gold);
        Line(card,record.Id+"  /  "+new Uri(record.Source).Host,color:Sheet.Muted);
        var problem=record.Problem??kernel.Problem(record.Id);
        if (problem!=null) Line(card,W[problem],"Issue_"+id,Sheet.Gold);
        if (!record.Disabled)
            foreach(var item in kernel.Entries.Where(i=>i.Owner.Id==record.Id)) Item(card,item);
        var actions=Row(card);
        if (record.Package!=null)
        {
            actions.AddChild(Button("Info_"+id,W["actions"],()=>Details(record)));
            var label=record.Disabled?"enable":"disable";
            actions.AddChild(Button("Toggle_"+id,W[label],()=>
            {
                catalog.Disable(record.Id,!record.Disabled,record.Digest);
                if (!record.Disabled) kernel.Stop(record.Id); else restart=true;
                Menu();
            }));
        }
        if (record.Owners.Contains("manual"))
            actions.AddChild(Button("Remove_"+id,W["remove"],()=>Remove(record)));
        if (record.Owners.Length>1) Line(card,W["shared"],color:Sheet.Muted);
    }

    private void Item(Container card,MenuItem item)
    {
        var row=Row(card);
        string id=Tag(item.FullId);
        string title=item.Owner.Text(item.Title);
        var open=Button("Open_"+id,W.Format("open",title),()=>Activate(item));
        row.AddChild(open);
        var shortcut=Line(row,W["key"],"Shortcut_"+id,Sheet.Muted);
        shortcut.AutowrapMode=TextServer.AutowrapMode.Off;
        shortcut.SizeFlagsVertical=Control.SizeFlags.ShrinkCenter;
        var select=Sheet.Choice("Binding_"+id);
        foreach(var key in Enum.GetValues<Shortcut>()) select.AddItem(key==Shortcut.None?W["unbound"]:key.ToString());
        select.TooltipText=W["key"];
        select.AccessibilityName=W["key"];
        select.Selected=(int)item.Key;
        select.ItemSelected+=value=>Guard(()=>{
            kernel.Rebind(item,(Shortcut)value);
            Menu();
        })();
        row.AddChild(select);
        if (item.Collision) Line(card,W["hotkey"],color:Sheet.Gold);
    }

    private void Confirm(Container card,string name,Action action)
    {
        var row=Row(card);
        row.AddChild(Button("Back",W["back"],Menu));
        row.AddChild(Button("Confirm",name,action));
    }

    private void Review(Offer offer)
    {
        Begin(()=>Review(offer));
        var info=offer.Module.Info;
        var card=sheet!.Card();
        Describe(card,offer.Module,"ReviewDetails");
        Line(card,W["trust"],color:Sheet.Gold);
        Confirm(card,W["install"],()=>{
            var previous=catalog.All().SingleOrDefault(i=>i.Id==info.Id);
            inbox.Confirm(offer);
            if (previous?.Package?.Digest!=offer.Module.Digest)
            {
                kernel.Stop(info.Id);
                restart=true;
            }
            Menu();
        });
    }

    private void Remove(Registration item)
    {
        Begin(()=>Remove(item));
        var card=sheet!.Card();
        Line(card,W.Format("remove_prompt",item.Id,item.Version),color:Sheet.Gold);
        if (item.Owners.Length>1) Line(card,W["shared"]);
        Confirm(card,W["remove"],()=>{
            catalog.Remove("manual",item.Id,item.Digest);
            if (item.Owners.Length==1) kernel.Stop(item.Id);
            Menu();
        });
    }
}
