namespace SecretAPI;

using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using LabApi.Features;
using LabApi.Loader.Features.Paths;
using LabApi.Loader.Features.Plugins;
using LabApi.Loader.Features.Plugins.Enums;
using SecretAPI.Features;
using SecretAPI.Patches.Features;
using SecretAPI.Patches.Features.Settings;

/// <summary>
/// Main class handling loading API.
/// </summary>
public class SecretApi : Plugin<Config>
{
    /// <summary>
    /// Whether conditional harmony patches should be forced. This is to simply things such as <see cref="ReportDefinedSettingPatch"/> and <see cref="HarmonyLogger"/>.
    /// </summary>
    internal const bool ForceHarmonyConditionTrue =
#if DEBUG
        true;
#else
        false;
#endif

    /// <summary>
    /// A value indicating whether SecretAPI loaded yet.
    /// </summary>
    private static bool isLoaded;

    /// <summary>
    /// The action executed once SecretAPI loads.
    /// </summary>
    private static Action? loadActions;

    /// <inheritdoc/>
    public override string Name => "SecretAPI";

    /// <inheritdoc/>
    public override string Description => "API for SCP:SL";

    /// <inheritdoc/>
    public override string Author => "@obvEve";

    /// <inheritdoc/>
    public override LoadPriority Priority => LoadPriority.Highest;

    /// <inheritdoc/>
    public override Version Version { get; } = Assembly.GetName().Version;

    /// <inheritdoc/>
    public override Version RequiredApiVersion => LabApiProperties.CurrentVersion;

    /// <inheritdoc />
    /// <remarks>We use transparent here because this is an API and should not interfere by itself with game logic.</remarks>
    public override bool IsTransparent => true;

    /// <summary>
    /// Gets the harmony to use for the API.
    /// </summary>
    internal static Harmony Harmony { get; } = new("SecretAPI" + DateTime.Now);

    /// <summary>
    /// Gets the Assembly of the API.
    /// </summary>
    internal static Assembly Assembly { get; } = typeof(SecretApi).Assembly;

    /// <summary>
    /// Gets the current <see cref="SecretAPI.Config"/> loaded.
    /// </summary>
    /// <remarks>This is null before <see cref="Enable"/> is called.</remarks>
    internal static new Config Config { get; private set; } = null!;

    /// <summary>
    /// Gets the config directory within "SCP Secret Laboratory/LabAPI/configs/SecretAPI" for internal use.
    /// </summary>
    internal static DirectoryInfo ConfigDirectory => field ??= PathManager.Configs.CreateSubdirectory("SecretAPI");

    /// <inheritdoc />
    public override void LoadConfigs()
    {
        base.LoadConfigs();
        Config = base.Config;
    }

    /// <inheritdoc/>
    public override void Enable()
    {
        Harmony.PatchCategory(nameof(SecretAPI));

        isLoaded = true;
        loadActions?.Invoke();

        SecretApiGenerated.OnLoad();
    }

    /// <inheritdoc/>
    public override void Disable()
    {
        Harmony.UnpatchAll(Harmony.Id);
    }

    /// <summary>
    /// Ensures a delegate is only called once SecretAPI loads.
    /// </summary>
    /// <param name="action">The delegate to be called when we know the SecretAPI is loaded.</param>
    /// <remarks>Useful for patches that rely on <see cref="Config"/>.</remarks>
    internal static void EnsureEnabled(Action action)
    {
        if (isLoaded)
        {
            action();
            return;
        }

        loadActions += action;
    }
}

#pragma warning disable SA1402
#pragma warning disable SA1600
internal class SomeTest : IRegister, IPriority
{
    /// <inheritdoc/>
    public int Priority => 0;

    /// <inheritdoc/>
    public void TryRegister()
    {
    }
}

internal abstract class SomeAbstractTest : IRegister, IPriority
{
    /// <inheritdoc/>
    public int Priority => 0;

    /// <inheritdoc/>
    public void TryRegister()
    {
    }
}