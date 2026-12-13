#nullable enable
using System;
using System.IO;
using System.Text.Json;

namespace NEXUS;

/// <summary>Audio cue bridge and persistent player preferences for the Windows game.</summary>
public static class NexusAudioCues
{
    private static AudioPreferences preferences = LoadPreferences();

    public static event Action<string>? Requested;

    public static void Play(string cue) => Requested?.Invoke(cue);

    /// <summary>Immediately stops transient sounds from the finished combat.</summary>
    public static void StopCombatEffects() => Play("audio:stop-combat-effects");

    public static int MenuTrack { get => preferences.MenuTrack; }
    public static int BattleTrack { get => preferences.BattleTrack; }
    public static float MusicVolume { get => preferences.MusicVolume; }
    public static float EffectsVolume { get => preferences.EffectsVolume; }
    public static bool MusicEnabled { get => preferences.MusicEnabled; }

    public static void SetMenuTrack(int value)
    {
        preferences.MenuTrack = ((value % 2) + 2) % 2;
        SavePreferences();
        Play("music:menu");
    }

    public static void SetBattleTrack(int value)
    {
        preferences.BattleTrack = ((value % 2) + 2) % 2;
        SavePreferences();
        Play("music:battle");
    }

    public static void SetMusicVolume(float value)
    {
        preferences.MusicVolume = Math.Clamp(value, 0f, 1f);
        SavePreferences();
        Play("audio:refresh");
    }

    public static void SetEffectsVolume(float value)
    {
        preferences.EffectsVolume = Math.Clamp(value, 0f, 1f);
        SavePreferences();
        Play("audio:refresh");
    }

    public static void ToggleMusic()
    {
        preferences.MusicEnabled = !preferences.MusicEnabled;
        SavePreferences();
        Play(preferences.MusicEnabled ? "music:menu" : "music:off");
    }

    private static AudioPreferences LoadPreferences()
    {
        try
        {
            string path = GetPreferencesPath();
            if (File.Exists(path))
            {
                AudioPreferences loaded = JsonSerializer.Deserialize<AudioPreferences>(File.ReadAllText(path)) ?? new AudioPreferences();
                loaded.MenuTrack = ((loaded.MenuTrack % 2) + 2) % 2;
                loaded.BattleTrack = ((loaded.BattleTrack % 2) + 2) % 2;
                loaded.MusicVolume = Math.Clamp(loaded.MusicVolume, 0f, 1f);
                loaded.EffectsVolume = Math.Clamp(loaded.EffectsVolume, 0f, 1f);
                return loaded;
            }
        }
        catch (Exception) { }
        return new AudioPreferences();
    }

    private static void SavePreferences()
    {
        try
        {
            string path = GetPreferencesPath();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(preferences, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception) { }
    }

    private static string GetPreferencesPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NEXUS", "audio-settings.json");

    private sealed class AudioPreferences
    {
        public AudioPreferences() { }
        public int MenuTrack { get; set; }
        public int BattleTrack { get; set; }
        public float MusicVolume { get; set; } = 0.7f;
        public float EffectsVolume { get; set; } = 1f;
        public bool MusicEnabled { get; set; } = true;
    }
}
