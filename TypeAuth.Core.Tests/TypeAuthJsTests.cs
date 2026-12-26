using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;
using ShiftSoftware.TypeAuth.ActionTreeExport;
using ShiftSoftware.TypeAuth.Core;
using ShiftSoftware.TypeAuth.Core.Actions;
using ShiftSoftware.TypeAuth.Shared.ActionTrees;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace ShiftSoftware.TypeAuth.Tests;

[TestClass]
public class TypeAuthJsTests
{
    private sealed record TreeSet(string Name, string[] Sources, Type[] Types);

    private static readonly TreeSet[] Sets =
    {
        new("shared", new[] { "TypeAuth.Shared" }, new[] { typeof(CRMActions), typeof(DataLevel), typeof(SystemActions) }),
        new("merge", new[] { "TypeAuth.Core.Tests/AccessTreeMergeTests.cs" }, new[] { typeof(AccessTreeMergeTests.DirectoryActions), typeof(AccessTreeMergeTests.StorageActions) }),
        new("rules", new[] { "TypeAuth.Core.Tests/TextCombineTests.cs" }, new[] { typeof(TextCombineTests.Rules) }),
        new("app", new[] { "TypeAuth.Core.Tests/DelegatedAdministrationTests.cs" }, new[] { typeof(DelegatedAdministrationTests.App) }),
        new("mixed", new[] { "TypeAuth.Core.Tests/ActionTreeHelperTests.cs" }, new[] { typeof(ActionTreeHelperTests).GetNestedType("MixedMembersTree", BindingFlags.NonPublic)! }),
        new("limits", new[] { "TypeAuth.Core.Tests/TypeAuthJsTests.cs" }, new[] { typeof(LimitActions) }),
    };

    [ActionTree("Limits", "")]
    public class LimitActions
    {
        public readonly static DecimalAction NoLimits = new("No limits");
        public readonly static DecimalAction NoMaximum = new("No maximum", null, 1);
        public readonly static DecimalAction NoMinimum = new("No minimum", maximumAccess: 50.5m);
        public readonly static DecimalAction DefaultLimits = new("Default limits", null, default, default(decimal?));
        public readonly static DecimalAction ZeroMinimum = new("Zero minimum", null, default(decimal), 100);
        public readonly static DynamicDecimalAction RowNoLimits = new("Row no limits");
        public readonly static DynamicDecimalAction RowNoMaximum = new("Row no maximum", null, 1);
    }

    private const string Self = TypeAuthContext.SelfReferenceKey;
    private const string EmptyOrNull = TypeAuthContext.EmptyOrNullKey;

