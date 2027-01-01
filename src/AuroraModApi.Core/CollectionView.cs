using Aurora.Features;
using Aurora.Runtime;
using Godot;

namespace AuroraModApi.Core;

internal sealed partial class GameHost
{
    private void Describe(Container card,Package package,string name)
    {
        var info=package.Info;
        Line(card,package.Words.Get(locale,"title"),color:Sheet.Gold);
        Line(card,W.Format("details",info.Id,info.Version,info.Source,info.MinApi,info.Game,package.Digest)
            .Replace("\\n","\n"),name);
        if (info.Permissions.Length>0)
            Line(card,W.Format("access",string.Join(" · ",info.Permissions.Select(x=>W[x]))),color:Sheet.Mint);
    }

    private void Details(Registration item)
    {
        Begin(()=>Details(item));
        var card=sheet!.Card();
        Describe(card,item.Package!,"Details");
        foreach(var owner in item.Owners.Where(s=>s!="manual")) Line(card,W.Format("set",owner));
        card.AddChild(Button("Back",W["back"],Menu));
    }

    private void Collection(SetOffer offer,HashSet<string> selected)
    {
        Begin(()=>Collection(offer,selected));
        var body=sheet!.Body;
        Line(body,W.Format("set",offer.Owner),color:Sheet.Gold);
        Line(body,W["set_intro"]);
        foreach(var module in offer.Modules)
        {
            var card=sheet.Card();
            var id=module.Info.Id;
            string tag=Tag(id);
            Describe(card,module,"SetInfo_"+tag);
            var choose=new CheckBox {
                Name="Use_"+tag, Text=id, ButtonPressed=selected.Contains(id),
                CustomMinimumSize=new Vector2(0,42), AutowrapMode=TextServer.AutowrapMode.WordSmart
            };
            choose.Toggled+=value=>{ if (value) selected.Add(id); else selected.Remove(id); };
            card.AddChild(choose);
        }
        Line(body,W["trust"],color:Sheet.Gold);
        Confirm(body,W["applies"],()=>{
            var prior=catalog.All();
            inbox.Apply(offer,selected.ToArray());
            var chosen=offer.Modules.Where(m=>selected.Contains(m.Info.Id)).ToDictionary(m=>m.Info.Id);
            foreach(var old in prior)
            {
                if (chosen.TryGetValue(old.Id,out var now) ? old.Digest!=now.Digest :
                    old.Owners.Length==1 && old.Owners[0]==offer.Owner) kernel.Stop(old.Id);
            }
            restart|=chosen.Values.Any(m=>!prior.Any(old=>old.Package?.Digest==m.Digest));
            Menu();
        });
    }

    private void RemoveCollection(string owner,Registration[] members,string stamp)
    {
        Begin(()=>RemoveCollection(owner,members,stamp));
        var card=sheet!.Card();
        Line(card,W.Format("remove_set",owner),color:Sheet.Gold);
        Line(card,W.Format("members",string.Join(", ",members.Select(x=>x.Id))));
        Confirm(card,W["remove"],()=>{
            catalog.RemoveSet(owner,stamp);
            foreach(var item in members.Where(r=>r.Owners.Length==1)) kernel.Stop(item.Id);
            Menu();
        });
    }
}
