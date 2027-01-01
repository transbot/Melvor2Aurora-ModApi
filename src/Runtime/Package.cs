using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Aurora.ModApi;

namespace Aurora.Runtime;

internal static class Format
{
    internal static readonly Version Api = new(1,0);
    internal static readonly UTF8Encoding Utf8 = new(false,true);
    internal static readonly JsonSerializerOptions Json = new()
    {
        AllowDuplicateProperties=false, PropertyNamingPolicy=JsonNamingPolicy.CamelCase, MaxDepth=12,
        RespectRequiredConstructorParameters=true, RespectNullableAnnotations=true,
        UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow
    };
    internal static T Decode<T>(byte[] data) where T: class =>
        JsonSerializer.Deserialize<T>(data,Json) ?? throw new InvalidDataException("empty");
    internal static string Hash(byte[] data) => Convert.ToHexString(SHA256.HashData(data));

    internal static bool Key(string? key) => key is {Length:>0 and <=48} &&
        Regex.IsMatch(key,@"\A[a-z][a-z0-9_-]*\z",RegexOptions.CultureInvariant) &&
        !Regex.IsMatch(key,@"\A(?:aux|nul|prn|con|com\d|lpt\d)\z");
    internal static bool Id(string? value)
    {
        var segments=value?.Split('.');
        return segments is {Length:2} && segments.All(Key) && segments[0]!="aurora";
    }
    internal static bool ValidVersion(string? value) => value!=null &&
        Regex.IsMatch(value,@"\A(?:0|[1-9][0-9]{0,4})(?:\.(?:0|[1-9][0-9]{0,4})){2}\z");
    internal static bool Url(string? value) => value is {Length:>0 and <=240} &&
        value.All(c=>c>' ' && c<127 && c!='\\') && Uri.TryCreate(value,UriKind.Absolute,out var uri) &&
        uri.Scheme==Uri.UriSchemeHttps && uri.Host.Length!=0 && uri.UserInfo=="" && uri.Query=="" && uri.Fragment=="";
    internal static void Need(bool valid,string reason)
    {
        if (!valid) throw new InvalidDataException(reason);
    }
}

internal sealed record Manifest(string Id,string Version,string MinApi,string Game,string Source,
    string[] Permissions,string[] Provides,string[] Conflicts)
{
    private static bool ListOk(string[] xs,Func<string,bool> valid) =>
        xs.Length<=32 && xs.Distinct(StringComparer.Ordinal).Count()==xs.Length && xs.All(valid);

    internal void Validate(string game)
    {
        Format.Need(Format.Id(Id) && Format.ValidVersion(Version) && Format.Url(Source),"identity");
        Format.Need(System.Version.TryParse(MinApi,out var api) && MinApi==api.ToString() &&
            api.Build==-1 && api.Major==Format.Api.Major && api<=Format.Api,"api");
        Format.Need(game.Length>0 && Game==game,"game");
        Format.Need(ListOk(Permissions, k=> k is "bank.read" or "storage" or "offline.read"),"permission");
        Format.Need(ListOk(Provides,Format.Id) && ListOk(Conflicts,Format.Id) &&
            !Provides.Contains(Id) && !Conflicts.Intersect(Provides.Append(Id)).Any(),"capability");
    }

    internal bool Excludes(Manifest other)
    {
        var mine=Provides.Append(Id);
        var theirs=other.Provides.Append(other.Id);
        return mine.Intersect(theirs).Any() || mine.Intersect(other.Conflicts).Any() || theirs.Intersect(Conflicts).Any();
    }
}

/// <summary>Inspection never extracts paths or loads the candidate into the CLR.</summary>
internal sealed class Package
{
    internal const int Limit = 5*1024*1024;
    internal Manifest Info {get;}
    internal TextTable Words {get;}
    internal string Digest {get;}
    internal byte[] Code {get;}
    private Package(Manifest meta,TextTable words,byte[] code,string digest)
    {
        Info=meta;
        Words=words;
        Digest=digest;
        Code=code;
    }

