namespace NoBurden;

public class Settings
{
    public const long DefaultThreshold = 10;

    public const string FileName = "Settings.json";

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    /// <summary>
    /// The character level at which burden will start to apply.
    /// Players below this level ignore encumbrance mechanics.
    /// Default: 10 (burden applies at level 10 and above)
    /// Set to 0 for retail behavior (burden applies at all levels)
    /// </summary>
    public long BurdenThresholdLevel { get; set; } = DefaultThreshold;

    public static Settings Load(string path)
    {
        return JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), Options)
            ?? throw new InvalidDataException($"{FileName} is empty.");
    }

    public void Save(string path)
    {
        File.WriteAllText(path, JsonSerializer.Serialize(this, Options));
    }
}
