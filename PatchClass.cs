
namespace NoBurden;

[HarmonyPatch]
public static class PatchClass
{
    private const int UnlimitedCapacity = 10000000;

    private static Settings settings = new();

    private static string settingsPath = "";

    public static long Threshold => settings.BurdenThresholdLevel;

    public static void LoadSettings(string modFolder)
    {
        settingsPath = Path.Combine(modFolder, Settings.FileName);
        settings = new Settings();

        try
        {
            if (File.Exists(settingsPath))
                settings = Settings.Load(settingsPath);
            else
                settings.Save(settingsPath);
        }
        catch (Exception ex)
        {
            ModManager.Log($"Error loading NoBurden settings, using defaults: {ex.Message}", ModManager.LogLevel.Error);
        }
    }

    /// <summary>
    /// Admin command for NoBurden mod management
    /// Usage: /noburden [status|reload|limit|default] [args]
    /// Examples:
    ///   /noburden status - Show current threshold
    ///   /noburden reload - Reload from Settings.json
    ///   /noburden limit 15 - Set threshold to 15
    ///   /noburden default - Reset to default (10)
    /// </summary>
    [CommandHandler("noburden", AccessLevel.Admin, CommandHandlerFlag.None, -1, "Manage NoBurden settings", "status|reload|limit <level>|default")]
    public static void HandleNoBurdenCommand(Session session, params string[] parameters)
    {
        // Show help and status if no parameters
        if (parameters.Length == 0)
        {
            HandleHelpCommand(session);
            HandleStatusCommand(session);
            return;
        }

        var subcommand = parameters[0].ToLowerInvariant();

        switch (subcommand)
        {
            case "status":
                HandleStatusCommand(session);
                break;

            case "reload":
                HandleReloadCommand(session);
                break;

            case "limit":
                HandleLimitCommand(session, parameters);
                break;

            case "default":
                SetThreshold(session, Settings.DefaultThreshold, "NoBurden threshold reset to default");
                break;

            default:
                SendMessage(session, $"Unknown command: {subcommand}. Use: status, reload, limit <level>, or default", ChatMessageType.Broadcast);
                break;
        }
    }

    private static void HandleHelpCommand(Session session)
    {
        SendMessage(session, "=== NoBurden Commands ===", ChatMessageType.CombatEnemy);
        SendMessage(session, "/noburden status - Show current threshold", ChatMessageType.Broadcast);
        SendMessage(session, "/noburden reload - Reload from Settings.json", ChatMessageType.Broadcast);
        SendMessage(session, "/noburden limit <level> - Set threshold level", ChatMessageType.Broadcast);
        SendMessage(session, $"/noburden default - Reset to default ({Settings.DefaultThreshold})", ChatMessageType.Broadcast);
    }

    private static void HandleStatusCommand(Session session)
    {
        var message = $"NoBurden - Current burden threshold: {Threshold}";
        SendMessage(session, message, ChatMessageType.CombatEnemy);
    }

    private static void HandleReloadCommand(Session session)
    {
        var oldThreshold = Threshold;

        try
        {
            settings = Settings.Load(settingsPath);
        }
        catch (Exception ex)
        {
            SendMessage(session, $"Error reloading settings: {ex.Message}", ChatMessageType.Broadcast);
            ModManager.Log($"Error reloading NoBurden settings: {ex.Message}", ModManager.LogLevel.Error);
            return;
        }

        Report(session, "NoBurden settings reloaded. Burden threshold", oldThreshold);
    }

    private static void HandleLimitCommand(Session session, params string[] parameters)
    {
        if (parameters.Length < 2)
        {
            SendMessage(session, "Usage: noburden limit <level>", ChatMessageType.Broadcast);
            return;
        }

        if (!long.TryParse(parameters[1], out var newLevel))
        {
            SendMessage(session, $"Invalid level: {parameters[1]}. Must be a number.", ChatMessageType.Broadcast);
            return;
        }

        if (newLevel < 0)
        {
            SendMessage(session, "Level cannot be negative.", ChatMessageType.Broadcast);
            return;
        }

        SetThreshold(session, newLevel, "NoBurden burden threshold updated");
    }

