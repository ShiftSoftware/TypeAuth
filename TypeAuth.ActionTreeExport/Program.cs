using ShiftSoftware.TypeAuth.ActionTreeExport;

const string Usage = """
    Writes the action trees declared in C# source as JSON and as a TypeScript module, for TypeAuth JS.

    Usage: TypeAuth.ActionTreeExport --source <file or folder> [--source ...] --out <folder> [--tree <class>]... [--define <symbols>]... [--name <file name>]
           TypeAuth.ActionTreeExport @<file with one option and its value on each line>

      --source  A .cs file, or a folder read with its subfolders (bin and obj are skipped).
      --out     Where <name>.json and <name>.ts are written.
      --tree    A root tree to export, by full or simple class name, in the order given. Without it, every class
                marked [ActionTree] that is not nested in another one.
      --define  The symbols the app is built with (its DefineConstants), which decide what #if keeps. Repeat it, or
                separate them with ; or a comma. Without it no symbol is defined, and code that an #if leaves out
                of a tree is reported as a warning.
      --name    The file name without extension. Default: action-trees.
    """;

var sources = new List<string>();
var trees = new List<string>();
var symbols = new List<string>();
string? outDirectory = null;
var name = "action-trees";

if (args.Length == 1 && args[0].StartsWith('@'))
    args = File.ReadAllLines(args[0][1..]).SelectMany(line => line.Split(' ', 2)).ToArray();

for (var i = 0; i < args.Length; i++)
{
    var value = i + 1 < args.Length ? args[i + 1] : null;

    switch (args[i])
    {
        case "--source" when value != null: sources.Add(value); i++; break;
        case "--tree" when value != null: trees.Add(value); i++; break;
        case "--define" when value != null: symbols.AddRange(value.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)); i++; break;
        case "--out" when value != null: outDirectory = value; i++; break;
        case "--name" when value != null: name = value; i++; break;
        default:
            Console.Error.WriteLine(Usage);
            return 2;
    }
}

if (sources.Count == 0 || outDirectory == null)
{
    Console.Error.WriteLine(Usage);
    return 2;
}

var files = new List<string>();

foreach (var source in sources)
{
    if (File.Exists(source))
    {
        files.Add(Path.GetFullPath(source));
    }
    else if (Directory.Exists(source))
    {
        files.AddRange(Directory.EnumerateFiles(source, "*.cs", SearchOption.AllDirectories)
            .Where(file => !Path.GetRelativePath(source, file).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .Select(Path.GetFullPath));
    }
    else
    {
        Console.Error.WriteLine($"No such file or folder: {source}");
        return 2;
    }
}

var export = ActionTreeExporter.Export(files, trees, symbols);

foreach (var warning in export.Warnings)
    Console.Error.WriteLine($"warning: {warning}");

foreach (var error in export.Errors)
    Console.Error.WriteLine($"error: {error}");

if (export.Errors.Count > 0)
    return 1;

Directory.CreateDirectory(outDirectory);
File.WriteAllText(Path.Combine(outDirectory, name + ".json"), export.ToJson());
File.WriteAllText(Path.Combine(outDirectory, name + ".ts"), export.ToTypeScript());

Console.WriteLine($"Exported {export.Trees.Count} action trees from {files.Count} files to {Path.GetFullPath(outDirectory)}.");
return 0;
