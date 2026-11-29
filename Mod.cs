namespace NoBurden;

public class Mod : IHarmonyMod
{
    private const string HarmonyId = "NoBurden";

    private readonly Harmony harmony = new(HarmonyId);

    public void Initialize()
    {
        PatchClass.LoadSettings(this.GetFolder());

        harmony.PatchAll(typeof(Mod).Assembly);

        ModManager.Log($"NoBurden started. Burden is disabled for characters below level {PatchClass.Threshold}.");
    }

    public void Dispose()
    {
        harmony.UnpatchAll(HarmonyId);

        ModManager.Log("NoBurden stopped.");
    }
}
