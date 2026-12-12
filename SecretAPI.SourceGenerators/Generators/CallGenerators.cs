namespace SecretAPI.SourceGenerators.Generators;

[Generator]
public partial class CallGenerators : IIncrementalGenerator
{
    private const string GeneratedClassName = "SecretApiGenerated";
    private const string PriorityLocation = "SecretAPI.Features.IPriority";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<CallLoadMethodDetails> callOnLoad = CallOnLoadProvider(context);
        IncrementalValuesProvider<RegisterClassDetails> iRegister = RegisterProvider(context);
        
        context.RegisterSourceOutput(callOnLoad.Collect().Combine(iRegister.Collect()), Generate);
    }

    private static void Generate(SourceProductionContext context, (ImmutableArray<CallLoadMethodDetails> Left, ImmutableArray<RegisterClassDetails> Right) data)
    {
        ClassBuilder classBuilder = ClassBuilder.CreateBuilder(ClassDeclaration(GeneratedClassName))
            .AddUsingStatements("System")
            .AddModifiers(SyntaxKind.InternalKeyword, SyntaxKind.StaticKeyword);

        GenerateLoad(context, classBuilder, data.Left);
        GenerateIRegister(context, classBuilder, data.Right);

        classBuilder.Build(context, $"{GeneratedClassName}.g.cs");
    }

    private static bool HasAttribute(ISymbol? symbol, string attributeLocation)
    {
        if (symbol == null)
            return false;
        
        return symbol.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == attributeLocation);
    }
    
    private static bool ImplementsInterface(INamedTypeSymbol type, string interfaceLocation)
    {
        return type.AllInterfaces.Any(@interface =>
            @interface.ToDisplayString() == interfaceLocation);
    }
}