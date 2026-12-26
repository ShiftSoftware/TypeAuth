using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using ShiftSoftware.TypeAuth.Core.Actions;

namespace ShiftSoftware.TypeAuth.ActionTreeExport;

public static class ActionTreeExporter
{
    private const string ActionsNamespace = "ShiftSoftware.TypeAuth.Core.Actions.";

    private static readonly Dictionary<string, (string Type, bool Dynamic, bool Decimal)> ActionClasses = new()
    {
        [ActionsNamespace + "ReadAction"] = ("read", false, false),
        [ActionsNamespace + "ReadWriteAction"] = ("readWrite", false, false),
        [ActionsNamespace + "ReadWriteDeleteAction"] = ("readWriteDelete", false, false),
        [ActionsNamespace + "BooleanAction"] = ("boolean", false, false),
        [ActionsNamespace + "TextAction"] = ("text", false, false),
        [ActionsNamespace + "DecimalAction"] = ("text", false, true),
        [ActionsNamespace + "DynamicReadAction"] = ("read", true, false),
        [ActionsNamespace + "DynamicReadWriteAction"] = ("readWrite", true, false),
        [ActionsNamespace + "DynamicReadWriteDeleteAction"] = ("readWriteDelete", true, false),
        [ActionsNamespace + "DynamicBooleanAction"] = ("boolean", true, false),
        [ActionsNamespace + "DynamicTextAction"] = ("text", true, false),
        [ActionsNamespace + "DynamicDecimalAction"] = ("text", true, true),
    };

    // An SDK project's implicit usings live in obj/, which is not read.
    private const string ImplicitUsings = "global using System; global using System.Collections.Generic; global using System.IO; global using System.Linq; global using System.Net.Http; global using System.Threading; global using System.Threading.Tasks;";

    // Windows and Linux write the same order: \ and / sort differently.
    private static string FileOrder(string path) => path.Replace('\\', '/');