    private static readonly string[] SharedEdgeCases =
    {
        "",
        "   ",
        "null",
        "5",
        "\"x\"",
        "true",
        "[]",
        """["r"]""",
        """["r","w","d","m"]""",
        """{"CRMActions":null}""",
        """{"CRMActions":[]}""",
        """{"CRMActions":[null]}""",
        """{"CRMActions":"55"}""",
        """{"CRMActions":{"Customers":{"x":["r"]}},"SystemActions":{"Login":["m"]}}""",
        """{"CRMActions":{"DecimalDiscount":15.0,"DiscountValue":10,"WorkSchedule":true}}""",
        """{"CRMActions":{"DecimalDiscount":-0.0,"WorkSchedule":-0.0,"DiscountValue":-0}}""",
        """{"CRMActions":{"DecimalDiscount":1e-5,"WorkSchedule":0.0001}}""",
        """{"CRMActions":{"DecimalDiscount":1e16,"WorkSchedule":1e17}}""",
        """{"CRMActions":{"DecimalDiscount":1e17}}""",
        """{"CRMActions":{"DecimalDiscount":12345678901234567890,"WorkSchedule":123456789.123456789}}""",
        """{"CRMActions":{"DecimalDiscount":true}}""",
        """{"CRMActions":{"DecimalDiscount":" 15 "}}""",
        """{"CRMActions":{"DecimalDiscount":"1,000.50"}}""",
        """{"CRMActions":{"DecimalDiscount":"15-"}}""",
        """{"CRMActions":{"DecimalDiscount":"020"}}""",
        """{"CRMActions":{"DecimalDiscount":"0.12345678901234567890123456785"}}""",
        """{"CRMActions":{"DecimalDiscount":"79228162514264337593543950335.5"}}""",
        """{"CRMActions":{"DecimalDiscount":"abc"}}""",
        """{"CRMActions":{"DecimalDiscount":"50.0"}}""",
        """{"CRMActions":{"DecimalDiscount":"50"}}""",
        """{"CRMActions":{"Customers":["R","write"," d ","Maximum"]}}""",
        """{"CRMActions":{"Customers":["1","4"],"Tickets":[2,3.5],"DiscountVouchers":[1.5,true]}}""",
        """{"CRMActions":{"Customers":["r,w"],"Tickets":["r, x"],"DiscountVouchers":["Read, Write, Maximum"]}}""",
        """{"CRMActions":{"Customers":[5,0,-1,"xyz",null,{},[]],"Tickets":["",false]}}""",
        """{"CRMActions":{"Customers":[2147483648,"2147483649",4.4,0.5]}}""",
        """{"CRMActions":[4294967297]}""",
        """{"SystemActions":[9223372036854775808]}""",
        """{"CRMActions":{"Customers":[-2147483649,3e9,"4294967297"],"Tickets":[4294967298]}}""",
        """{"CRMActions":{"DiscountValue":["m"],"WorkSchedule":["r"],"DecimalDiscount":["m"]}}""",
        """{"constructor":["r"],"CRMActions":{"toString":["r"],"hasOwnProperty":["r"]}}""",
        """{"__proto__":["r"],"CRMActions":{"__proto__":{"Customers":["r"]}}}""",
        """{"DataLevel":["r","w","d","m"]}""",
        """{"DataLevel":{"Companies":["r","w"],"DiscountByDepartmentDecimal":["m"],"DiscountByDepartment":["r"]}}""",
        """{"DataLevel":{"Cities":{"_1":["m"],"_2":[],"_shift_software_type_auth_core_self_reference":["m"],"_shift_software_type_auth_core_empty_or_null":["m"]},"Departments":{"_1":["r","w"],"_2":["r","w","d"],"_shift_software_type_auth_core_self_reference":["r"]},"DiscountByDepartmentDecimal":{"_1":"15.5","_2":30,"_shift_software_type_auth_core_self_reference":"40","_3":["m"]},"DiscountByDepartment":{"_1":"10","_shift_software_type_auth_core_self_reference":"20"}}}""",
        """{"DataLevel":{"Countries":{"_1":["r"],"_2":null,"_3":{"x":["r"]},"_4":"r"},"Companies":{},"DiscountByDepartmentDecimal":{"_1":"abc","_2":"7"}}}""",
    };

    [TestMethod]
    public void SharedActionTreesExportAndReloadWithNoLoss()
    {
        var shared = Sets[0];
        var export = Export(shared);

        AssertNoLoss(shared, export.ToJson());

        WriteIfChanged(Path.Combine(JsFixtures, "shared-action-trees.json"), export.ToJson());
        WriteIfChanged(Path.Combine(JsFixtures, "shared-action-trees.ts"), export.ToTypeScript());
    }

    [TestMethod]
    public void TestActionTreesExportWithNoLoss()
    {
        foreach (var set in Sets.Skip(1))
            AssertNoLoss(set, Export(set).ToJson());
    }

