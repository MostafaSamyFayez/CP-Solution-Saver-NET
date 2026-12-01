using System.Text.RegularExpressions;

namespace CPSaver.Core;

/// <summary>One coloured piece of source code.</summary>
public readonly record struct CodeToken(int Start, int Length, string Kind);

/// <summary>
/// Splits source code into coloured pieces for the code viewer and the template editor:
/// comment, string, number, keyword, type, builtin (library names), function (calls), preproc.
/// C++, C, Python, Java, C#, JavaScript, Go, Rust, Kotlin (others use the C++ rules).
/// </summary>
public static class CodeTokenizer
{
    private static readonly Dictionary<string, (string Keyword, string Type, string Builtin)> Words = new()
    {
        ["C++"] = ("alignas alignof and asm auto break case catch class const constexpr const_cast continue co_await co_return co_yield decltype default delete do dynamic_cast else enum explicit export extern false final for friend goto if inline mutable namespace new noexcept not nullptr operator or override private protected public register reinterpret_cast return sizeof static static_assert static_cast struct switch template this thread_local throw true try typedef typeid typename union using virtual volatile while xor",
            "bool char char16_t char32_t double float int long short signed unsigned void wchar_t size_t int8_t int16_t int32_t int64_t uint8_t uint16_t uint32_t uint64_t string vector map set unordered_map unordered_set multiset multimap pair tuple queue deque stack priority_queue array bitset list ll ull ld pii pll vi vll vvi std",
            "cin cout cerr endl printf scanf puts getline min max swap sort reverse lower_bound upper_bound binary_search accumulate fill memset memcpy abs gcd lcm make_pair push_back pop_back emplace_back begin end size empty insert erase find count clear front back top push pop ios_base sync_with_stdio tie"),
        ["C"] = ("auto break case const continue default do else enum extern for goto if inline register restrict return sizeof static struct switch typedef union volatile while true false NULL",
            "bool char double float int long short signed unsigned void size_t int8_t int16_t int32_t int64_t uint8_t uint16_t uint32_t uint64_t FILE",
            "printf scanf puts gets getchar putchar malloc calloc realloc free memset memcpy strlen strcmp strcpy strcat qsort abs fabs sqrt pow fopen fclose fprintf fscanf"),
        ["Python"] = ("and as assert async await break class continue def del elif else except finally for from global if import in is lambda nonlocal not or pass raise return try while with yield match case False None True",
            "int float str bool list dict set tuple bytes object complex frozenset range",
            "print input len map filter zip enumerate sorted reversed sum min max abs open isinstance super self cls pow divmod ord chr round any all iter next hex bin oct id hash type exit sys stdin readline"),
        ["Java"] = ("abstract assert break case catch class const continue default do else enum extends final finally for goto if implements import instanceof interface native new package private protected public return static strictfp super switch synchronized this throw throws transient try volatile while var record yield true false null",
            "boolean byte char double float int long short void String Integer Long Double Boolean Character Object List ArrayList Map HashMap Set HashSet TreeMap TreeSet Deque ArrayDeque Queue PriorityQueue Scanner StringBuilder BufferedReader InputStreamReader PrintWriter Arrays Collections Math System",
            "println print printf out in nextInt nextLong next nextLine readLine parseInt parseLong add get put size isEmpty contains sort"),
        ["C#"] = ("abstract as base break case catch checked class const continue default delegate do else enum event explicit extern false finally fixed for foreach goto if implicit in interface internal is lock namespace new null operator out override params private protected public readonly ref return sealed sizeof stackalloc static struct switch this throw true try typeof unchecked unsafe using var virtual volatile while async await yield get set",
            "bool byte char decimal double float int long object sbyte short string uint ulong ushort void List Dictionary HashSet Queue Stack Console Math String",
            "WriteLine Write ReadLine Parse Split Add Count Length"),
        ["JavaScript"] = ("async await break case catch class const continue debugger default delete do else export extends finally for function if import in instanceof let new of return super switch this throw try typeof var void while with yield true false null undefined",
            "Array Object String Number Boolean Map Set Math JSON BigInt Promise",
            "console log require process push pop length parseInt parseFloat split map filter reduce join"),
        ["Go"] = ("break case chan const continue default defer else fallthrough for func go goto if import interface map package range return select struct switch type var true false nil",
            "bool byte complex64 complex128 error float32 float64 int int8 int16 int32 int64 rune string uint uint8 uint16 uint32 uint64 uintptr",
            "append cap close copy delete len make new panic print println recover fmt Println Printf Scan bufio os"),
        ["Rust"] = ("as async await break const continue crate dyn else enum extern false fn for if impl in let loop match mod move mut pub ref return self Self static struct super trait true type unsafe use where while",
            "bool char f32 f64 i8 i16 i32 i64 i128 isize str u8 u16 u32 u64 u128 usize String Vec Option Some None Result Ok Err Box HashMap HashSet",
            "println print format vec read_line unwrap expect push len iter collect"),
        ["Kotlin"] = ("as break class continue do else false for fun if in interface is null object package return super this throw true try typealias val var when while import private public internal protected override open data companion lateinit",
            "Int Long Double Float Boolean Char String Unit Any List MutableList Map MutableMap Set Array IntArray LongArray",
            "println print readLine readln toInt toLong split map listOf mutableListOf"),
    };

