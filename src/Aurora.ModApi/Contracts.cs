namespace Aurora.ModApi;

/// <summary>Create a public class with a parameterless constructor. Called once per game process.</summary>
public interface IMod : IDisposable
{
    void Load(IModContext context);
}

public enum PlayState { Menu, Running, Paused, Offline }
public enum Shortcut { None, F1, F2, F3, F4, F10 }
public enum Severity { Info, Warning, Error }
public readonly record struct BankSlots(int Used, int Capacity);

/// <summary>Read-only, per native segment. Fraction is null when the game has no current counter.</summary>
public readonly record struct OfflineProgress(double? Fraction);

/// <summary>Per-module string values. Use a new key when changing a value's schema.</summary>
public interface IStorage
{
    string? Get(string key);
    void Set(string key, string? value);
}

/// <summary>
/// The host owns all registrations. Dispose a registration to stop it early.
/// Except for Post, use these services on the game thread only.
/// </summary>
public interface IModContext
{
    string Id { get; }
    Version ApiVersion { get; }
    string Locale { get; }
    PlayState State { get; }
    /// <summary>Requires bank.read. Never exposes the live inventory.</summary>
    BankSlots? Bank { get; }
    /// <summary>Global for this module and installation profile. Requires storage.</summary>
    IStorage Settings { get; }
    string Text(string key, params object[] arguments);
    string Number(long value);
    void Log(Severity severity, string code, string detail);
    /// <summary>Receives a scoped store after binding. It becomes invalid on unbind.</summary>
    IDisposable OnCharacter(Action<IStorage> enter, Action leave);
    /// <summary>Only while running. The delta is in seconds on the game thread.</summary>
    IDisposable OnFrame(Action<double> callback);
    /// <summary>Requires offline.read. Regular frames and writes are suspended.</summary>
    IDisposable OnProgress(Action<OfflineProgress> callback);
    /// <summary>Run once on a future running frame. Cancelled across character changes.</summary>
    IDisposable Post(Action callback);
    /// <summary>Add a menu entry. The returned text is rendered as plain text.</summary>
    IDisposable Panel(string id, string titleKey, Func<string> content, Shortcut shortcut = Shortcut.None);
    /// <summary>Add an action. It can only run while the current character is active.</summary>
    IDisposable Command(string id, string titleKey, Action run, Shortcut shortcut = Shortcut.None);
}
