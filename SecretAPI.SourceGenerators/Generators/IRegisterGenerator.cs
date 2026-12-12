namespace SecretAPI.SourceGenerators.Generators;

/// <summary>
/// Generators for IRegister
/// </summary>
public partial class CallGenerators
{
    private const string RegisterLocation = "SecretAPI.Features.IRegister";

    private static IncrementalValuesProvider<RegisterClassDetails> RegisterProvider(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<RegisterClassDetails> typeProvider =
            context.SyntaxProvider.CreateSyntaxProvider(
                    static (node, _) => node is TypeDeclarationSyntax /*{ AttributeLists.Count: > 0 }*/,
                    static (ctx, _) => ctx.SemanticModel.GetDeclaredSymbol(ctx.Node) as INamedTypeSymbol)
                .Where(static type =>
                {
                    if (type is null)
                        return false;

                    return ImplementsInterface(type, RegisterLocation) /*&& HasAttribute(type, AutoRegisterAttributeLocation)*/;
                })
                .Select(static (type, _) => new RegisterClassDetails(type!));

        return typeProvider;
    }

    private static void GenerateIRegister(SourceProductionContext context, ClassBuilder classBuilder, ImmutableArray<RegisterClassDetails> classes)
    {
        if (classes.IsEmpty)
            return;

        const string registeredField = "registered";
        
        classBuilder.AddField(CreateField(registeredField,
            ParseTypeName("System.Collections.Generic.List<SecretAPI.Features.IRegister>"),
            SyntaxKind.InternalKeyword,
            SyntaxKind.StaticKeyword,
            ImplicitObjectCreationExpression()));

        RegisterClassDetails[] sortedRegisters = classes.OrderByDescending(GetIRegisterPriority).ToArray();
        List<StatementSyntax> statements = new(); 
        foreach (RegisterClassDetails registerClassDetails in sortedRegisters)
        {
            TypeSyntax type = GetTypeSyntax(registerClassDetails.Symbol.ToDisplayString());

            // registered.Add(new MyRegister());
            statements.Add(
                ExpressionStatement(
                    InvocationExpression(
                            MemberAccessExpression(
                                SyntaxKind.SimpleMemberAccessExpression,
                                IdentifierName(registeredField),
                                IdentifierName("Add")))
                        .AddArgumentListArguments(
                            Argument(
                                ObjectCreationExpression(type)
                                    .WithArgumentList(ArgumentList())))));

            // registered[^1].TryRegister();
            statements.Add(
                MethodCallStatement(
                    ElementAccessExpression(IdentifierName(registeredField))
                        .AddArgumentListArguments(
                            Argument(
                                PrefixUnaryExpression(
                                    SyntaxKind.IndexExpression,
                                    LiteralExpression(SyntaxKind.NumericLiteralExpression,
                                        Literal(1))))),
                    IdentifierName("TryRegister")));
            
        }

        classBuilder.StartMethodCreation("RegisterAll", SyntaxKind.VoidKeyword)
            .AddModifiers(SyntaxKind.InternalKeyword, SyntaxKind.StaticKeyword)
            .AddStatements(statements.ToArray())
            .FinishMethodBuild();

        classBuilder.StartMethodCreation("UnRegisterAll", SyntaxKind.VoidKeyword)
            .AddModifiers(SyntaxKind.InternalKeyword, SyntaxKind.StaticKeyword)
            .AddStatements(
                ParseStatement( "foreach (SecretAPI.Features.IRegister register in registered) register.TryUnregister();"),
                ParseStatement("registered.Clear();"))
            .FinishMethodBuild();
    }

    private static int GetIRegisterPriority(RegisterClassDetails registerClassDetails)
    {
        if (!ImplementsInterface(registerClassDetails.Symbol, PriorityLocation))
            return 0;
        
        IPropertySymbol? property = registerClassDetails.Symbol
            .GetMembers("Priority")
            .OfType<IPropertySymbol>()
            .FirstOrDefault();

        if (property is null)
            return 0;
        
        if (property.GetMethod is null or { IsAbstract: true })
            return 0;

        // TODO: Implement!
        return 0; // check for constant value (eg => 500)
    }

    private readonly record struct RegisterClassDetails(INamedTypeSymbol Symbol);
}