    internal static Package Read(byte[] bytes,string game)
    {
        Format.Need(bytes.Length is >22 and <=Limit &&
            bytes.AsSpan(0,4).SequenceEqual("PK\u0003\u0004"u8) &&
            bytes.AsSpan(bytes.Length-22,4).SequenceEqual("PK\u0005\u0006"u8),"size");
        using var zip=new ZipArchive(new MemoryStream(bytes,false),ZipArchiveMode.Read);
        Format.Need(zip.Entries.Count==3,"entries");
        byte[] ReadOne(string name,int max)
        {
            var entry=zip.GetEntry(name) ?? throw new InvalidDataException("missing");
            Format.Need(entry.Length>0 && entry.Length<=max,"size");
            using var source=entry.Open();
            byte[] data=new byte[entry.Length];
            source.ReadExactly(data);
            Format.Need(source.ReadByte()==-1,"length");
            return data;
        }
        var info=Format.Decode<Manifest>(ReadOne("manifest.json",16384));
        info.Validate(game);
        var words=TextTable.Parse(Format.Utf8.GetString(ReadOne("words.tsv",262144)));
        var dll=ReadOne("plugin.dll",4194304);
        Inspect(dll,info.Id);
        return new(info,words,dll,Format.Hash(bytes));
    }

    private static void Inspect(byte[] bytes,string id)
    {
        using var pe=new PEReader(new MemoryStream(bytes,false));
        Format.Need(pe.HasMetadata && pe.PEHeaders.CorHeader?.Flags.HasFlag(CorFlags.ILOnly)==true,"managed");
        var md=pe.GetMetadataReader();
        Format.Need(md.IsAssembly && md.GetString(md.GetAssemblyDefinition().Name)==id,"assembly");
        var contract=typeof(IMod).Assembly.GetName();
        AssemblyReferenceHandle reference=default;
        int references=0;
        foreach(var handle in md.AssemblyReferences)
        {
            var r=md.GetAssemblyReference(handle);
            var name=md.GetString(r.Name);
            if (name==contract.Name)
            {
                Format.Need(r.Version==contract.Version && r.PublicKeyOrToken.IsNil && r.Culture.IsNil,"api");
                reference=handle;
                references++;
            }
            else Format.Need(name.StartsWith("System.",StringComparison.Ordinal) || name=="netstandard","dependency");
        }
        Format.Need(references==1,"api");
        bool ImplementsContract(InterfaceImplementationHandle handle)
        {
            var target=md.GetInterfaceImplementation(handle).Interface;
            if (target.Kind!=HandleKind.TypeReference) return false;
            var type=md.GetTypeReference((TypeReferenceHandle)target);
            return type.ResolutionScope==(EntityHandle)reference &&
                md.GetString(type.Namespace)==typeof(IMod).Namespace && md.GetString(type.Name)==nameof(IMod);
        }
        bool DefaultConstructor(MethodDefinitionHandle handle)
        {
            var method=md.GetMethodDefinition(handle);
            if (md.GetString(method.Name)!=".ctor" ||
                (method.Attributes&MethodAttributes.MemberAccessMask)!=MethodAttributes.Public) return false;
            var signature=md.GetBlobReader(method.Signature);
            return signature.ReadSignatureHeader().IsInstance && signature.ReadCompressedInteger()==0;
        }
        var entries=md.TypeDefinitions.Select(md.GetTypeDefinition).Where(type=>
            (type.Attributes&TypeAttributes.VisibilityMask)==TypeAttributes.Public &&
            (type.Attributes&(TypeAttributes.Interface|TypeAttributes.Abstract))==0 &&
            type.GetGenericParameters().Count==0 && type.GetInterfaceImplementations().Any(ImplementsContract) &&
            type.GetMethods().Any(DefaultConstructor));
        Format.Need(entries.Take(2).Count()==1,"entry");
    }
}
