using System.Reflection;
using Aurora.ModApi;

static partial class Spec
{
    static int count;
    static int failures;
    static void Case(string name, Action test)
    {
        try { test(); count++; Console.WriteLine("PASS " + name); }
        catch (Exception ex) { failures++; Console.Error.WriteLine("FAIL " + name + " " + ex); }
    }
    static void Require(bool ok)
    {
        if (!ok) throw new InvalidOperationException("Assertion failed");
    }
    static void Reject(Action bad)
    {
        try { bad(); }
        catch (Exception e) when (e is IOException or InvalidDataException or InvalidOperationException or ArgumentException
            or UnauthorizedAccessException or BadImageFormatException or System.Text.Json.JsonException) { return; }
        throw new Exception("Expected refusal");
    }
    static void Main()
    {
        Case("ABI is standalone and major-stable", () =>
        {
            var asm = typeof(IMod).Assembly;
            Require(asm.GetName().Name == "Aurora.ModApi" && asm.GetName().Version == new Version(1,0,0,0));
            Require(asm.GetReferencedAssemblies().All(n=>n.Name!.StartsWith("System.",StringComparison.Ordinal)));
            Require(typeof(IModContext).GetMethods().Where(m=>m.Name is "Panel" or "Command" or "OnCharacter" or "OnFrame" or "OnProgress" or "Post")
                .Count(m=>m.ReturnType==typeof(IDisposable))==6);
        });
        Case("Reserved keys cannot be registered", () =>
            Require(Enum.GetNames<Shortcut>().SequenceEqual(["None","F1","F2","F3","F4","F10"])));
        Run();
        Console.WriteLine($"{count} passed. {failures} failed.");
        if (failures!=0 || count<2) Environment.ExitCode=1;
    }
    static partial void Run();
}
