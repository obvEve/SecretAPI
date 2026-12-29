namespace SecretAPI.SourceGenerators.Generators;

/// <summary>
/// Code generator for CallOnLoad/CallOnUnload
/// </summary>
public partial class CallGenerators
{
    private const string CallOnLoadAttributeLocation = "SecretAPI.Attributes.CallOnLoadAttribute";
    private const string CallOnUnloadAttributeLocation = "SecretAPI.Attributes.CallOnUnloadAttribute";

    private IncrementalValuesProvider<CallLoadMethodDetails> CallOnLoadProvider(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<IMethodSymbol> methodProvider =
            context.SyntaxProvider.CreateSyntaxProvider(
                    static (node, _) => node is MethodDeclarationSyntax { AttributeLists.Count: > 0 },
                    static (ctx, _) =>
                        ctx.SemanticModel.GetDeclaredSymbol(ctx.Node) as IMethodSymbol)
                .Where(static m => m is not null)!;

        IncrementalValuesProvider<CallLoadMethodDetails> callProvider =
            methodProvider.Select(static (method, _) => new CallLoadMethodDetails(
                    method,
                    HasAttribute(method, CallOnLoadAttributeLocation),
                    HasAttribute(method, CallOnUnloadAttributeLocation)))
                .Where(static m => m.IsLoad || m.IsUnload);

        return callProvider;
    }
    
    private static void GenerateLoad(
        SourceProductionContext context,
        ClassBuilder classBuilder,
        ImmutableArray<CallLoadMethodDetails> methods)
    {
        if (methods.IsEmpty)
            return;

        IMethodSymbol[] loadCalls = methods
            .Where(m => m.IsLoad && ValidateLoadMethod(context, m.Method))
            .Select(m => m.Method)
            .OrderByDescending(m => GetPriority(m, CallOnLoadAttributeLocation))
            .ToArray();

        IMethodSymbol[] unloadCalls = methods
            .Where(m => m.IsUnload && ValidateLoadMethod(context, m.Method))
            .Select(m => m.Method)
            .OrderByDescending(m => GetPriority(m, CallOnUnloadAttributeLocation))
            .ToArray();

        if (loadCalls.Length == 0 && unloadCalls.Length == 0)
            return;

        classBuilder.StartMethodCreation("OnLoad", SyntaxKind.VoidKeyword)
            .AddModifiers(SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword)
            .AddStatements(MethodCallStatements(loadCalls))
            .FinishMethodBuild();

        classBuilder.StartMethodCreation("OnUnload", SyntaxKind.VoidKeyword)
            .AddModifiers(SyntaxKind.PublicKeyword, SyntaxKind.StaticKeyword)
            .AddStatements(MethodCallStatements(unloadCalls))
            .FinishMethodBuild();
    }
    
    private static int GetPriority(IMethodSymbol method, string attributeLocation)
    {
        AttributeData? attribute = method.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == attributeLocation);

        if (attribute == null)
            return 0;

        if (attribute.ConstructorArguments.Length == 0)
            return 0;
    
        return attribute.ConstructorArguments[0].Value is int num ? num : 0;
    }

    private static bool ValidateLoadMethod(SourceProductionContext context, IMethodSymbol method)
    {
        bool isValid = true;

        if (!method.IsStatic)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    Diagnostics.MustBeStaticMethod,
                    method.Locations.FirstOrDefault(),
                    method.Name));

            isValid = false;
        }

        if (method.DeclaredAccessibility is Accessibility.Private)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    Diagnostics.MustBeAccessibleMethod,
                    method.Locations.FirstOrDefault(),
                    method.Name,
                    method.DeclaredAccessibility));

            isValid = false;
        }

        return isValid;
    }

    private readonly record struct CallLoadMethodDetails(IMethodSymbol Method, bool IsLoad, bool IsUnload);
}