    [TestMethod]
    public void ExportKeepsTheCodeTheSymbolsKeep()
    {
        var file = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.cs");

        File.WriteAllText(file, """
            using ShiftSoftware.TypeAuth.Core;
            using ShiftSoftware.TypeAuth.Core.Actions;

            [ActionTree("Conditional", "")]
            public class ConditionalActions
            {
                public readonly static ReadAction Always = new("Always");
            #if SAMPLE
                public readonly static ReadAction Sample = new("Sample");
            #elif OTHER
                public readonly static ReadAction Other = new("Other");
            #else
                public readonly static ReadAction Neither = new("Neither");
            #endif
            }
            """);

        try
        {
            string Actions(ExportedActionTrees export) => string.Join(", ", export.Trees.Single().Items.Select(x => x.Id));

            var withoutSymbols = ActionTreeExporter.Export(new[] { file });
            var name = Path.GetFileName(file);

            Assert.AreEqual("Always, Neither", Actions(withoutSymbols));
            Assert.AreEqual(0, withoutSymbols.Errors.Count);
            CollectionAssert.AreEqual(new[]
            {
                $"ConditionalActions: line 9 is left out of {name}, as #if SAMPLE is false. Pass --define with the symbols the app is built with.",
                $"ConditionalActions: line 11 is left out of {name}, as #elif OTHER is false. Pass --define with the symbols the app is built with.",
            }, withoutSymbols.Warnings);

            foreach (var (symbols, actions) in new[] { ("SAMPLE", "Always, Sample"), ("OTHER", "Always, Other"), ("UNUSED", "Always, Neither") })
            {
                var export = ActionTreeExporter.Export(new[] { file }, symbols: new[] { symbols });

                Assert.AreEqual(actions, Actions(export));
                Assert.AreEqual(0, export.Errors.Count + export.Warnings.Count);
            }

            Assert.AreEqual(1, ActionTreeExporter.Export(new[] { file }, symbols: new[] { "not a symbol" }).Errors.Count);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public void ExportReadsAnActionAMethodReturns()
    {
        var file = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.cs");

        File.WriteAllText(file, """
            using ShiftSoftware.TypeAuth.Core;
            using ShiftSoftware.TypeAuth.Core.Actions;

            [ActionTree("Made", "")]
            public class MadeActions
            {
                public readonly static ReadAction Direct = MakeDirect();
                public readonly static DynamicReadAction Expanded = MakeExpanded();
                public readonly static ReadAction Renamed = MakeRenamed();
                public readonly static ReadAction Either = MakeEither(true);

                private static ReadAction MakeDirect() => new("Direct action");

                private static DynamicReadAction MakeExpanded()
                {
                    var action = new DynamicReadAction("Expanded action");
                    action.Expand(new List<KeyValuePair<string, string>> { new("0", "Zero") });
                    return action;
                }

                private static ReadAction MakeRenamed()
                {
                    var action = new ReadAction("Before");
                    action.Name = "After";
                    return action;
                }

                private static ReadAction MakeEither(bool first)
                {
                    if (first)
                        return new("First");
                    return new("Second");
                }
            }
            """);

        try
        {
            var export = ActionTreeExporter.Export(new[] { file });

            CollectionAssert.AreEqual(new[] { "Direct action", "Expanded action" }, export.Trees.Single().Items.Select(x => x.Name).ToList());
            CollectionAssert.AreEqual(new[]
            {
                "MadeActions.Renamed: initialize the field with new ...Action(...) so that it can be read.",
                "MadeActions.Either: initialize the field with new ...Action(...) so that it can be read.",
            }, export.Errors);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public void ExportReadsATreeOnceWhereverItIsNested()
    {
        var export = ExportSource("""
            [ActionTree("Outer", "")]
            public class Outer
            {
                public class Unmarked
                {
                    [ActionTree("Deep", "")]
                    public class Deep { public readonly static ReadAction One = new("One"); }
                }

                internal class Hidden
                {
                    [ActionTree("Own", "")]
                    public class Own { public readonly static ReadAction Two = new("Two"); }
                }
            }
            """);

        CollectionAssert.AreEqual(new[] { "Outer", "Own" }, export.Trees.Select(x => x.Path).ToList());
        CollectionAssert.AreEqual(new[] { "Outer.Unmarked" }, export.Trees[0].Items.Select(x => x.Path).ToList());
        Assert.AreEqual(0, export.Errors.Count + export.Warnings.Count);
    }

    [TestMethod]
    public void ANewActionChangesNoOtherLineOfTheTypeScript()
    {
        string[] Lines(string newAction) => ExportSource($$"""
            [ActionTree("Sales", "")]
            public class Sales
            {
                public readonly static ReadAction First = new("First");
                {{newAction}}
                public readonly static ReadAction Last = new("Last");

                [ActionTree("Reports", "")]
                public class Reports { public readonly static ReadAction Last = new("Last"); }
            }
            """).ToTypeScript().Split('\n');

        var before = Lines("");
        var after = Lines("public readonly static ReadAction Added = new(\"Added\");").ToList();

        Assert.AreEqual(3, after.RemoveAll(x => x.Contains("Added")));
        CollectionAssert.AreEqual(before, after);
    }

    [TestMethod]
    [DataRow("One = new(\"After\");")]
    [DataRow("One.Name = \"After\";")]
    [DataRow("Change();")]
    [DataRow("(One, Two) = (Two, One);")]
    [DataRow("Inner.Three = new(\"After\");")]
    [DataRow("Rows.Expand(Build());")]
    [DataRow("(Rows = new(\"After\")).Expand(new List<KeyValuePair<string, string>>());")]
    [DataRow("Rows.Expand(new List<KeyValuePair<string, string>>(), (One = Two) == null);")]
    public void ExportRefusesAStaticConstructorThatCanChangeAnAction(string statement)
    {
        var export = ExportSource($$"""
            [ActionTree("Late", "")]
            public class LateActions
            {
                public static ReadAction One = new("One");
                public static ReadAction Two = new("Two");
                static LateActions() { {{statement}} }
                public static DynamicReadAction Rows = new("Rows");
                private static void Change() => One = new("After");
                private static List<KeyValuePair<string, string>> Build() { Change(); return new(); }
                public class Inner { public static ReadAction Three = new("Three"); }
            }
            """);

        StringAssert.StartsWith(export.Errors.Single(), "LateActions: its static constructor");
    }

    [TestMethod]
    [DataRow("{ Rows.Expand(new List<KeyValuePair<string, string>> { new(\"0\", \"Zero\") }, addSelf: true); }")]
    [DataRow("=> Rows.Expand(new List<KeyValuePair<string, string>>());")]
    public void ExportReadsATreeWhoseStaticConstructorOnlyNamesRows(string body)
    {
        var export = ExportSource($$"""
            [ActionTree("Named", "")]
            public class NamedActions
            {
                public readonly static DynamicReadAction Rows = new("Rows");
                static NamedActions() {{body}}
            }
            """);

        Assert.AreEqual(0, export.Errors.Count);
        Assert.AreEqual("NamedActions.Rows", export.Trees.Single().Items.Single().Path);
    }

    [TestMethod]
    public void ExportRefusesAFieldOfATypeItCannotSee()
    {
        var export = ExportSource("""
            [ActionTree("Far", "")]
            public class FarActions
            {
                public readonly static ReadAction One = new("One");
                public readonly static ActionOfAnotherPackage Two = new("Two");
                private readonly static OtherThing Three = new();
            }
            """);

        StringAssert.StartsWith(export.Errors.Single(), "FarActions.Two: the type ActionOfAnotherPackage");
    }

    [TestMethod]
    public void ExportLeavesOutATreeThatIsNotPublic()
    {
        var export = ExportSource("""
            [ActionTree("A", "")]
            public class A { [ActionTree("Draft", "")] internal class Draft { } }

            [ActionTree("B", "")]
            public class B { [ActionTree("Draft", "")] internal class Draft { } }
            """);

        CollectionAssert.AreEqual(new[] { "A", "B" }, export.Trees.Select(x => x.Path).ToList());
        Assert.AreEqual(0, export.Errors.Count);
    }

    private static ExportedActionTrees ExportSource(string source)
    {
        var file = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.cs");
        File.WriteAllText(file, "using ShiftSoftware.TypeAuth.Core;\nusing ShiftSoftware.TypeAuth.Core.Actions;\n" + source);

        try
        {
            return ActionTreeExporter.Export(new[] { file });
        }
        finally
        {
            File.Delete(file);
        }
    }

    [TestMethod]
    public void ABuildExportsTheTreesOfTheProject()
    {
        var folder = Directory.CreateTempSubdirectory("TypeAuth export ").FullName;
        var project = Path.Combine(folder, "Trees", "Trees.csproj");
        var exported = Path.Combine(folder, "app", "generated", "action-trees.json");

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(project)!);

            File.WriteAllText(project, $"""
                <Project Sdk="Microsoft.NET.Sdk">
                    <PropertyGroup>
                        <TargetFramework>net11.0</TargetFramework>
                        <DefineConstants>$(DefineConstants);SAMPLE</DefineConstants>
                        <TypeAuthExportFolder>../app/generated</TypeAuthExportFolder>
                        <TypeAuthExportTool>{typeof(ActionTreeExporter).Assembly.Location}</TypeAuthExportTool>
                    </PropertyGroup>
                    <ItemGroup>
                        <Reference Include="{typeof(ActionBase).Assembly.Location}" />
                    </ItemGroup>
                    <Import Project="{Path.Combine(Root, "TypeAuth.ActionTreeExport", "ShiftSoftware.TypeAuth.ActionTreeExport.targets")}" />
                </Project>
                """);

            string Source(string action) => $$"""
                using ShiftSoftware.TypeAuth.Core;
                using ShiftSoftware.TypeAuth.Core.Actions;

                [ActionTree("Built", "")]
                public class BuiltActions
                {
                #if SAMPLE
                    public readonly static ReadAction Sample = {{action}};
                #endif
                }
                """;

            File.WriteAllText(Path.Combine(folder, "Trees", "Trees.cs"), Source("new(\"First\")"));
            var (exitCode, output) = Build(project);

            Assert.AreEqual(0, exitCode, output);
            StringAssert.Contains(File.ReadAllText(exported), "\"path\": \"BuiltActions.Sample\"");
            Assert.IsTrue(File.Exists(Path.ChangeExtension(exported, ".ts")));

            File.WriteAllText(Path.Combine(folder, "Trees", "Trees.cs"), Source("System.Environment.Is64BitProcess ? new(\"A\") : new(\"B\")"));
            (exitCode, output) = Build(project);

            Assert.AreNotEqual(0, exitCode, output);
            StringAssert.Contains(output, "BuiltActions.Sample: initialize the field with new");
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    private static (int ExitCode, string Output) Build(string project)
    {
        using var process = Process.Start(new ProcessStartInfo("dotnet", new[] { "build", project, "--nologo", "--disable-build-servers" }) { RedirectStandardOutput = true })!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        return (process.ExitCode, output);
    }

    [TestMethod]
    public void WriteTheAnswersTypeAuthJsMustGive()
    {
        var cases = Cases().Select(x => WriteCase(x.Set, x.Name, x.Trees)).ToList();

        var sb = new StringBuilder();
        sb.Append("{\n");
        sb.Append("  \"about\": \"Written by TypeAuth.Core.Tests (TypeAuthJsTests): what TypeAuthContext answers for each case. Do not edit.\",\n");
        sb.Append("  \"actionTrees\": {\n");
        sb.Append(string.Join(",\n", Sets.Select(set => $"    \"{set.Name}\": {Compact(Export(set).ToJson())}")));
        sb.Append("\n  },\n");
        sb.Append("  \"cases\": [\n");
        sb.Append(string.Join(",\n", cases.Select(x => "    " + x)));
        sb.Append("\n  ]\n}\n");

        WriteIfChanged(Path.Combine(JsFixtures, "checks.json"), sb.ToString());
    }

    private static IEnumerable<(TreeSet Set, string Name, string[] Trees)> Cases()
    {
        var singles = new List<(TreeSet Set, string Name, string Tree)>();

        foreach (var field in typeof(AccessTreeFiles).GetFields(BindingFlags.Public | BindingFlags.Static))
            singles.Add((Sets[0], $"AccessTreeFiles.{field.Name}", (string)field.GetValue(null)!));

        foreach (var (file, json) in HarvestAccessTrees())
        {
            var set = SetOf(json);

            if (set != null)
                singles.Add((set, file, json));
        }

        foreach (var json in SharedEdgeCases)
            singles.Add((Sets[0], "edge case", json));

        singles.Add((Sets[4], "mixed members", """{"MixedMembersTree":["r","w","d","m"]}"""));

        foreach (var json in new[]
        {
            "{}",
            """{"LimitActions":["r","w","d","m"]}""",
            """{"LimitActions":{"NoLimits":"15.5","NoMaximum":"0.5","NoMinimum":"60","DefaultLimits":7,"RowNoLimits":{"1":"3","2":["m"]},"RowNoMaximum":{"1":"3","2":["m"]}}}""",
            """{"LimitActions":{"NoLimits":["m"],"NoMaximum":["m"],"NoMinimum":["r"],"RowNoLimits":["m"],"RowNoMaximum":"9"}}""",
        })
            singles.Add((Sets[5], "limits left out", json));

        singles = singles.GroupBy(x => (x.Set.Name, x.Tree)).Select(x => x.First()).ToList();

        foreach (var single in singles)
            yield return (single.Set, single.Name, new[] { single.Tree });

        foreach (var set in Sets)
        {
            var valid = singles.Where(x => x.Set == set && Builds(set, x.Tree)).ToList();

            for (var i = 0; i + 1 < valid.Count; i++)
                yield return (set, $"{valid[i].Name} + {valid[i + 1].Name}", new[] { valid[i].Tree, valid[i + 1].Tree });

            if (valid.Count > 2)
                yield return (set, $"all {valid.Count} trees of {set.Name}", valid.Select(x => x.Tree).ToArray());
        }

        yield return (Sets[0], "CRMAgent + Affiliates", new[] { AccessTreeFiles.CRMAgent, AccessTreeFiles.Affiliates });
        yield return (Sets[0], "SalesAdmin + SuperAdmin", new[] { AccessTreeFiles.SalesAdmin, AccessTreeFiles.SuperAdmin });

        var rules = Sets[2];
        var values = new Dictionary<string, string[]>
        {
            ["MaxDecimal"] = new[] { "20", "90", "50", "10" },
            ["Pick"] = new[] { "20", "90", "50", "10" },
            ["Union"] = new[] { "a", "a|b", "b", "c|a" },
            ["Paths"] = new[] { "/x", "/x/y|/z", "/x/y", "/z" },
        };

        foreach (var (rule, list) in values)
        {
            foreach (var row in new[] { false, true })
            {
                var trees = list.Select(value => JsonSerializer.Serialize(new Dictionary<string, object>
                {
                    ["Rules"] = new Dictionary<string, object> { [row ? "Row" + rule : rule] = row ? new Dictionary<string, string> { ["1"] = value } : value },
                })).ToArray();

                yield return (rules, $"{rule}{(row ? " rows" : "")}: {string.Join(", ", list)}", trees);
            }
        }
    }

    private static string WriteCase(TreeSet set, string name, string[] trees)
    {
        TypeAuthContext context;

        try
        {
            context = new TypeAuthContext(trees.ToList(), set.Types);
        }
        catch (Exception e)
        {
            return JsonSerializer.Serialize(new { name, actionTrees = set.Name, accessTrees = trees, throws = e.GetType().Name }, JsonOptions);
        }

        var checks = new List<object?[]>();
        var parsed = trees.Select(Parse).ToList();
        var selfListed = trees.Any(x => x.Contains(Self, StringComparison.Ordinal));

        foreach (var action in Actions(context.ActionTree))
        {
            var dynamic = action is DynamicAction;
            var rows = dynamic ? RowIds(parsed, action.Path!).Append("unlisted").Prepend(null).ToList() : new List<string?> { null };

            IEnumerable<(string? Id, string[] SelfId)> Calls()
            {
                foreach (var id in rows)
                {
                    yield return (id, Array.Empty<string>());

                    if (dynamic && selfListed)
                        yield return (id, id == null ? new[] { "other" } : new[] { "other", id });
                }
            }

            foreach (var (id, selfId) in Calls())
            {
                var granted = string.Concat(new[] { Access.Read, Access.Write, Access.Delete, Access.Maximum }
                    .Where(access => dynamic ? context.Can(action, access, id, selfId) : context.Can(action, access))
                    .Select(AccessLetter));

                checks.Add(new object?[] { "can", action.Path, id, selfId, granted });
            }

            if (action is DynamicAction dynamicAction)
            {
                foreach (var selfId in selfListed ? new[] { Array.Empty<string>(), new[] { "other", "self" } } : new[] { Array.Empty<string>() })
                    checks.Add(new object?[] { "items", action.Path, null, selfId, Items(context, dynamicAction, selfId) });
            }

            if (action is not ITextAccessProperties text)
                continue;

            var candidates = Candidates(parsed, action, text).ToList();

            foreach (var (id, selfId) in Calls())
            {
                checks.Add(new object?[] { "value", action.Path, id, selfId, Answer(() => Value(context, action, id, selfId)) });
                checks.Add(new object?[] { "covers", action.Path, id, selfId, candidates.Select(candidate => new[] { candidate, Answer(() => Covers(context, action, candidate, id, selfId)) }).ToList() });
            }
        }

        return JsonSerializer.Serialize(new { name, actionTrees = set.Name, accessTrees = trees, checks }, JsonOptions);
    }

    private static Dictionary<string, object> Items(TypeAuthContext context, DynamicAction action, string[] selfId)
    {
        static object Listed(AccessibleItemsResult items) => items.WildCard ? "*" : items.AccessibleIds;

        var byAccess = context.GetAccessibleItemsByAccess(action, selfId);

        var items = new[] { Access.Read, Access.Write, Access.Delete, Access.Maximum }.ToDictionary(AccessLetter, access => Listed(byAccess.For(access)));
        items["wm"] = Listed(context.GetAccessibleItems(action, x => x is Access.Write or Access.Maximum, selfId));

        return items;
    }

    private static object? Answer(Func<object?> check)
    {
        try
        {
            return check();
        }
        catch (Exception e)
        {
            return new { throws = e.GetType().Name };
        }
    }

    private static object? Value(TypeAuthContext context, ActionBase action, string? id, string[] selfId) => action switch
    {
        DecimalAction x => context.AccessValue(x)?.ToString(CultureInfo.InvariantCulture),
        TextAction x => context.AccessValue(x),
        DynamicDecimalAction x => context.AccessValue(x, id, selfId)?.ToString(CultureInfo.InvariantCulture),
        DynamicTextAction x => context.AccessValue(x, id, selfId),
        _ => throw new InvalidOperationException(action.Path),
    };

    private static bool Covers(TypeAuthContext context, ActionBase action, string? value, string? id, string[] selfId) => action switch
    {
        TextAction x => context.Covers(x, value),
        DynamicTextAction x => context.Covers(x, value, id, selfId),
        _ => throw new InvalidOperationException(action.Path),
    };

    private static IEnumerable<string?> Candidates(List<JToken?> trees, ActionBase action, ITextAccessProperties text)
    {
        var held = trees.SelectMany(tree => ValuesAt(Locate(tree, action.Path!), action is DynamicAction)).ToList();
        var (rule, separator) = RuleOf(text.Combine);

        var candidates = new List<string?> { null, text.MinimumAccess, text.MaximumAccess };
        candidates.AddRange(held);

        if (separator != null)
            candidates.AddRange(held.SelectMany(x => x.Split(separator)));

        candidates.AddRange(rule switch
        {
            "maxDecimal" => new[] { "-1", "0", "10", "15", "15.0", "20", "50", "90", "100", "101", "abc" },
            "pick" => new[] { "0", "5", "10", "50", "100", "abc" },
            _ => new[] { "zzz", "a", "a|b", "/x/y", "/z" },
        });

        return candidates.Distinct();
    }

    private static IEnumerable<string> ValuesAt(JToken? token, bool rows)
    {
        if (rows && token is JObject rowsObject)
            return rowsObject.Properties().SelectMany(x => ValuesAt(x.Value, false));

        return token is JValue { Value: not null } value ? new[] { Convert.ToString(value.Value, CultureInfo.InvariantCulture)! } : Array.Empty<string>();
    }

    private static IEnumerable<string> RowIds(List<JToken?> trees, string path) =>
        trees.Select(tree => Locate(tree, path)).OfType<JObject>().SelectMany(x => x.Properties().Select(p => p.Name)).Distinct();

    private static JToken? Locate(JToken? tree, string path)
    {
        foreach (var segment in path.Split('.'))
            tree = tree is JObject o ? o[segment] : null;

        return tree;
    }

    private static JToken? Parse(string tree)
    {
        try
        {
            return Newtonsoft.Json.JsonConvert.DeserializeObject(tree) as JToken;
        }
        catch
        {
            return null;
        }
    }

    private static bool Builds(TreeSet set, string tree)
    {
        try
        {
            _ = new TypeAuthContext(tree, set.Types);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string AccessLetter(Access access) => access switch
    {
        Access.Read => "r",
        Access.Write => "w",
        Access.Delete => "d",
        _ => "m",
    };

    private static IEnumerable<ActionBase> Actions(ActionTreeNode node)
    {
        foreach (var child in node.ActionTreeItems.Where(x => !x.IsADynamicSubItem))
        {
            if (child.Action != null)
                yield return child.Action;

            foreach (var action in Actions(child))
                yield return action;
        }
    }

    private static IEnumerable<(string File, string Json)> HarvestAccessTrees()
    {
        var folder = Path.Combine(Root, "TypeAuth.Core.Tests");

        var files = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(file => !IsBuildOutput(folder, file) && Path.GetFileName(file) != "TypeAuthJsTests.cs")
            .OrderBy(x => x, StringComparer.Ordinal);

        foreach (var file in files)
        {
            var root = CSharpSyntaxTree.ParseText(File.ReadAllText(file)).GetRoot();

            foreach (var token in root.DescendantTokens())
            {
                if (!token.IsKind(SyntaxKind.StringLiteralToken) && !token.IsKind(SyntaxKind.SingleLineRawStringLiteralToken) && !token.IsKind(SyntaxKind.MultiLineRawStringLiteralToken))
                    continue;

                var text = token.ValueText.Trim();

                if ((text.StartsWith('{') || text.StartsWith('[')) && IsStrictJson(text))
                    yield return (Path.GetRelativePath(folder, file).Replace('\\', '/'), token.ValueText);
            }
        }
    }

    private static TreeSet? SetOf(string json)
    {
        using var document = JsonDocument.Parse(json);

        if (document.RootElement.ValueKind != JsonValueKind.Object)
            return Sets[0];

        var keys = document.RootElement.EnumerateObject().Select(x => x.Name).ToList();

        if (keys.Count == 0)
            return Sets[0];

        return Sets.FirstOrDefault(set => keys.All(key => set.Types.Any(type => type.Name == key)));
    }

    private static bool IsStrictJson(string text)
    {
        try
        {
            using var _ = JsonDocument.Parse(text);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static ExportedActionTrees Export(TreeSet set)
    {
        var files = set.Sources.SelectMany(source =>
        {
            var path = Path.Combine(Root, source);

            return File.Exists(path)
                ? new[] { path }
                : Directory.EnumerateFiles(path, "*.cs", SearchOption.AllDirectories).Where(file => !IsBuildOutput(path, file));
        });

        var export = ActionTreeExporter.Export(files.ToList(), set.Types.Select(x => x.FullName!.Replace('+', '.')).ToList());

        Assert.AreEqual(0, export.Errors.Count, string.Join(Environment.NewLine, export.Errors));
        Assert.AreEqual(0, export.Warnings.Count, string.Join(Environment.NewLine, export.Warnings));

        return export;
    }

    private static void AssertNoLoss(TreeSet set, string json)
    {
        using var document = JsonDocument.Parse(json);

        Assert.AreEqual(1, document.RootElement.GetProperty("format").GetInt32());
        AssertSameItems(new TypeAuthContext("{}", set.Types).ActionTree, document.RootElement.GetProperty("trees"));
    }

    private static void AssertSameItems(ActionTreeNode node, JsonElement items)
    {
        var children = node.ActionTreeItems.Where(x => !x.IsADynamicSubItem).ToList();

        Assert.AreEqual(children.Count, items.GetArrayLength(), node.Path ?? "the root");

        for (var i = 0; i < children.Count; i++)
            AssertSameNode(children[i], items[i]);
    }

    private static void AssertSameNode(ActionTreeNode node, JsonElement exported)
    {
        var path = node.Path!;
        var expected = new Dictionary<string, object?>
        {
            ["kind"] = node.Action == null ? "tree" : "action",
            ["id"] = node.ID,
            ["path"] = node.Path,
            ["name"] = node.DisplayName,
            ["description"] = node.DisplayDescription,
        };

        if (node.Action is { } action)
        {
            expected["type"] = action.Type switch
            {
                ActionType.Read => "read",
                ActionType.ReadWrite => "readWrite",
                ActionType.ReadWriteDelete => "readWriteDelete",
                ActionType.Boolean => "boolean",
                _ => "text",
            };
            expected["dynamic"] = action is DynamicAction;

            if (action is ITextAccessProperties text)
            {
                var (rule, separator) = RuleOf(text.Combine);

                expected["decimal"] = action is DecimalAction or DynamicDecimalAction;
                expected["minimum"] = text.MinimumAccess;
                expected["maximum"] = text.MaximumAccess;
                expected["combine"] = separator == null ? JsonSerializer.Serialize(new { rule }, JsonOptions) : JsonSerializer.Serialize(new { rule, separator }, JsonOptions);
            }
        }
        else
        {
            expected["items"] = null;
        }

        CollectionAssert.AreEquivalent(expected.Keys.ToList(), exported.EnumerateObject().Select(x => x.Name).ToList(), path);

        foreach (var (key, value) in expected)
        {
            var actual = exported.GetProperty(key);

            switch (key)
            {
                case "items":
                    AssertSameItems(node, actual);
                    break;
                case "combine":
                    Assert.AreEqual(value, Compact(actual.GetRawText()), $"{path} {key}");
                    break;
                case "dynamic" or "decimal":
                    Assert.AreEqual(value, actual.GetBoolean(), $"{path} {key}");
                    break;
                default:
                    Assert.AreEqual(value, actual.ValueKind == JsonValueKind.Null ? null : actual.GetString(), $"{path} {key}");
                    break;
            }
        }
    }

    private static (string Rule, string? Separator) RuleOf(TextCombine combine)
    {
        if (ReferenceEquals(combine, TextCombine.MaxDecimal))
            return ("maxDecimal", null);

        if (combine.Winner != null)
            return ("pick", null);

        var separator = (string)typeof(TextCombine).GetField("separator", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(combine)!;
        var covers = (Delegate)typeof(TextCombine).GetField("covers", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(combine)!;

        // UnionList's equality is a lambda of TextCombine itself; List's is the host's.
        var declaring = covers.Method.DeclaringType;
        var union = declaring == typeof(TextCombine) || declaring?.DeclaringType == typeof(TextCombine);

        return (union ? "unionList" : "list", separator);
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static string Compact(string json) => JsonSerializer.Serialize(JsonDocument.Parse(json).RootElement, JsonOptions);

    private static bool IsBuildOutput(string folder, string file) =>
        Path.GetRelativePath(folder, file).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(part => part is "bin" or "obj");

    private static void WriteIfChanged(string path, string content)
    {
        if (File.Exists(path) && File.ReadAllText(path) == content)
            return;

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    private static string JsFixtures => Path.Combine(Root, "clients", "javascript", "test", "fixtures");

    private static string Root
    {
        get
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
            {
                if (Directory.Exists(Path.Combine(directory.FullName, "TypeAuth.Shared")) && Directory.Exists(Path.Combine(directory.FullName, "clients")))
                    return directory.FullName;
            }

            throw new InvalidOperationException("The TypeAuth repository is not above " + AppContext.BaseDirectory);
        }
    }
}