    private const string Num = """(?<number>\b(?:0[xX][0-9a-fA-F_']+|0[bB][01_']+|\d[\d_']*(?:\.\d*)?(?:[eE][+-]?\d+)?)[uUlLfFjJ]*\b)""";
    private const string Word = """(?<word>[A-Za-z_]\w*)(?<call>[ \t]*\()?""";
    private const string PyComment = """(?<comment>#[^\r\n]*)""";
    private const string PyString = """(?<string>(?:[rRbBuUfF]{1,2})?(?:"{3}[\s\S]*?(?:"{3}|\z)|'{3}[\s\S]*?(?:'{3}|\z)|"(?:\\.|[^"\\\r\n])*"?|'(?:\\.|[^'\\\r\n])*'?))""";
    private const string PyDecorator = """(?<preproc>@[A-Za-z_][\w.]*)""";
    private const string CComment = """(?<comment>//[^\r\n]*|/\*[\s\S]*?(?:\*/|\z))""";
    private const string CPreproc = """(?<preproc>(?m:^[ \t]*#[ \t]*\w+))|(?<string>(?<=#[ \t]*include[ \t]*)<[^>\n]*>)""";
    private const string CString = """(?<string>R"([^(\s]{0,16})\([\s\S]*?\)\1"|"(?:\\.|[^"\\\r\n])*"?|`[^`]*`?|'(?:\\.|[^'\\\r\n]){0,8}')""";

    private sealed record Tokenizer(Regex Rx, Dictionary<string, string> Kind);
    private static readonly Dictionary<string, Tokenizer> Cache = new();

    private static Tokenizer For(string language)
    {
        if (!Words.ContainsKey(language)) language = "C++";
        lock (Cache)
        {
            if (Cache.TryGetValue(language, out var t)) return t;
            var w = Words[language];
            // word lookups are case-sensitive ("String" is a type in Java, "string" is not)
            var kind = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var x in w.Builtin.Split(' ', StringSplitOptions.RemoveEmptyEntries)) kind[x] = "builtin";
            foreach (var x in w.Type.Split(' ', StringSplitOptions.RemoveEmptyEntries)) kind[x] = "type";
            foreach (var x in w.Keyword.Split(' ', StringSplitOptions.RemoveEmptyEntries)) kind[x] = "keyword";
            var pat = language == "Python"
                ? string.Join("|", PyComment, PyString, PyDecorator, Num, Word)
                : string.Join("|", new[] { CComment, language is "C++" or "C" or "C#" ? CPreproc : null, CString, Num, Word }.Where(p => p is not null));
            t = new Tokenizer(new Regex(pat, RegexOptions.Compiled), kind);
            Cache[language] = t;
            return t;
        }
    }

    /// <summary>The coloured pieces of the code (plain text between them is not listed).</summary>
    public static List<CodeToken> Tokenize(string? code, string language)
    {
        var list = new List<CodeToken>();
        if (string.IsNullOrEmpty(code)) return list;
        var tk = For(language);
        foreach (Match m in tk.Rx.Matches(code))
        {
            var g = m.Groups;
            if (g["word"].Success)
            {
                var w = g["word"];
                if (tk.Kind.TryGetValue(w.Value, out var k)) list.Add(new CodeToken(w.Index, w.Length, k));
                else if (g["call"].Success) list.Add(new CodeToken(w.Index, w.Length, "function"));
                continue;
            }
            foreach (var n in new[] { "comment", "preproc", "string", "number" })
                if (g[n].Success) { list.Add(new CodeToken(m.Index, m.Length, n)); break; }
        }
        return list;
    }

    /// <summary>Colours per kind, like VS Code Light+ / Dark+ ("#rrggbb").</summary>
    public static IReadOnlyDictionary<string, string> Colors(bool dark) => dark
        ? new Dictionary<string, string> { ["comment"] = "#6A9955", ["string"] = "#CE9178", ["number"] = "#B5CEA8", ["keyword"] = "#569CD6", ["type"] = "#4EC9B0", ["builtin"] = "#DCDCAA", ["function"] = "#DCDCAA", ["preproc"] = "#C586C0", ["plain"] = "#D4D4D4", ["background"] = "#1E1E1E", ["linenumber"] = "#858585" }
        : new Dictionary<string, string> { ["comment"] = "#008000", ["string"] = "#A31515", ["number"] = "#098658", ["keyword"] = "#0000FF", ["type"] = "#267F99", ["builtin"] = "#795E26", ["function"] = "#795E26", ["preproc"] = "#AF00DB", ["plain"] = "#1F1F1F", ["background"] = "#FFFFFF", ["linenumber"] = "#999999" };
}