    private static void SetThreshold(Session session, long newLevel, string description)
    {
        var oldThreshold = Threshold;
        var updated = new Settings { BurdenThresholdLevel = newLevel };

        // Save to Settings.json
        try
        {
            updated.Save(settingsPath);
        }
        catch (Exception ex)
        {
            SendMessage(session, $"Error saving settings: {ex.Message}", ChatMessageType.Broadcast);
            ModManager.Log($"Error saving NoBurden settings: {ex.Message}", ModManager.LogLevel.Error);
            return;
        }

        settings = updated;

        Report(session, description, oldThreshold);
    }

    private static void Report(Session session, string description, long oldThreshold)
    {
        var feedback = $"{description}: {Threshold}";
        if (oldThreshold != Threshold)
            feedback += $" (was {oldThreshold})";

        SendMessage(session, feedback, ChatMessageType.CombatEnemy);
        ModManager.Log(feedback);
    }

    private static void SendMessage(Session session, string message, ChatMessageType messageType)
    {
        if (session?.Player != null)
            ChatPacket.SendServerMessage(session, message, messageType);
        else
            Console.WriteLine(message);
    }

    // ===== PATCH 1: Override GetEncumbranceCapacity =====
    /// <summary>
    /// Patch Player.GetEncumbranceCapacity() to return unlimited capacity for low-level players.
    /// This is the main mechanism that prevents burden from applying.
    /// Formula normally: (150 * strength) + (AugmentationIncreasedCarryingCapacity * 30 * strength)
    /// </summary>
    [HarmonyPatch(typeof(Player), nameof(Player.GetEncumbranceCapacity))]
    [HarmonyPostfix]
    public static void Patch_GetEncumbranceCapacity(Player __instance, ref int __result)
    {
        if (__instance.IsBurdenIgnored())
        {
            __result = UnlimitedCapacity;  // Return effectively unlimited capacity
        }
    }

    // ===== PATCH 2: Override EncumbranceVal Setter =====
    /// <summary>
    /// Patch WorldObject.EncumbranceVal setter to zero out burden for low-level players.
    /// This ensures the encumbrance value itself (item weight burden) is set to 0.
    /// </summary>
    [HarmonyPatch(typeof(WorldObject), nameof(WorldObject.EncumbranceVal), MethodType.Setter)]
    [HarmonyPrefix]
    public static void Patch_EncumbranceVal_Setter(WorldObject __instance, ref int? value)
    {
        if (value.HasValue && __instance is Player player)
        {
            if (player.IsBurdenIgnored())
            {
                value = 0;  // Zero out burden for low-level players
            }
        }
    }

    // ===== PATCH 3: UpdateXpAndLevel Prefix - Capture Level Before =====
    /// <summary>
    /// Prefix for UpdateXpAndLevel() captures player level BEFORE the method runs.
    /// </summary>
    [HarmonyPatch(typeof(Player), "UpdateXpAndLevel")]
    [HarmonyPrefix]
    public static void Patch_UpdateXpAndLevel_Prefix(Player __instance, out int __state)
    {
        // Capture the level before UpdateXpAndLevel runs
        __state = __instance.Level ?? 1;
    }

    // ===== PATCH 4: UpdateXpAndLevel Postfix - Detect Level-Up =====
    /// <summary>
    /// Postfix for UpdateXpAndLevel() detects if level changed and warns if threshold crossed.
    /// Uses captured level from Prefix - no persistent cache needed.
    /// </summary>
    [HarmonyPatch(typeof(Player), "UpdateXpAndLevel")]
    [HarmonyPostfix]
    public static void Patch_UpdateXpAndLevel_Postfix(Player __instance, int __state)
    {
        var currentLevel = __instance.Level ?? 1;

        // Check if we crossed the burden threshold (exact same logic as custom server code)
        if (__state < Threshold && currentLevel >= Threshold)
        {
            // Send warning message immediately (just like in custom server code)
            __instance.Session?.Network.EnqueueSend(new GameMessageSystemChat(
                $"WARNING: Your level has reached {currentLevel} you now suffer from the effects of burden!\n" +
                $"(This effect may not be applied until the next time you log in.)",
                ChatMessageType.CombatEnemy
            ));
        }
    }

}

/// <summary>
/// Static helper class for extension methods and utilities
/// </summary>
public static class NoBurdenHelpers
{
    /// <summary>
    /// Extension method to check if a player should ignore burden.
    /// Allows other mods or code to easily check if a player is below the threshold.
    /// </summary>
    public static bool IsBurdenIgnored(this Player player)
    {
        return player.Level < PatchClass.Threshold;
    }
}