    public static ExportedActionTrees Export(IEnumerable<string> sourceFiles, IReadOnlyList<string>? treeNames = null, IEnumerable<string>? symbols = null)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: symbols);

        var syntaxTrees = sourceFiles
            .OrderBy(FileOrder, StringComparer.Ordinal)
            .Select(file => CSharpSyntaxTree.ParseText(File.ReadAllText(file), parseOptions, file))
            .Append(CSharpSyntaxTree.ParseText(ImplicitUsings, parseOptions, "ImplicitUsings.cs"))
            .ToList();

        var runtimeDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)!;

        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => string.Equals(Path.GetDirectoryName(path), runtimeDirectory, StringComparison.OrdinalIgnoreCase))
            .Append(typeof(ActionBase).Assembly.Location)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => MetadataReference.CreateFromFile(path));

        var compilation = CSharpCompilation.Create(
            "ActionTreeExport",
            syntaxTrees,
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var export = new Reader(compilation).Read(treeNames);

        export.Errors.AddRange(parseOptions.Errors.Select(x => x.GetMessage(CultureInfo.InvariantCulture)));

        return export;
    }

    private sealed class Reader
    {
        private readonly CSharpCompilation compilation;
        private readonly INamedTypeSymbol actionTreeAttribute;
        private readonly INamedTypeSymbol actionBase;
        private readonly INamedTypeSymbol textCombine;
        private readonly ExportedActionTrees export = new();

        public Reader(CSharpCompilation compilation)
        {
            this.compilation = compilation;
            actionTreeAttribute = compilation.GetTypeByMetadataName("ShiftSoftware.TypeAuth.Core.ActionTree")!;
            actionBase = compilation.GetTypeByMetadataName(ActionsNamespace + "ActionBase")!;
            textCombine = compilation.GetTypeByMetadataName(ActionsNamespace + "TextCombine")!;
        }

        public ExportedActionTrees Read(IReadOnlyList<string>? treeNames)
        {
            var sourceTypes = AllTypes(compilation.Assembly.GlobalNamespace).ToList();
            var roots = new List<INamedTypeSymbol>();

            if (treeNames is { Count: > 0 })
            {
                foreach (var name in treeNames)
                {
                    var matches = sourceTypes.Where(x => x.ToDisplayString() == name || x.MetadataName == name).ToList();

                    if (matches.Count == 1)
                        roots.Add(matches[0]);
                    else
                        export.Errors.Add(matches.Count == 0 ? $"{name}: no such class in the sources." : $"{name}: {matches.Count} classes have that name; give the full name.");
                }
            }
            else
            {
                roots.AddRange(sourceTypes
                    .Where(x => IsActionTree(x) && !IsActionTree(x.ContainingType) && !IsPartOfATree(x))
                    .OrderBy(x => FileOrder(x.Locations[0].SourceTree!.FilePath), StringComparer.Ordinal)
                    .ThenBy(x => x.Locations[0].SourceSpan.Start));
            }

            foreach (var root in roots)
            {
                if (root.MetadataName == "actionTrees")
                    export.Errors.Add($"{root.ToDisplayString()}: a root tree can't be called actionTrees, the name the TypeScript module exports the document as.");

                export.Trees.Add(ReadTree(root, null));
                WarnOfCodeLeftOut(root);
            }

            foreach (var group in export.Trees.GroupBy(x => x.Id).Where(x => x.Count() > 1))
                export.Errors.Add($"{group.Key}: {group.Count()} root trees have this path.");

            return export;
        }

        private ExportedTree ReadTree(INamedTypeSymbol type, string? parentPath)
        {
            var path = parentPath == null ? type.MetadataName : $"{parentPath}.{type.MetadataName}";
            var tree = new ExportedTree { Id = type.MetadataName, Path = path };

            var attribute = type.GetAttributes().FirstOrDefault(x => InheritsFrom(x.AttributeClass, actionTreeAttribute));

            if (attribute != null)
            {
                var parameters = attribute.AttributeConstructor?.Parameters ?? ImmutableArray<IParameterSymbol>.Empty;

                for (var i = 0; i < parameters.Length && i < attribute.ConstructorArguments.Length; i++)
                {
                    if (parameters[i].Name == "name")
                        tree.Name = attribute.ConstructorArguments[i].Value as string;
                    else if (parameters[i].Name == "description")
                        tree.Description = attribute.ConstructorArguments[i].Value as string;
                }

                foreach (var named in attribute.NamedArguments)
                {
                    if (named.Key == "Name")
                        tree.Name = named.Value.Value as string;
                    else if (named.Key == "Description")
                        tree.Description = named.Value.Value as string;
                }
            }

            if (ChangesActionsInAStaticConstructor(type))
                export.Errors.Add($"{path}: its static constructor does more than call Expand on an action, so the actions can't be read. Set them in the fields' initializers.");

            foreach (var nested in type.GetTypeMembers().Where(x => x.DeclaredAccessibility == Accessibility.Public))
                tree.Items.Add(ReadTree(nested, path));

            var fields = type.GetMembers()
                .OfType<IFieldSymbol>()
                .Where(x => x.IsStatic && !x.IsConst && !x.IsImplicitlyDeclared && x.DeclaredAccessibility == Accessibility.Public);

            foreach (var field in fields)
            {
                if (field.Type.TypeKind == TypeKind.Error)
                    export.Errors.Add($"{path}.{field.Name}: the type {field.Type.ToDisplayString()} is not in the sources, so it can't be told whether this is an action. Add its source, or make the field not public.");

                if (!InheritsFrom(field.Type, actionBase))
                    continue;

                var action = ReadField(field, path);

                if (action != null)
                    tree.Items.Add(action);
            }

            return tree;
        }

        private ExportedAction? ReadField(IFieldSymbol field, string parentPath)
        {
            var path = $"{parentPath}.{field.Name}";
            var declarator = field.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() as VariableDeclaratorSyntax;

            if (declarator?.Initializer == null)
                return Error($"{path}: give the field an initializer (new ...Action(...)) so that it can be read.");

            var model = compilation.GetSemanticModel(declarator.SyntaxTree);
            var value = Unwrap(model.GetOperation(declarator.Initializer.Value));

            if (value is IInvocationOperation { TargetMethod.IsStatic: true } call)
                value = ReturnedBy(call.TargetMethod) ?? value;

            // A field that holds null is no action to TypeAuthContext either.
            if (value.ConstantValue is { HasValue: true, Value: null })
                return null;

            if (value is not IObjectCreationOperation creation || creation.Type is null)
                return Error($"{path}: initialize the field with new ...Action(...) so that it can be read.");

            if (!ActionClasses.TryGetValue(creation.Type.ToDisplayString(), out var kind))
                return Error($"{path}: {creation.Type.ToDisplayString()} is not one of TypeAuth's action classes, and a class of its own can't be read.");

            var action = new ExportedAction { Id = field.Name, Path = path, Type = kind.Type, Dynamic = kind.Dynamic, Decimal = kind.Decimal };

            if (kind.Decimal)
                action.Combine = new ExportedCombine("maxDecimal", null);

            foreach (var argument in creation.Arguments)
                Assign(action, argument.Parameter?.Name, argument.Value);

            if (creation.Initializer != null)
            {
                foreach (var initializer in creation.Initializer.Initializers)
                {
                    if (initializer is ISimpleAssignmentOperation { Target: IPropertyReferenceOperation property } assignment &&
                        property.Property.Name is "Name" or "Description" or "MinimumAccess" or "MaximumAccess")
                        Assign(action, ParameterName(property.Property.Name), assignment.Value);
                    else
                        export.Errors.Add($"{path}: only Name, Description, MinimumAccess and MaximumAccess can be set in the initializer.");
                }
            }

            if (action.IsText && action.Combine == null)
                export.Errors.Add($"{path}: the TextCombine can't be read. Pass TextCombine.Pick, List, UnionList or MaxDecimal, or a static field or property set to one.");

            return action;
        }

        private IOperation? ReturnedBy(IMethodSymbol method)
        {
            if (method.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not MethodDeclarationSyntax syntax)
                return null;

            var operations = compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax)?.Descendants().ToList() ?? new();
            var returns = operations.OfType<IReturnOperation>().ToList();

            if (returns.Count != 1 || returns[0].ReturnedValue == null)
                return null;

            var value = Unwrap(returns[0].ReturnedValue);

            if (value is not ILocalReferenceOperation returned)
                return value;

            // Expand only names rows for the access editor. Any other use could change the action.
            var onlyExpanded = operations.OfType<ILocalReferenceOperation>()
                .Where(x => x != returned && SymbolEqualityComparer.Default.Equals(x.Local, returned.Local))
                .All(x => x.Parent is IInvocationOperation { TargetMethod.Name: "Expand" } call && call.Instance == x);

            var declared = operations.OfType<IVariableDeclaratorOperation>().FirstOrDefault(x => SymbolEqualityComparer.Default.Equals(x.Symbol, returned.Local));

            return onlyExpanded && declared?.GetVariableInitializer() is { } initializer ? Unwrap(initializer.Value) : null;
        }

        private void Assign(ExportedAction action, string? parameter, IOperation value)
        {
            switch (parameter)
            {
                case "name":
                    action.Name = ReadText(value, action.Path, "name");
                    break;
                case "description":
                    action.Description = ReadText(value, action.Path, "description");
                    break;
                case "minimumAccess" when action.IsText:
                    action.Minimum = ReadValue(value, action, "minimum access");
                    break;
                case "maximumAccess" when action.IsText:
                    action.Maximum = ReadValue(value, action, "maximum access");
                    break;
                case "combine" when action.IsText && !action.Decimal:
                    action.Combine = ReadCombine(value, 0);
                    break;
            }
        }

        private string? ReadText(IOperation value, string path, string what)
        {
            var constant = Unwrap(value).ConstantValue;

            if (constant.HasValue)
                return constant.Value as string;

            export.Warnings.Add($"{path}: the {what} is not a constant and is exported as null.");
            return null;
        }

        private string? ReadValue(IOperation value, ExportedAction action, string what)
        {
            var operation = Unwrap(value);

            // A decimal? limit that the source leaves out. Roslyn gives it no constant value.
            if (operation is IDefaultValueOperation { Type.OriginalDefinition.SpecialType: SpecialType.System_Nullable_T })
                return null;

            var constant = operation.ConstantValue;

            if (!constant.HasValue)
            {
                export.Errors.Add($"{action.Path}: the {what} must be a constant.");
                return null;
            }

            if (constant.Value == null)
                return null;

            if (action.Decimal)
                return Convert.ToDecimal(constant.Value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);

            return constant.Value as string;
        }

        private ExportedCombine? ReadCombine(IOperation value, int depth)
        {
            var operation = Unwrap(value);

            if (operation is IPropertyReferenceOperation { Property.Name: "MaxDecimal" } maxDecimal && SymbolEqualityComparer.Default.Equals(maxDecimal.Property.ContainingType, textCombine))
                return new ExportedCombine("maxDecimal", null);

            if (operation is IInvocationOperation invocation && SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingType, textCombine))
            {
                if (invocation.TargetMethod.Name == "Pick")
                    return new ExportedCombine("pick", null);

                if (invocation.TargetMethod.Name is "List" or "UnionList")
                {
                    var separator = invocation.Arguments.FirstOrDefault(x => x.Parameter?.Name == "separator");
                    var constant = separator == null ? default : Unwrap(separator.Value).ConstantValue;

                    if (!constant.HasValue || constant.Value is not string text || text.Length == 0)
                        return null;

                    return new ExportedCombine(invocation.TargetMethod.Name == "List" ? "list" : "unionList", text);
                }

                return null;
            }

            if (depth < 8)
            {
                var symbol = operation switch
                {
                    IFieldReferenceOperation field => (ISymbol)field.Field,
                    IPropertyReferenceOperation property => property.Property,
                    _ => null,
                };

                var initializer = symbol?.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() switch
                {
                    VariableDeclaratorSyntax declarator => declarator.Initializer?.Value,
                    PropertyDeclarationSyntax property => property.Initializer?.Value ?? property.ExpressionBody?.Expression,
                    _ => null,
                };

                if (initializer != null && compilation.GetSemanticModel(initializer.SyntaxTree).GetOperation(initializer) is { } next)
                    return ReadCombine(next, depth + 1);
            }

            return null;
        }

        private void WarnOfCodeLeftOut(INamedTypeSymbol root)
        {
            var conditions = root.DeclaringSyntaxReferences
                .SelectMany(x => x.GetSyntax().DescendantTrivia())
                .Select(x => x.GetStructure())
                .OfType<IfDirectiveTriviaSyntax>()
                .Where(x => x.IsActive && !x.SyntaxTree.Options.PreprocessorSymbolNames.Any());

            foreach (var condition in conditions)
            {
                var branches = condition.GetRelatedDirectives();

                for (var i = 0; i < branches.Count - 1 && branches[i] is ConditionalDirectiveTriviaSyntax { BranchTaken: false } branch; i++)
                {
                    var first = LineOf(branch) + 1;
                    var last = LineOf(branches[i + 1]) - 1;

                    if (first > last)
                        continue;

                    var lines = first == last ? $"line {first} is" : $"lines {first} to {last} are";
                    var directive = $"{(branch is IfDirectiveTriviaSyntax ? "#if" : "#elif")} {branch.Condition}";

                    export.Warnings.Add($"{root.MetadataName}: {lines} left out of {Path.GetFileName(branch.SyntaxTree.FilePath)}, as {directive} is false. Pass --define with the symbols the app is built with.");
                }
            }
        }

        private static int LineOf(SyntaxNode node) => node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

        private ExportedAction? Error(string message)
        {
            export.Errors.Add(message);
            return null;
        }

        // Every public nested class is part of its tree, marked or not, so a tree further down is not a root of its own.
        private bool IsPartOfATree(INamedTypeSymbol type)
        {
            for (var current = type; current.ContainingType != null && current.DeclaredAccessibility == Accessibility.Public; current = current.ContainingType)
            {
                if (IsActionTree(current.ContainingType))
                    return true;
            }

            return false;
        }

        // A static constructor runs after the initializers and can change any action. Expand only names rows for the access editor.
        private bool ChangesActionsInAStaticConstructor(INamedTypeSymbol type) => type.StaticConstructors
            .SelectMany(x => x.DeclaringSyntaxReferences)
            .Select(x => x.GetSyntax())
            .Select(x => compilation.GetSemanticModel(x.SyntaxTree).GetOperation(x) as IConstructorBodyOperation)
            .Any(x => (x?.BlockBody ?? x?.ExpressionBody) is not { } body || !body.Operations.All(IsExpandCall));

        // On a field, with rows that set nothing and call none of the app's own methods, which could change an action.
        private bool IsExpandCall(IOperation statement) =>
            statement is IExpressionStatementOperation { Operation: IInvocationOperation { TargetMethod.Name: "Expand", Instance: IFieldReferenceOperation } call } &&
            InheritsFrom(call.TargetMethod.ContainingType, actionBase) &&
            !call.Descendants().Any(x => x is IAssignmentOperation or IInvocationOperation { TargetMethod.DeclaringSyntaxReferences.Length: > 0 });

        private bool IsActionTree(INamedTypeSymbol? type) => type != null && type.GetAttributes().Any(x => InheritsFrom(x.AttributeClass, actionTreeAttribute));

        private static string ParameterName(string property) => property switch
        {
            "MinimumAccess" => "minimumAccess",
            "MaximumAccess" => "maximumAccess",
            _ => property.ToLowerInvariant(),
        };

        private static IOperation Unwrap(IOperation? operation)
        {
            while (operation is IConversionOperation conversion && !conversion.ConstantValue.HasValue)
                operation = conversion.Operand;

            return operation!;
        }

        private static bool InheritsFrom(ITypeSymbol? type, INamedTypeSymbol baseType)
        {
            for (var current = type; current != null; current = current.BaseType)
            {
                if (SymbolEqualityComparer.Default.Equals(current, baseType))
                    return true;
            }

            return false;
        }

        private static IEnumerable<INamedTypeSymbol> AllTypes(INamespaceSymbol ns)
        {
            foreach (var type in ns.GetTypeMembers())
            {
                foreach (var nested in WithNested(type))
                    yield return nested;
            }

            foreach (var child in ns.GetNamespaceMembers())
            {
                foreach (var type in AllTypes(child))
                    yield return type;
            }
        }

        private static IEnumerable<INamedTypeSymbol> WithNested(INamedTypeSymbol type)
        {
            yield return type;

            foreach (var nested in type.GetTypeMembers().SelectMany(WithNested))
                yield return nested;
        }
    }
}
