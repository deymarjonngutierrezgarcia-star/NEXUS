#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media;
using NEXUS;
using Stride.Engine;

using var audio = new NexusAudioPlayer();
NexusAudioCues.Requested += audio.PlayCue;
try
{
    using var game = new Game();
    game.Run();
}
finally
{
    NexusAudioCues.Requested -= audio.PlayCue;
}

/// <summary>Windows audio mixer: keeps music and one-shot effects playing at the same time.</summary>
internal sealed class NexusAudioPlayer : IDisposable
{
    private readonly List<MediaPlayer> effects = new();
    private readonly HashSet<MediaPlayer> combatEffects = new();
    private MediaPlayer? music;
    private string currentMusic = string.Empty;
    private string currentMusicMode = "menu";
    private readonly object sync = new();
    private int rifleVariant;

    public void PlayCue(string cue)
    {
        lock (sync)
        {
            if (cue.StartsWith("music:", StringComparison.OrdinalIgnoreCase))
            {
                string mode = cue[6..];
                if (mode.Equals("pause", StringComparison.OrdinalIgnoreCase))
                    music?.Pause();
                else if (mode.Equals("resume", StringComparison.OrdinalIgnoreCase))
                {
                    if (music is not null && NexusAudioCues.MusicEnabled)
                        music.Play();
                    else
                        StartMusic(currentMusicMode);
                }
                else
                    StartMusic(mode);
                return;
            }

            if (cue.Equals("audio:refresh", StringComparison.OrdinalIgnoreCase))
            {
                if (music is not null)
                    music.Volume = NexusAudioCues.MusicVolume;
                foreach (MediaPlayer effect in effects)
                    effect.Volume = NexusAudioCues.EffectsVolume;
                return;
            }

            if (cue.Equals("audio:stop-combat-effects", StringComparison.OrdinalIgnoreCase))
            {
                StopCombatEffects();
                return;
            }

            string file = cue switch
            {
                "rifle" => (rifleVariant++ % 2 == 0) ? "Nexus_Rifle_Real.wav" : "Nexus_Rifle_Real_2.wav",
                "plasma" => "Nexus_Plasma_Heavy.wav",
                "sword" => "Nexus_Sword_Swish.wav",
                "impact" => "Nexus_Impact_Heavy.wav",
                "ability" => "Nexus_Impact_Heavy.wav",
                "portal" => "Nexus_Portal.wav",
                "pickup" => "Nexus_Pickup.wav",
                "victory" => "Nexus_Victory.wav",
                "defeat" => "Nexus_Defeat.wav",
                _ => string.Empty
            };
            if (file.Length == 0)
                return;

            try
            {
                var player = new MediaPlayer { Volume = NexusAudioCues.EffectsVolume };
                lock (sync)
                {
                    effects.Add(player);
                    if (IsCombatEffect(cue))
                        combatEffects.Add(player);
                }
                player.MediaOpened += (_, _) =>
                {
                    lock (sync)
                    {
                        if (effects.Contains(player))
                            player.Play();
                        else
                        {
                            try { player.Close(); }
                            catch (Exception) { }
                        }
                    }
                };
                player.MediaEnded += (_, _) => ReleaseEffect(player);
                player.MediaFailed += (_, _) => ReleaseEffect(player);
                player.Open(new Uri(Path.Combine(AppContext.BaseDirectory, "Audio", file)));
            }
            catch (Exception)
            {
                // Audio is optional; graphics and gameplay continue if a file or device is unavailable.
            }
        }
    }

    private void ReleaseEffect(MediaPlayer player)
    {
        lock (sync)
        {
            effects.Remove(player);
            combatEffects.Remove(player);
            try { player.Close(); }
            catch (Exception) { }
        }
    }

    private static bool IsCombatEffect(string cue) => cue.Equals("rifle", StringComparison.OrdinalIgnoreCase)
        || cue.Equals("plasma", StringComparison.OrdinalIgnoreCase)
        || cue.Equals("sword", StringComparison.OrdinalIgnoreCase)
        || cue.Equals("impact", StringComparison.OrdinalIgnoreCase)
        || cue.Equals("ability", StringComparison.OrdinalIgnoreCase)
        || cue.Equals("portal", StringComparison.OrdinalIgnoreCase)
        || cue.Equals("pickup", StringComparison.OrdinalIgnoreCase);

    private void StopCombatEffects()
    {
        lock (sync)
        {
            foreach (MediaPlayer player in new List<MediaPlayer>(combatEffects))
            {
                effects.Remove(player);
                combatEffects.Remove(player);
                try { player.Stop(); }
                catch (Exception) { }
                try { player.Close(); }
                catch (Exception) { }
            }
        }
    }

    private void StartMusic(string mode)
    {
        if (mode.Equals("off", StringComparison.OrdinalIgnoreCase) || !NexusAudioCues.MusicEnabled)
        {
            StopMusic();
            return;
        }

        bool battle = mode.Equals("battle", StringComparison.OrdinalIgnoreCase);
        currentMusicMode = battle ? "battle" : "menu";
        string file = battle
            ? (NexusAudioCues.BattleTrack == 0 ? "Nexus_Battle_Colossal.wav" : "Nexus_Battle_Boss.wav")
            : (NexusAudioCues.MenuTrack == 0 ? "Nexus_Menu_Laments.mp3" : "Nexus_Menu_DarkIntro.wav");
        if (file.Equals(currentMusic, StringComparison.OrdinalIgnoreCase) && music is not null)
        {
            music.Volume = NexusAudioCues.MusicVolume;
            return;
        }

        StopMusic();
        try
        {
            var player = new MediaPlayer { Volume = NexusAudioCues.MusicVolume };
            player.MediaOpened += (_, _) => player.Play();
            player.MediaEnded += (_, _) =>
            {
                player.Position = TimeSpan.Zero;
                player.Play();
            };
            player.MediaFailed += (_, _) =>
            {
                lock (sync)
                {
                    if (music == player)
                        StopMusic();
                }
            };
            music = player;
            currentMusic = file;
            player.Open(new Uri(Path.Combine(AppContext.BaseDirectory, "Audio", file)));
        }
        catch (Exception)
        {
            StopMusic();
        }
    }

    private void StopMusic()
    {
        music?.Close();
        music = null;
        currentMusic = string.Empty;
    }

    public void Dispose()
    {
        lock (sync)
        {
            StopMusic();
            foreach (MediaPlayer player in effects)
            {
                try { player.Stop(); }
                catch (Exception) { }
                try { player.Close(); }
                catch (Exception) { }
            }
            effects.Clear();
            combatEffects.Clear();
        }
    }
}
