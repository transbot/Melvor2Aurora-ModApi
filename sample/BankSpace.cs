using System;
using Aurora.ModApi;

namespace BankSpace;

public sealed class Mod : IMod
{
    private IDisposable? panel;

    public void Load(IModContext context)
    {
        panel = context.Panel("slots", "title", () =>
        {
            if (context.Bank is not { } slots) return context.Text("pending");
            return context.Text("usage", context.Number(slots.Used), context.Number(slots.Capacity),
                context.Number(Math.Max(0, slots.Capacity - slots.Used)));
        }, Shortcut.F2);
    }

    public void Dispose() => panel?.Dispose();
}
