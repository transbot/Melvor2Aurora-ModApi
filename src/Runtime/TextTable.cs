using System.Globalization;
using System.Text.RegularExpressions;

namespace Aurora.Runtime;

internal sealed class TextTable
{
    private readonly string[] locales;
    private readonly Dictionary<string,string[]> rows=new(StringComparer.Ordinal);

    private TextTable(string[] names) => locales=names;
    internal static TextTable Parse(string text)
    {
        var lines=text.TrimStart('\uFEFF').Replace("\r\n","\n").TrimEnd('\n').Split('\n');
        var header=lines[0].Split('\t');
        var languages=header[1..];
        Format.Need(header[0]=="key" && languages.Contains("en_GB") && languages.Length<=64 &&
            languages.Distinct().Count()==languages.Length &&
            languages.All(x=>Regex.IsMatch(x,@"\A[a-z]{2}_[A-Z]{2}\z")),"locales");
        var table=new TextTable(languages);
        foreach(var line in lines.Skip(1))
        {
            var cols=line.Split('\t');
            var values=cols[1..];
            Format.Need(Format.Key(cols[0]) && values.Length==languages.Length &&
                table.rows.TryAdd(cols[0],values),"text");
            int[]? expected=null;
            foreach(var value in values)
            {
                Format.Need(!string.IsNullOrWhiteSpace(value) && value.Length<=2048 && !value.Any(c=>
                    char.IsControl(c) || char.GetUnicodeCategory(c) is UnicodeCategory.LineSeparator or
                        UnicodeCategory.ParagraphSeparator or UnicodeCategory.Format),"value");
                const string pattern=@"\{([0-9])\}";
                var positions=Regex.Matches(value,pattern).Select(m=>m.Groups[1].Value[0]-'0').Order().ToArray();
                var plain=Regex.Replace(value,pattern,"");
                expected??=positions;
                Format.Need(!plain.Contains('{') && !plain.Contains('}') && positions.SequenceEqual(expected)
                    && (positions.Length==0 || positions.Distinct().Count()==positions.Last()+1)
                    && (cols[0]!="title" || (positions.Length==0 && value.Length<=96)),"placeholder");
            }
        }
        Format.Need(table.rows.ContainsKey("title"),"title");
        return table;
    }
    internal string Get(string locale,string key,params object[] args)
    {
        int column=Array.IndexOf(locales,locale);
        if (column<0) column=Array.IndexOf(locales,"en_GB");
        return string.Format(CultureInfo.InvariantCulture,rows[key][column],args);
    }
}
