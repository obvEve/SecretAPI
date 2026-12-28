namespace SecretAPI.Features.UserSettings;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using global::UserSettings.ServerSpecific;
using LabApi.Events.Handlers;
using LabApi.Features.Console;
using LabApi.Features.Enums;
using LabApi.Features.Wrappers;
using Mirror;
using NorthwoodLib.Pools;

/// <summary>
/// Wraps <see cref="ServerSpecificSettingBase"/>.
/// </summary>
public abstract class CustomSetting : ISetting<ServerSpecificSettingBase>
{
    private static readonly Dictionary<Player, List<CustomSetting>> ReceivedPlayerSettings = [];

    static CustomSetting()
    {
        SecretApi.EnsureEnabled(() =>
        {
            SecretApi.Harmony.PatchCategory(SecretApi.Assembly, nameof(CustomSetting));
        });

        ServerSpecificSettingsSync.SendOnJoinFilter = null;
        ServerSpecificSettingsSync.DefinedSettings ??= []; // fix null ref
        ServerSpecificSettingsSync.ServerOnSettingValueReceived += OnSettingsUpdated;

        PlayerEvents.Joined += ev => SendSettingsToPlayer(ev.Player);
        PlayerEvents.GroupChanged += ev => SendSettingsToPlayer(ev.Player);
        PlayerEvents.Left += ev => RemoveStoredPlayer(ev.Player);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CustomSetting"/> class.
    /// </summary>
    /// <param name="setting">The setting to use for custom setting.</param>
    protected CustomSetting(ServerSpecificSettingBase setting)
    {
        Base = setting;
    }

    /// <summary>
    /// Gets the registered custom settings.
    /// </summary>
    /// <remarks>Registering a setting directly through this list will result in <see cref="ValidateSettingInternal"/> not triggering. You are recommended to use <see cref="Register(IEnumerable{CustomSetting})"/>.</remarks>
    public static List<CustomSetting> CustomSettings { get; } = [];

    /// <summary>
    /// Gets a dictionary of player to their received custom settings.
    /// </summary>
    public static IReadOnlyDictionary<Player, List<CustomSetting>> PlayerSettings => ReceivedPlayerSettings;

    /// <inheritdoc />
    public ServerSpecificSettingBase Base { get; }

    /// <summary>
    /// Gets the known owner or <see langword="null"/> on the initial object.
    /// </summary>
    public Player? KnownOwner { get; private set; }

    /// <summary>
    /// Gets the <see cref="CustomHeader"/> of the setting.
    /// </summary>
    public abstract CustomHeader Header { get; }

    /// <summary>
    /// Gets an enum indicating the type of the last update.
    /// </summary>
    /// <remarks>When used inside of <see cref="HandleSettingUpdate"/> it will indicate the current status.</remarks>
    public SettingResponseType LastUpdateType { get; private set; } = SettingResponseType.None;

    /// <summary>
    /// Gets a value indicating whether the current value received is different to that prior to the most recent <see cref="CustomSetting.HandleSettingUpdate"/> call.
    /// </summary>
    public virtual bool HasValueChanged { get; } = false;

    /// <summary>
    /// Gets a value indicating whether the setting is currently accessible on the client.
    /// </summary>
    public bool IsCurrentlyAccessible { get; private set; }

    /// <summary>
    /// Gets or sets a value indicating whether the setting is server side.
    /// </summary>
    /// <remarks>This will result in client not saving the setting values and allows the server to change the setting .</remarks>
    public bool IsServerSetting
    {
        get => Base.IsServerOnly;
        set => Base.IsServerOnly = value;
    }

    /// <summary>
    /// Gets a value indicating whether the setting is the default and not tied to a <see cref="Player"/>.
    /// </summary>
    public bool IsDefaultSetting => KnownOwner == null;

    /// <summary>
    /// Gets or sets the current label.
    /// </summary>
    public string Label
    {
        get => Base.Label;
        set
        {
            Base.Label = value;
            SendSettingUpdate();
        }
    }

    /// <summary>
    /// Gets or sets the description hint to show.
    /// </summary>
    public string DescriptionHint
    {
        get => Base.HintDescription;
        set
        {
            Base.HintDescription = value;
            SendSettingUpdate();
        }
    }

    /// <summary>
    /// Gets the current id.
    /// </summary>
    public int Id
    {
        get => Base.SettingId;
        init => Base.SettingId = value;
    }

    /// <summary>
    /// Gets or sets the Collection ID for the setting. Defaults to <see cref="byte.MaxValue"/>.
    /// </summary>
    /// <remarks>Setting value between 0-20 will allow sharing between servers on the same Account ID.</remarks>
    public byte CollectionId
    {
        get => Base.CollectionId;
        set => Base.CollectionId = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the setting should be shared between servers.
    /// </summary>
    /// <remarks><see cref="CollectionId"/> should be used if you are using different settings with the same ID and need extra control.</remarks>
    public bool IsShared
    {
        get => CollectionId < ServerSpecificSettingBase.MaxCollections;
        set => CollectionId = value ? byte.MinValue : byte.MaxValue;
    }

    /// <inheritdoc cref="Register(IEnumerable{CustomSetting})"/>
    public static void Register(params CustomSetting[] settings) => Register((IEnumerable<CustomSetting>)settings);

    /// <summary>
    /// Registers a collection of settings.
    /// </summary>
    /// <param name="settings">The settings to register.</param>
    public static void Register(IEnumerable<CustomSetting> settings)
    {
        foreach (CustomSetting setting in settings)
        {
            if (ValidateSettingInternal(setting, null, null))
                CustomSettings.Add(setting);
        }
    }

    /// <inheritdoc cref="UnRegister(IEnumerable{CustomSetting})"/>
    public static void UnRegister(params CustomSetting[] settings) => UnRegister((IEnumerable<CustomSetting>)settings);

    /// <summary>
    /// Unregisters a collection of settings.
    /// </summary>
    /// <param name="settings">The settings to unregister.</param>
    public static void UnRegister(IEnumerable<CustomSetting> settings) => CustomSettings.RemoveAll(settings.Contains);

    /// <inheritdoc cref="UnRegister(IEnumerable{Type})"/>
    public static void UnRegister(params Type[] types) => UnRegister((IEnumerable<Type>)types);

    /// <summary>
    /// Unregisters a collection of setting based on their <see cref="Type"/>.
    /// </summary>
    /// <param name="types">A collection of setting types to unregister. This should be the exact type, not the base.</param>
    public static void UnRegister(IEnumerable<Type> types) => CustomSettings.RemoveAll(s => types.Any(t => s.GetType() == t));

    /// <summary>
    /// Tries to get player specific setting.
    /// </summary>
    /// <param name="player">The player to get settings of.</param>
    /// <param name="requireAccessible">Whether the setting must currently be accessible to the player.</param>
    /// <param name="setting">The setting found.</param>
    /// <typeparam name="TSetting">The setting type to find.</typeparam>
    /// <returns>Whether a valid was found.</returns>
    public static bool TryGetPlayerSetting<TSetting>(Player player, bool requireAccessible, [NotNullWhen(true)] out TSetting? setting)
        where TSetting : CustomSetting
    {
        setting = null;

        if (!PlayerSettings.TryGetValue(player, out List<CustomSetting>? settings))
            return false;

        foreach (CustomSetting toCheck in settings)
        {
            if (toCheck is not TSetting value)
                continue;

            if (requireAccessible && !toCheck.IsCurrentlyAccessible)
                return false;

            setting = value;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Tries to get player specific setting.
    /// </summary>
    /// <param name="player">The player to get settings of.</param>
    /// <param name="setting">The setting found.</param>
    /// <typeparam name="TSetting">The setting type to find.</typeparam>
    /// <returns>Whether setting was found.</returns>
    public static bool TryGetPlayerSetting<TSetting>(Player player, [NotNullWhen(true)] out TSetting? setting)
        where TSetting : CustomSetting => TryGetPlayerSetting(player, false, out setting);

    /// <summary>
    /// Tries to get player specific setting.
    /// </summary>
    /// <param name="player">The player to get settings of.</param>
    /// <param name="id">The id required of the setting.</param>
    /// <param name="requireAccessible">Whether the setting must currently be accessible to the player.</param>
    /// <param name="setting">The setting found.</param>
    /// <returns>Whether setting was found.</returns>
    public static bool TryGetPlayerSetting(Player player, int id, bool requireAccessible, [NotNullWhen(true)] out CustomSetting? setting)
    {
        setting = null;
        if (PlayerSettings.TryGetValue(player, out List<CustomSetting>? settings))
            setting = settings.FirstOrDefault(s => s.Id == id && (!requireAccessible || s.IsCurrentlyAccessible));
        return setting != null;
    }

    /// <summary>
    /// Gets a player's <see cref="CustomSetting"/>.
    /// </summary>
    /// <param name="id">The ID of the setting.</param>
    /// <param name="player">The player of which to get the setting from.</param>
    /// <typeparam name="T">The setting class to check for.</typeparam>
    /// <returns>The found <see cref="CustomSetting"/> matching the params, otherwise null.</returns>
    public static T? GetPlayerSetting<T>(int id, Player player)
        where T : CustomSetting => PlayerSettings.TryGetValue(player, out List<CustomSetting> settings)
        ? settings.FirstOrDefault(s => s.Base.SettingId == id && s.GetType() == typeof(T)) as T
        : null;

    /// <summary>
    /// Gets a <see cref="CustomSetting"/>, used for validation.
    /// </summary>
    /// <param name="type">The type of the base setting.</param>
    /// <param name="id">The ID of the setting.</param>
    /// <returns>The found <see cref="CustomSetting"/> matching the params, otherwise null.</returns>
    public static CustomSetting? Get(Type type, int id)
        => CustomSettings.FirstOrDefault(s => s.Base.SettingId == id && s.Base.GetType() == type);

    /// <summary>
    /// Gets a <see cref="CustomSetting"/>, used for validation.
    /// </summary>
    /// <param name="id">The ID of the setting.</param>
    /// <typeparam name="T">The setting class to check for.</typeparam>
    /// <returns>The found <see cref="CustomSetting"/> matching the params, otherwise null.</returns>
    public static T? Get<T>(int id)
        where T : CustomSetting => Get(typeof(T), id) as T;

    /// <summary>
    /// Resyncs all settings to all players.
    /// </summary>
    /// <param name="version">The version of the setting. If null will use <see cref="ServerSpecificSettingsSync.Version"/>.</param>
    public static void ResyncServer(int? version = null)
    {
        // only update to real players that are authenticated
        foreach (Player player in Player.GetAll(PlayerSearchFlags.AuthenticatedPlayers))
            SendSettingsToPlayer(player, version);
    }

    /// <summary>
    /// Updates the settings of a player based on <see cref="CanView"/>.
    /// </summary>
    /// <param name="player">The player to update.</param>
    /// <param name="version">The version of the setting. If null will use <see cref="ServerSpecificSettingsSync.Version"/>.</param>
    /// <remarks>This will be automatically called on <see cref="PlayerEvents.Joined"/> and <see cref="PlayerEvents.GroupChanged"/>.</remarks>
    public static void SendSettingsToPlayer(Player player, int? version = null)
    {
        if (player.IsHost || player.IsNpc)
            return;

        // exception here can cause client kick in certain situations, don't allow that
        List<CustomSetting> playerSettings = ListPool<CustomSetting>.Shared.Rent();
        try
        {
            foreach (CustomSetting setting in CustomSettings)
            {
                if (!setting.CanView(player))
                {
                    if (TryGetPlayerSetting(player, setting.Id, false, out CustomSetting? playerSetting))
                        playerSetting.IsCurrentlyAccessible = false;
                    continue;
                }

                CustomSetting playerSpecific = EnsurePlayerSpecificSetting(player, setting);
                playerSpecific.PersonalizeSetting();
                playerSpecific.IsCurrentlyAccessible = true;
                playerSettings.Add(playerSpecific);
            }

            // minor optimization
            if (playerSettings.Count != 0)
            {
                List<ServerSpecificSettingBase> ordered = ListPool<ServerSpecificSettingBase>.Shared.Rent();
                foreach (IGrouping<CustomHeader, CustomSetting> grouping in playerSettings.GroupBy(static setting => setting.Header))
                {
                    ordered.Add(grouping.Key.Base);
                    ordered.AddRange(grouping.Select(static setting => setting.Base));
                }

                ordered.AddRange(ServerSpecificSettingsSync.DefinedSettings);

                ServerSpecificSettingsSync.SendToPlayer(player.ReferenceHub, ordered.ToArray(), version);
                ListPool<ServerSpecificSettingBase>.Shared.Return(ordered);
            }
            else
            {
                ServerSpecificSettingsSync.SendToPlayer(player.ReferenceHub, ServerSpecificSettingsSync.DefinedSettings, version);
            }
        }
        catch (Exception exception)
        {
            Logger.Error(exception);
        }

        ListPool<CustomSetting>.Shared.Return(playerSettings);
    }

    /// <summary>
    /// Reports issues with settings being registered.
    /// </summary>
    /// <param name="setting">The <see cref="CustomSetting"/> to validate.</param>
    /// <param name="settingBase">The <see cref="ServerSpecificSettingBase"/> to validate.</param>
    /// <param name="definedSettings">The current <see cref="ServerSpecificSettingsSync.DefinedSettings"/>.</param>
    /// <returns>Whether the setting is validated and considered fine.</returns>
    internal static bool ValidateSettingInternal(CustomSetting? setting, ServerSpecificSettingBase? settingBase, ServerSpecificSettingBase[]? definedSettings)
    {
        definedSettings ??= ServerSpecificSettingsSync.DefinedSettings;

        if (settingBase == null && setting == null)
        {
            Logger.Error("[CustomSetting.TryValidateSetting] Failed to validate null setting! " + new StackTrace(1));
            return false;
        }

        // validating header is pointless and might do unnecessary errors
        if (settingBase is SSGroupHeader)
            return true;

        string validateSettingName = setting?.GetType().FullName ?? settingBase?.Label ?? "[Unknown]";
        int? id = setting?.Id ?? settingBase?.SettingId;

        CustomSetting? test = CustomSettings.FirstOrDefault(s => s.Id == id && setting != s);
        string? sharedIdInfo = test?.GetType().FullName;
        sharedIdInfo ??= definedSettings
            .FirstOrDefault(s => s.SettingId == id && s != settingBase && s is not SSGroupHeader)?.Label;
        if (sharedIdInfo != null)
        {
            Logger.Error($"[CustomSetting.TryValidateSetting] {validateSettingName} is being registered with a duplicate ID ({id}) shared by {sharedIdInfo} {new StackTrace(1)}");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Checks whether a <see cref="ReferenceHub"/> is equal to <see cref="KnownOwner"/>.
    /// </summary>
    /// <param name="hub">The <see cref="ReferenceHub"/> to check.</param>
    /// <returns>Whether <see cref="ReferenceHub"/> is equal to Owner <see cref="ReferenceHub"/>.</returns>
    internal bool IsKnownOwnerHub(ReferenceHub? hub) => hub && KnownOwner?.ReferenceHub == hub;

    /// <summary>
    /// Called before <see cref="HandleSettingUpdate"/>, adding <see cref="HasValueChanged"/> and <see cref="LastUpdateType"/>.
    /// </summary>
    /// <remarks>This will not have the current status and should always call back to base.</remarks>
    protected virtual void HandleBeforeSettingUpdate()
    {
        LastUpdateType = LastUpdateType == SettingResponseType.None
            ? SettingResponseType.Initial
            : SettingResponseType.Update;
    }

    /// <summary>
    /// Resyncs the setting to its owner.
    /// </summary>
    protected void ResyncToOwner()
    {
        if (KnownOwner == null)
            return;

        SendSettingsToPlayer(KnownOwner);
    }

    /// <summary>
    /// Checks if a player is able to view a setting.
    /// </summary>
    /// <param name="player">The player to check.</param>
    /// <returns>A value indicating whether a player is able to view the setting. This is true by default.</returns>
    protected virtual bool CanView(Player player) => true;

    /// <summary>
    /// Creates a duplicate of the current setting. Used to properly per player sync and implement <see cref="PlayerSettings"/>.
    /// </summary>
    /// <returns>The duplicate setting created.</returns>
    protected abstract CustomSetting CreateDuplicate();

    /// <summary>
    /// Called before setting is sent to a player.
    /// </summary>
    /// <remarks>This should be used to personalize a setting per player, such as supporters having more options.</remarks>
    protected virtual void PersonalizeSetting()
    {
    }

    /// <summary>
    /// Called when client sends a new value on the setting.
    /// </summary>
    /// <remarks>You can use <see cref="LastUpdateType"/> to get the current update type.</remarks>
    protected abstract void HandleSettingUpdate();

    private static void RemoveStoredPlayer(Player player) => ReceivedPlayerSettings.Remove(player);

    private static void OnSettingsUpdated(ReferenceHub hub, ServerSpecificSettingBase settingBase)
    {
        if (hub.IsHost)
            return;

        Player player = Player.Get(hub);

        try
        {
            CustomSetting? setting = CustomSettings.FirstOrDefault(s => s.Base.SettingId == settingBase.SettingId);
            if (setting == null || !setting.CanView(player))
                return;

            // validate setting existence and then write data from client
            CustomSetting newSettingPlayer = EnsurePlayerSpecificSetting(player, setting);
            newSettingPlayer.HandleBeforeSettingUpdate();

            NetworkWriterPooled valueWriter = NetworkWriterPool.Get();
            settingBase.SerializeValue(valueWriter);
            newSettingPlayer.Base.DeserializeValue(new NetworkReader(valueWriter.buffer));
            NetworkWriterPool.Return(valueWriter);

            newSettingPlayer.HandleSettingUpdate();
        }
        catch (Exception exception)
        {
            Logger.Error(exception);
        }
    }

    private static CustomSetting EnsurePlayerSpecificSetting(Player player, CustomSetting toMatch)
    {
        List<CustomSetting> settings = ReceivedPlayerSettings.GetOrAdd(player, static () => []);
        CustomSetting? currentSetting = settings.FirstOrDefault(s => s.Id == toMatch.Id);
        if (currentSetting == null)
        {
            currentSetting = toMatch.CreateDuplicate();
            currentSetting.KnownOwner = player;
            settings.Add(currentSetting);
        }

        return currentSetting;
    }

    /// <summary>
    /// Sends an update to <see cref="KnownOwner"/> that <see cref="Label"/> or <see cref="DescriptionHint"/> has changed.
    /// </summary>
    private void SendSettingUpdate()
    {
        if (!IsCurrentlyAccessible)
            return;

        Base.SendUpdate(Label, DescriptionHint, false, IsKnownOwnerHub);
    }
}