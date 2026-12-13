#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Input;
using Stride.Rendering;

namespace NEXUS;

/// <summary>
/// First playable NEXUS slice: a block-built mech, a kaiju target, three weapons,
/// plasma cells, a simple arena, and a lightweight on-screen HUD.
/// </summary>
public sealed class NexusArenaController : SyncScript
{
    private readonly List<Part> playerParts = new();
    private readonly List<Part> monsterParts = new();
    private readonly List<Projectile> projectiles = new();
    private readonly List<EnemyProjectile> enemyProjectiles = new();
    private readonly List<EnergyCell> energyCells = new();
    private readonly List<Entity> arenaParts = new();
    private readonly List<ArenaObstacle> arenaObstacles = new();
    private readonly List<SectorHazard> sectorHazards = new();
    private readonly List<Portal> portals = new();
    private readonly List<EffectParticle> visualEffects = new();
    private readonly List<MatchRecord> matchHistory = new();
    private readonly HashSet<int> campaignClearedMaps = new();

    private Model armorModel = null!;
    private Model jointModel = null!;
    private Model energyModel = null!;
    private Model beastModel = null!;
    private Model fireModel = null!;
    private Part? riflePart;
    private Part? plasmaCannonPart;
    private Part? fireSwordPart;
    private Part? leftArmPart;
    private Part? rightArmPart;
    private Part? leftLegPart;
    private Part? rightLegPart;
    private Part? leftThighPart;
    private Part? rightThighPart;
    private Part? leftFootPart;
    private Part? rightFootPart;
    private GameScreen screen = GameScreen.MainMenu;
    private int menuChoice;
    private int pauseChoice;
    private int audioMenuChoice;
    private int pilotIndex;
    private int mapIndex;
    private int victories;
    private int defeats;
    private int campaignVictories;
    private int campaignDefeats;
    private int campaignStartMap;
    private int difficultyIndex = LoadDifficultyPreference();
    private string pilotCallsign = "PILOTO";
    private float playerHealthMax = 100f;
    private float pilotMoveSpeed = 4.2f;
    private float pilotDamageMultiplier = 1f;
    private float monsterHealthMax = 180f;
    private float monsterAttackDamage = 9f;
    private float difficultyDamageScale = 1f;
    private float monsterAttackIntervalScale = 1f;
    private float monsterMovementScale = 1f;

    private static readonly string[] PilotNames = { "FULGOR", "BRASA", "BASTION" };
    private static readonly string[] PilotRoles = { "Equilibrado", "Asalto veloz", "Defensa pesada" };
    private static readonly string[] PilotAbilities =
    {
        "Impulso de reactor: energia de plasma extra.",
        "Golpe igneo: dano alto con la espada de fuego.",
        "Blindaje titan: recupera integridad durante el combate."
    };
    private static readonly string[] MapNames = { "Puerto de Ceniza", "Cordillera Roja", "Abismo Glacial" };
    private static readonly string[] MonsterNames = { "ABISARIO", "IGNIVAR", "NIVALITH" };
    private static readonly string[] DifficultyNames = { "Cadete", "Veterano", "Titan" };
    private static readonly string[] MapDescriptions =
    {
        "Ruinas costeras, balizas y charcos electrificados.",
        "Cañones volcánicos y grietas de lava peligrosa.",
        "Hielo oscuro que ralentiza la máquina."
    };
    private static readonly Keys[] LetterKeys =
    {
        Keys.A, Keys.B, Keys.C, Keys.D, Keys.E, Keys.F, Keys.G, Keys.H, Keys.I,
        Keys.J, Keys.K, Keys.L, Keys.M, Keys.N, Keys.O, Keys.P, Keys.Q, Keys.R,
        Keys.S, Keys.T, Keys.U, Keys.V, Keys.W, Keys.X, Keys.Y, Keys.Z
    };
    private static readonly Keys[] DigitKeys =
    {
        Keys.D0, Keys.D1, Keys.D2, Keys.D3, Keys.D4,
        Keys.D5, Keys.D6, Keys.D7, Keys.D8, Keys.D9
    };

    private Vector3 playerPosition = new(-6f, 0f, -11f);
    private Vector3 monsterPosition = new(6f, 0f, 11f);
    private float playerYaw;
    private float monsterHealth = 180f;
    private float playerHealth = 100f;
    private float plasmaEnergy = 60f;
    private float overchargeSeconds;
    private float pilotDamageBoostSeconds;
    private float abilityCooldown;
    private float attackCooldown;
    private float monsterAbilityCooldown;
    private float monsterAttackWindup;
    private float icePulseWindup;
    private float hazardDamageCooldown;
    private float attackAnimationSeconds;
    private float weaponRecoilSeconds;
    private float movementBlend;
    private float turnDirection;
    private float cameraShakeSeconds;
    private float cameraShakeStrength;
    private float hitFeedbackSeconds;
    private float shootCooldown;
    private float elapsed;
    private float introSeconds;
    private int weapon = 1;
    private bool battleStarted;
    private bool ended;
    private bool isMoving;
    private bool isRunning;
    private bool monsterIsMoving;
    private string message = "Presiona ESPACIO cuando quieras iniciar el combate.";
    private string hitFeedbackText = string.Empty;
    private Color4 hitFeedbackColor = new(1f, 0.74f, 0.24f, 1f);

    private static readonly Vector3 CameraOffset = new(0f, 6.5f, -8f);

    public override void Start()
    {
        armorModel = Content.Load<Model>("NexusArmorCube");
        jointModel = Content.Load<Model>("NexusJointCube");
        energyModel = Content.Load<Model>("NexusEnergyCube");
        beastModel = Content.Load<Model>("NexusBeastCube");
        fireModel = Content.Load<Model>("NexusFireCube");
        LoadMatchHistory();

        BuildMech();
        ApplyPilotStats();
        BuildMonster();
        BuildArena();
        BuildEnergyCells();
        UpdateWeaponVisual();

        UpdateCamera();
        DebugText.Visible = true;
        DebugText.TextColor = new Color4(0.72f, 0.93f, 1f, 1f);
        NexusAudioCues.Play("music:menu");
    }

    public override void Update()
    {
        float dt = MathF.Min((float)Game.UpdateTime.Elapsed.TotalSeconds, 0.05f);
        elapsed += dt;
        if (screen != GameScreen.Paused)
            UpdateVisualEffects(dt);

        if (screen != GameScreen.Battle)
        {
            if (screen == GameScreen.Exploration)
            {
                ReadExplorationInput(dt);
                UpdateEnergyCells();
                UpdateSectorHazards(dt, inCombat: false);
                UpdateParts();
                UpdateCamera();
                DrawExplorationHud();
                return;
            }

            ReadMenuInput();
            UpdateParts();
            UpdateCamera();
            DrawMenu();
            return;
        }

        if (Input.HasKeyboard && Input.IsKeyPressed(Keys.Escape))
        {
            screen = GameScreen.Paused;
            pauseChoice = 0;
            NexusAudioCues.StopCombatEffects();
            NexusAudioCues.Play("music:pause");
            isMoving = false;
            isRunning = false;
            monsterIsMoving = false;
            turnDirection = 0f;
            return;
        }

        if (ended && Input.HasKeyboard && Input.IsKeyPressed(Keys.R))
        {
            if (monsterHealth <= 0f && campaignVictories >= MapNames.Length)
            {
                campaignVictories = 0;
                campaignDefeats = 0;
                campaignClearedMaps.Clear();
                SelectMap(campaignStartMap);
                StartBattle();
            }
            else
            {
                ResetBattle();
            }
        }

        if (ended && Input.HasKeyboard && Input.IsKeyPressed(Keys.Enter))
        {
            if (monsterHealth <= 0f && campaignVictories < MapNames.Length)
            {
                SelectMap((mapIndex + 1) % MapNames.Length);
                StartBattle();
            }
            else
            {
                screen = GameScreen.MainMenu;
                menuChoice = 3;
                NexusAudioCues.Play("music:menu");
            }
            return;
        }

        if (!ended)
        {
            if (introSeconds > 0f)
            {
                introSeconds = MathF.Max(0f, introSeconds - dt);
                UpdatePortalVisuals();
                if (introSeconds <= 0f)
                {
                    ClearPortals();
                    message = "¡Entrada completada! Pulsa ESPACIO para iniciar el combate.";
                }
            }
            else
            {
                ReadInput(dt);
                Vector3 monsterBeforeUpdate = monsterPosition;
                UpdateMonster(dt);
                monsterIsMoving = Vector3.DistanceSquared(monsterBeforeUpdate, monsterPosition) > 0.0001f;
                UpdateProjectiles(dt);
                UpdateEnemyProjectiles(dt);
                UpdateEnergyCells();
                UpdateSectorHazards(dt, inCombat: true);
            }
        }
        else
        {
            isMoving = false;
            isRunning = false;
            monsterIsMoving = false;
        }

        UpdateParts();
        UpdateCamera();
        DrawHud();
    }

    private void ReadMenuInput()
    {
        if (!Input.HasKeyboard)
            return;

        if (Input.IsKeyPressed(Keys.Escape) || (Input.IsKeyPressed(Keys.Back) && screen != GameScreen.PilotName))
        {
            if (screen == GameScreen.MainMenu)
                return;
            if (screen == GameScreen.Paused)
            {
                screen = GameScreen.Battle;
                NexusAudioCues.Play("music:resume");
                return;
            }
            if (screen == GameScreen.Exploration)
            {
                EndExploration();
                return;
            }
            bool wasAudioSettings = screen == GameScreen.AudioSettings;
            screen = GameScreen.MainMenu;
            menuChoice = 0;
            if (wasAudioSettings)
                NexusAudioCues.Play("music:menu");
            return;
        }

        if (screen == GameScreen.MainMenu)
        {
            if (Input.IsKeyPressed(Keys.Up)) menuChoice = (menuChoice + 4) % 5;
            if (Input.IsKeyPressed(Keys.Down)) menuChoice = (menuChoice + 1) % 5;
            if (Input.IsKeyPressed(Keys.D1)) menuChoice = 0;
            if (Input.IsKeyPressed(Keys.D2)) menuChoice = 1;
            if (Input.IsKeyPressed(Keys.D3)) menuChoice = 2;
            if (Input.IsKeyPressed(Keys.D4)) menuChoice = 3;
            if (Input.IsKeyPressed(Keys.D5)) menuChoice = 4;
            if (Input.IsKeyPressed(Keys.Enter) || Input.IsKeyPressed(Keys.Space))
            {
                switch (menuChoice)
                {
                    case 0:
                        campaignVictories = 0;
                        campaignDefeats = 0;
                        campaignClearedMaps.Clear();
                        screen = GameScreen.PilotSelect;
                        break;
                    case 1: StartExploration(); break;
                    case 2: screen = GameScreen.Details; break;
                    case 3: screen = GameScreen.History; break;
                    default: screen = GameScreen.AudioSettings; break;
                }
            }
            return;
        }

        if (screen == GameScreen.AudioSettings)
        {
            if (Input.IsKeyPressed(Keys.Up)) audioMenuChoice = (audioMenuChoice + 4) % 5;
            if (Input.IsKeyPressed(Keys.Down)) audioMenuChoice = (audioMenuChoice + 1) % 5;
            if (Input.IsKeyPressed(Keys.Left) || Input.IsKeyPressed(Keys.Q)) AdjustAudioSetting(-1);
            if (Input.IsKeyPressed(Keys.Right) || Input.IsKeyPressed(Keys.E)) AdjustAudioSetting(1);
            if ((Input.IsKeyPressed(Keys.Enter) || Input.IsKeyPressed(Keys.Space)) && audioMenuChoice == 4)
                NexusAudioCues.ToggleMusic();
            return;
        }

        if (screen == GameScreen.Paused)
        {
            if (Input.IsKeyPressed(Keys.Up)) pauseChoice = (pauseChoice + 2) % 3;
            if (Input.IsKeyPressed(Keys.Down)) pauseChoice = (pauseChoice + 1) % 3;
            if (Input.IsKeyPressed(Keys.Enter) || Input.IsKeyPressed(Keys.Space))
            {
                switch (pauseChoice)
                {
                    case 0:
                        screen = GameScreen.Battle;
                        NexusAudioCues.Play("music:resume");
                        break;
                    case 1:
                        StartBattle();
                        break;
                    default:
                        ClearPortals();
                        screen = GameScreen.MainMenu;
                        menuChoice = 0;
                        NexusAudioCues.Play("music:menu");
                        break;
                }
            }
            return;
        }

        if (screen == GameScreen.PilotSelect)
        {
            if (Input.IsKeyPressed(Keys.Left) || Input.IsKeyPressed(Keys.Q)) SelectPilot(pilotIndex - 1);
            if (Input.IsKeyPressed(Keys.Right) || Input.IsKeyPressed(Keys.E)) SelectPilot(pilotIndex + 1);
            if (Input.IsKeyPressed(Keys.D1)) SelectPilot(0);
            if (Input.IsKeyPressed(Keys.D2)) SelectPilot(1);
            if (Input.IsKeyPressed(Keys.D3)) SelectPilot(2);
            if (Input.IsKeyPressed(Keys.Enter) || Input.IsKeyPressed(Keys.Space))
            {
                pilotCallsign = string.Empty;
                screen = GameScreen.PilotName;
            }
            return;
        }

        if (screen == GameScreen.PilotName)
        {
            if (Input.IsKeyPressed(Keys.Back) && pilotCallsign.Length > 0)
                pilotCallsign = pilotCallsign[..^1];

            bool shift = Input.IsKeyDown(Keys.LeftShift) || Input.IsKeyDown(Keys.RightShift);
            for (int i = 0; i < LetterKeys.Length && pilotCallsign.Length < 12; i++)
            {
                if (Input.IsKeyPressed(LetterKeys[i]))
                    pilotCallsign += shift ? (char)('A' + i) : (char)('a' + i);
            }
            for (int i = 0; i < DigitKeys.Length && pilotCallsign.Length < 12; i++)
            {
                if (Input.IsKeyPressed(DigitKeys[i]))
                    pilotCallsign += (char)('0' + i);
            }
            if (Input.IsKeyPressed(Keys.Enter))
            {
                if (string.IsNullOrWhiteSpace(pilotCallsign))
                    pilotCallsign = "PILOTO";
                screen = GameScreen.MapSelect;
            }
            return;
        }

        if (screen == GameScreen.MapSelect)
        {
            if (Input.IsKeyPressed(Keys.Left) || Input.IsKeyPressed(Keys.Q)) SelectMap(mapIndex - 1);
            if (Input.IsKeyPressed(Keys.Right) || Input.IsKeyPressed(Keys.E)) SelectMap(mapIndex + 1);
            if (Input.IsKeyPressed(Keys.Up)) SetDifficulty(difficultyIndex - 1);
            if (Input.IsKeyPressed(Keys.Down)) SetDifficulty(difficultyIndex + 1);
            if (Input.IsKeyPressed(Keys.D1)) SelectMap(0);
            if (Input.IsKeyPressed(Keys.D2)) SelectMap(1);
            if (Input.IsKeyPressed(Keys.D3)) SelectMap(2);
            if (Input.IsKeyPressed(Keys.Enter) || Input.IsKeyPressed(Keys.Space))
            {
                campaignStartMap = mapIndex;
                StartBattle();
            }
            return;
        }

        if (Input.IsKeyPressed(Keys.Enter) || Input.IsKeyPressed(Keys.Space))
        {
            screen = GameScreen.MainMenu;
            NexusAudioCues.Play("music:menu");
        }
    }

    private void AdjustAudioSetting(int direction)
    {
        switch (audioMenuChoice)
        {
            case 0: NexusAudioCues.SetMenuTrack(NexusAudioCues.MenuTrack + direction); break;
            case 1: NexusAudioCues.SetBattleTrack(NexusAudioCues.BattleTrack + direction); break;
            case 2: NexusAudioCues.SetMusicVolume(NexusAudioCues.MusicVolume + direction * 0.1f); break;
            case 3: NexusAudioCues.SetEffectsVolume(NexusAudioCues.EffectsVolume + direction * 0.1f); break;
            case 4: NexusAudioCues.ToggleMusic(); break;
        }
    }

    private void SelectPilot(int requestedPilot)
    {
        pilotIndex = ((requestedPilot % PilotNames.Length) + PilotNames.Length) % PilotNames.Length;
        ApplyPilotStats();

        foreach (Part part in playerParts)
            RemoveEntity(part.Entity);
        playerParts.Clear();
        riflePart = null;
        plasmaCannonPart = null;
        fireSwordPart = null;
        leftArmPart = null;
        rightArmPart = null;
        leftLegPart = null;
        rightLegPart = null;
        leftThighPart = null;
        rightThighPart = null;
        leftFootPart = null;
        rightFootPart = null;

        BuildMech();
        UpdateWeaponVisual();
    }

    private void ApplyPilotStats()
    {
        playerHealthMax = pilotIndex switch { 1 => 85f, 2 => 130f, _ => 100f };
        pilotMoveSpeed = pilotIndex switch { 1 => 5.2f, 2 => 3.6f, _ => 4.2f };
        pilotDamageMultiplier = pilotIndex switch { 1 => 1.2f, 2 => 1.1f, _ => 1f };
    }

    private void SelectMap(int requestedMap)
    {
        mapIndex = ((requestedMap % MapNames.Length) + MapNames.Length) % MapNames.Length;
        foreach (Part part in monsterParts)
            RemoveEntity(part.Entity);
        monsterParts.Clear();
        monsterPosition = GetMonsterStartPosition();
        BuildMonster();

        foreach (Entity part in arenaParts)
            RemoveEntity(part);
        arenaParts.Clear();
        arenaObstacles.Clear();
        BuildArena();
    }

    private static string MonsterAbilityName(int sector) => sector switch
    {
        0 => "embestida de profundidad",
        1 => "proyectiles de magma",
        _ => "pulso glacial expansivo"
    };

    private Vector3 GetMonsterStartPosition() => mapIndex switch
    {
        1 => new Vector3(7f, 0f, 11f),
        2 => new Vector3(-6f, 0f, 12f),
        _ => new Vector3(6f, 0f, 11f)
    };

    private void StartExploration()
    {
        foreach (EnergyCell cell in energyCells)
            RemoveEntity(cell.Entity);
        energyCells.Clear();
        BuildEnergyCells();
        foreach (Part part in monsterParts)
            RemoveEntity(part.Entity);
        monsterParts.Clear();
        playerPosition = new Vector3(-6f, 0f, -11f);
        playerHealth = playerHealthMax;
        plasmaEnergy = 60f;
        overchargeSeconds = 0f;
        screen = GameScreen.Exploration;
        message = "Recorre el sector y encuentra las celdas de energia.";
        NexusAudioCues.Play("music:menu");
    }

    private void EndExploration()
    {
        monsterPosition = mapIndex switch
        {
            1 => new Vector3(7f, 0f, 11f),
            2 => new Vector3(-6f, 0f, 12f),
            _ => new Vector3(6f, 0f, 11f)
        };
        BuildMonster();
        screen = GameScreen.MainMenu;
        menuChoice = 0;
        NexusAudioCues.Play("music:menu");
    }

    private void ReadExplorationInput(float dt)
    {
        if (!Input.HasKeyboard)
            return;
        if (Input.IsKeyPressed(Keys.Escape) || Input.IsKeyPressed(Keys.Back))
        {
            EndExploration();
            return;
        }

        turnDirection = (Input.IsKeyDown(Keys.D) ? 1f : 0f) - (Input.IsKeyDown(Keys.A) ? 1f : 0f);
        playerYaw += turnDirection * 2.4f * dt;
        Quaternion facing = Quaternion.RotationY(playerYaw);
        Vector3 forward = Vector3.Transform(Vector3.UnitZ, facing);
        Vector3 right = Vector3.Transform(Vector3.UnitX, facing);
        Vector3 movement = Vector3.Zero;
        if (Input.IsKeyDown(Keys.W) || Input.IsKeyDown(Keys.Up)) movement += forward;
        if (Input.IsKeyDown(Keys.S) || Input.IsKeyDown(Keys.Down)) movement -= forward;
        if (Input.IsKeyDown(Keys.Right)) movement += right;
        if (Input.IsKeyDown(Keys.Left)) movement -= right;
        if (movement.LengthSquared() > 1f)
            movement.Normalize();

        isRunning = Input.IsKeyDown(Keys.LeftShift) || Input.IsKeyDown(Keys.RightShift);
        float speed = isRunning ? pilotMoveSpeed * 1.45f : pilotMoveSpeed;
        Vector3 previousPosition = playerPosition;
        MovePlayer(movement, speed, dt);
        UpdateMovementAnimation(previousPosition);
    }

    private void DrawExplorationHud()
    {
        DebugText.Print($"EXPLORACION | {MapNames[mapIndex].ToUpperInvariant()}", new Int2(24, 20));
        DebugText.Print($"MAQUINA: {PilotNames[pilotIndex]}    INTEGRIDAD: {playerHealth:0}/{playerHealthMax:0}", new Int2(24, 48));
        DebugText.Print($"PLASMA: {plasmaEnergy:0}/100    CELDAS RESTANTES: {energyCells.Count}", new Int2(24, 76));
        DebugText.Print("W/S avanzar/retroceder | A/D girar | flechas laterales: desplazamiento", new Int2(24, 104));
        DebugText.Print("SHIFT correr | recoge celdas azules | ESC volver al menu", new Int2(24, 132));
    }

    private void StartBattle()
    {
        RemoveProjectilesAndCells();
        foreach (Part part in monsterParts)
            RemoveEntity(part.Entity);
        monsterParts.Clear();

        monsterPosition = mapIndex switch
        {
            1 => new Vector3(7f, 0f, 11f),
            2 => new Vector3(-6f, 0f, 12f),
            _ => new Vector3(6f, 0f, 11f)
        };
        // Battles last longer so the player has time to use movement, weapons and hazards.
        float healthScale = difficultyIndex switch { 0 => 0.8f, 2 => 1.25f, _ => 1f };
        difficultyDamageScale = difficultyIndex switch { 0 => 0.7f, 2 => 1.3f, _ => 1f };
        monsterAttackIntervalScale = difficultyIndex switch { 0 => 1.3f, 2 => 0.78f, _ => 1f };
        monsterMovementScale = difficultyIndex switch { 0 => 0.85f, 2 => 1.18f, _ => 1f };
        monsterHealthMax = (mapIndex switch { 1 => 320f, 2 => 280f, _ => 300f }) * healthScale;
        monsterAttackDamage = (mapIndex switch { 1 => 12f, 2 => 8f, _ => 9f }) * difficultyDamageScale;
        monsterHealth = monsterHealthMax;
        BuildMonster();

        foreach (Entity part in arenaParts)
            RemoveEntity(part);
        arenaParts.Clear();
        arenaObstacles.Clear();
        BuildArena();
        BuildEnergyCells();
        playerPosition = new Vector3(-6f, 0f, -11f);
        playerYaw = 0f;
        playerHealth = playerHealthMax;
        plasmaEnergy = 60f;
        overchargeSeconds = 0f;
        pilotDamageBoostSeconds = 0f;
        abilityCooldown = 0f;
        monsterAbilityCooldown = 0f;
        monsterAttackWindup = 0f;
        icePulseWindup = 0f;
        cameraShakeSeconds = 0f;
        cameraShakeStrength = 0f;
        hitFeedbackSeconds = 0f;
        hazardDamageCooldown = 0f;
        introSeconds = 3f;
        attackAnimationSeconds = 0f;
        isMoving = false;
        isRunning = false;
        monsterIsMoving = false;
        battleStarted = false;
        ended = false;
        ClearPortals();
        CreatePortal(playerPosition + new Vector3(0f, 2.3f, -5f), energyModel, "Portal azul de ingreso");
        Model monsterPortalModel = mapIndex == 2 ? energyModel : fireModel;
        CreatePortal(monsterPosition + new Vector3(0f, 2.3f, 5f), monsterPortalModel, "Portal de la bestia");
        screen = GameScreen.Battle;
        message = $"¡{pilotCallsign} entra al combate! Los portales se están abriendo.";
        NexusAudioCues.Play("music:battle");
        NexusAudioCues.Play("portal");
        SpawnBurst(playerPosition + new Vector3(0f, 1.6f, -1.4f), energyModel, 14, 0.25f, 4.5f, 0.65f);
        SpawnBurst(monsterPosition + new Vector3(0f, 2f, 1.3f), mapIndex == 2 ? energyModel : fireModel, 18, 0.3f, 5.2f, 0.8f);
    }

    private void DrawMenu()
    {
        DebugText.Print("NEXUS", new Int2(30, 22), new Color4(0.15f, 0.85f, 1f, 1f));
        DebugText.Print("PROTOCOLO TITAN | DEFENSA DE LA HUMANIDAD", new Int2(30, 49), new Color4(1f, 0.49f, 0.16f, 1f));
        if (screen == GameScreen.MainMenu)
        {
            string[] options = { "Iniciar combate", "Exploracion", "Detalles", "Historial", "Audio y musica" };
            DebugText.Print("MENU PRINCIPAL", new Int2(30, 80));
            for (int i = 0; i < options.Length; i++)
                DebugText.Print($"{(menuChoice == i ? ">" : " ")} {i + 1}. {options[i]}", new Int2(30, 120 + i * 30), menuChoice == i ? new Color4(0.15f, 0.9f, 1f, 1f) : new Color4(0.78f, 0.86f, 0.92f, 1f));
            DebugText.Print("Flechas arriba/abajo y ENTER para elegir.", new Int2(30, 290));
            return;
        }

        if (screen == GameScreen.AudioSettings)
        {
            string[] audioRows =
            {
                $"Musica de menu: {(NexusAudioCues.MenuTrack == 0 ? "Laments of the War" : "Dark Intro")}",
                $"Musica de combate: {(NexusAudioCues.BattleTrack == 0 ? "Colossal Boss Battle Theme" : "Boss Battle Music")}",
                $"Volumen de musica: {NexusAudioCues.MusicVolume * 100:0}%",
                $"Volumen de efectos: {NexusAudioCues.EffectsVolume * 100:0}%",
                $"Musica: {(NexusAudioCues.MusicEnabled ? "ACTIVADA" : "SILENCIO")}" 
            };
            DebugText.Print("AUDIO Y MUSICA", new Int2(30, 80), new Color4(1f, 0.49f, 0.16f, 1f));
            for (int i = 0; i < audioRows.Length; i++)
                DebugText.Print($"{(audioMenuChoice == i ? ">" : " ")} {audioRows[i]}", new Int2(30, 125 + i * 34), audioMenuChoice == i ? new Color4(0.15f, 0.9f, 1f, 1f) : new Color4(0.78f, 0.86f, 0.92f, 1f));
            DebugText.Print("IZQ/DER o Q/E para cambiar | ENTER activa/silencia", new Int2(30, 320));
            DebugText.Print("Las selecciones se guardan en este equipo. ESC para volver.", new Int2(30, 350));
            return;
        }

        if (screen == GameScreen.PilotSelect)
        {
            DebugText.Print("ELIGE TU MAQUINA", new Int2(30, 80));
            DebugText.Print($"{pilotIndex + 1}/3  {PilotNames[pilotIndex]} - {PilotRoles[pilotIndex]}", new Int2(30, 125), new Color4(0.15f, 0.9f, 1f, 1f));
            DebugText.Print(PilotAbilities[pilotIndex], new Int2(30, 160));
            DebugText.Print($"Integridad: {playerHealthMax:0} | Velocidad: {pilotMoveSpeed:0.0} | Dano: x{pilotDamageMultiplier:0.0}", new Int2(30, 195));
            DebugText.Print("Q/E o flechas para elegir | ENTER para continuar | ESC para volver", new Int2(30, 240));
            return;
        }

        if (screen == GameScreen.MapSelect)
        {
            DebugText.Print("ELIGE EL SECTOR", new Int2(30, 80));
            DebugText.Print($"{mapIndex + 1}/3  {MapNames[mapIndex]}", new Int2(30, 125), new Color4(1f, 0.49f, 0.16f, 1f));
            DebugText.Print(MapDescriptions[mapIndex], new Int2(30, 160));
            DebugText.Print($"Rival: {MonsterNames[mapIndex]}", new Int2(30, 195));
            DebugText.Print($"Amenaza: {MonsterAbilityName(mapIndex)}", new Int2(30, 225));
            DebugText.Print($"Dificultad: {DifficultyNames[difficultyIndex]}", new Int2(30, 260), new Color4(0.15f, 0.9f, 1f, 1f));
            DebugText.Print("IZQ/DER o Q/E: sector | ARRIBA/ABAJO: dificultad", new Int2(30, 295));
            DebugText.Print("ENTER combate | ESC volver", new Int2(30, 325));
            return;
        }

        if (screen == GameScreen.PilotName)
        {
            DebugText.Print("ESCRIBE TU NOMBRE DE PILOTO", new Int2(30, 80));
            DebugText.Print(string.IsNullOrEmpty(pilotCallsign) ? "_" : pilotCallsign + "_", new Int2(30, 130));
            DebugText.Print("Usa letras y numeros (maximo 12 caracteres).", new Int2(30, 175));
            DebugText.Print("RETROCESO borra | ENTER confirma | ESC vuelve", new Int2(30, 215));
            return;
        }

        if (screen == GameScreen.Exploration)
        {
            DebugText.Print("EXPLORACION", new Int2(30, 80));
            DebugText.Print($"SECTOR: {MapNames[mapIndex]} | MAQUINA: {PilotNames[pilotIndex]}", new Int2(30, 125));
            DebugText.Print("Explora la arena y recoge celdas azules para recargar el plasma.", new Int2(30, 160));
            DebugText.Print("W/S avanzar | A/D girar | SHIFT correr | ESC volver al menu", new Int2(30, 195));
            return;
        }

        if (screen == GameScreen.Paused)
        {
            string[] options = { "Continuar combate", "Reiniciar sector", "Salir al menu" };
            DebugText.Print("COMBATE EN PAUSA", new Int2(30, 80), new Color4(1f, 0.49f, 0.16f, 1f));
            DebugText.Print($"Mision {mapIndex + 1}/3 | {MapNames[mapIndex]}", new Int2(30, 115));
            for (int i = 0; i < options.Length; i++)
                DebugText.Print($"{(pauseChoice == i ? ">" : " ")} {options[i]}", new Int2(30, 160 + i * 36), pauseChoice == i ? new Color4(0.15f, 0.9f, 1f, 1f) : new Color4(0.78f, 0.86f, 0.92f, 1f));
            DebugText.Print("ENTER selecciona | ESC continua", new Int2(30, 285));
            return;
        }

        if (screen == GameScreen.Details)
        {
            DebugText.Print("DETALLES DE NEXUS", new Int2(30, 80));
            DebugText.Print("Tres maquinas, tres sectores y tres bestias con estilos distintos.", new Int2(30, 125));
            DebugText.Print("Rifle de pulso, cannon de plasma y espada de fuego.", new Int2(30, 160));
            DebugText.Print("Pulsa ENTER o ESC para volver al menu.", new Int2(30, 205));
            return;
        }

        DebugText.Print("HISTORIAL DE PARTIDAS", new Int2(30, 80));
        DebugText.Print($"Victorias: {victories} | Derrotas: {defeats} | Total: {matchHistory.Count}", new Int2(30, 125));
        if (matchHistory.Count == 0)
        {
            DebugText.Print("Aun no hay partidas guardadas.", new Int2(30, 165));
        }
        else
        {
            int visibleCount = Math.Min(6, matchHistory.Count);
            for (int i = 0; i < visibleCount; i++)
            {
                MatchRecord record = matchHistory[i];
                DebugText.Print($"{i + 1}. {record.Resultado} | {record.Nombre}/{record.Maquina} | {record.Sector} | {record.Dificultad} | {record.Fecha}", new Int2(30, 160 + i * 25));
            }
        }
        DebugText.Print("Pulsa ENTER o ESC para volver al menu.", new Int2(30, 330));
    }

    private void LoadMatchHistory()
    {
        try
        {
            string path = GetMatchHistoryPath();
            if (!File.Exists(path))
                return;

            List<MatchRecord>? savedHistory = JsonSerializer.Deserialize<List<MatchRecord>>(File.ReadAllText(path));
            if (savedHistory is null)
                return;

            matchHistory.Clear();
            matchHistory.AddRange(savedHistory);
            foreach (MatchRecord record in matchHistory)
            {
                if (record.Resultado == "VICTORIA") victories++;
                else if (record.Resultado == "DERROTA") defeats++;
            }
        }
        catch (Exception)
        {
            matchHistory.Clear();
            victories = 0;
            defeats = 0;
        }
    }

    private void SaveMatchHistory()
    {
        try
        {
            string path = GetMatchHistoryPath();
            string? directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            File.WriteAllText(path, JsonSerializer.Serialize(matchHistory, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception)
        {
            message = "No se pudo guardar el historial en este equipo.";
        }
    }

    private static string GetMatchHistoryPath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NEXUS", "match-history.json");
    }

    private void SetDifficulty(int requestedDifficulty)
    {
        difficultyIndex = Math.Clamp(requestedDifficulty, 0, DifficultyNames.Length - 1);
        try
        {
            string path = GetDifficultyPath();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(new { difficulty = difficultyIndex }));
        }
        catch (Exception) { }
    }

    private static int LoadDifficultyPreference()
    {
        try
        {
            string path = GetDifficultyPath();
            if (File.Exists(path))
            {
                using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
                if (document.RootElement.TryGetProperty("difficulty", out JsonElement value))
                    return Math.Clamp(value.GetInt32(), 0, 2);
            }
        }
        catch (Exception) { }
        return 1;
    }

    private static string GetDifficultyPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NEXUS", "game-settings.json");

    private void RecordMatch(bool won)
    {
        var record = new MatchRecord
        {
            Resultado = won ? "VICTORIA" : "DERROTA",
            Nombre = pilotCallsign,
            Maquina = PilotNames[pilotIndex],
            Sector = MapNames[mapIndex],
            Dificultad = DifficultyNames[difficultyIndex],
            Fecha = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
        };
        matchHistory.Insert(0, record);
        if (matchHistory.Count > 100)
            matchHistory.RemoveRange(100, matchHistory.Count - 100);

        if (won) victories++;
        else defeats++;
        if (won)
        {
            campaignClearedMaps.Add(mapIndex);
            campaignVictories = campaignClearedMaps.Count;
        }
        else
        {
            campaignDefeats++;
        }
        NexusAudioCues.Play(won ? "victory" : "defeat");
        SaveMatchHistory();
    }

    private enum GameScreen
    {
        MainMenu,
        PilotSelect,
        PilotName,
        MapSelect,
        Exploration,
        Details,
        History,
        AudioSettings,
        Paused,
        Battle
    }

    private enum HazardType
    {
        Electric,
        Lava,
        Ice
    }

    private void ReadInput(float dt)
    {
        shootCooldown = MathF.Max(0f, shootCooldown - dt);

        if (Input.HasKeyboard)
        {
            if (Input.IsKeyPressed(Keys.D1)) SelectWeapon(1);
            if (Input.IsKeyPressed(Keys.D2)) SelectWeapon(2);
            if (Input.IsKeyPressed(Keys.D3)) SelectWeapon(3);
            if (Input.IsKeyPressed(Keys.F)) ActivatePilotAbility();
            if (Input.IsKeyPressed(Keys.Q)) SelectWeapon(weapon - 1);
            if (Input.IsKeyPressed(Keys.E) || Input.IsKeyPressed(Keys.Tab)) SelectWeapon(weapon + 1);
            if (Input.IsKeyPressed(Keys.R))
            {
                ResetBattle();
                return;
            }

            turnDirection = (Input.IsKeyDown(Keys.D) ? 1f : 0f) - (Input.IsKeyDown(Keys.A) ? 1f : 0f);
            playerYaw += turnDirection * 2.4f * dt;
            Quaternion facing = Quaternion.RotationY(playerYaw);
            Vector3 forward = Vector3.Transform(Vector3.UnitZ, facing);
            Vector3 right = Vector3.Transform(Vector3.UnitX, facing);
            Vector3 movement = Vector3.Zero;
            if (Input.IsKeyDown(Keys.W) || Input.IsKeyDown(Keys.Up)) movement += forward;
            if (Input.IsKeyDown(Keys.S) || Input.IsKeyDown(Keys.Down)) movement -= forward;
            if (Input.IsKeyDown(Keys.Right)) movement += right;
            if (Input.IsKeyDown(Keys.Left)) movement -= right;

            if (movement.LengthSquared() > 1f)
                movement.Normalize();

            isRunning = Input.IsKeyDown(Keys.LeftShift) || Input.IsKeyDown(Keys.RightShift);
            float speed = isRunning ? pilotMoveSpeed * 1.45f : pilotMoveSpeed;
            Vector3 previousPosition = playerPosition;
            MovePlayer(movement, speed, dt);
            UpdateMovementAnimation(previousPosition);

            if (Input.IsKeyDown(Keys.Space) && shootCooldown <= 0f)
                FireWeapon();
        }

        if (Input.HasMouse)
        {
            if (Input.MouseWheelDelta > 0) SelectWeapon(weapon + 1);
            else if (Input.MouseWheelDelta < 0) SelectWeapon(weapon - 1);

            if (Input.IsMouseButtonDown(MouseButton.Left) && shootCooldown <= 0f)
                FireWeapon();
        }

        if (overchargeSeconds > 0f)
            overchargeSeconds = MathF.Max(0f, overchargeSeconds - dt);
        if (pilotDamageBoostSeconds > 0f)
            pilotDamageBoostSeconds = MathF.Max(0f, pilotDamageBoostSeconds - dt);
        attackAnimationSeconds = MathF.Max(0f, attackAnimationSeconds - dt);
        weaponRecoilSeconds = MathF.Max(0f, weaponRecoilSeconds - dt);
        abilityCooldown = MathF.Max(0f, abilityCooldown - dt);

        attackCooldown -= dt;
    }

    private void SelectWeapon(int requestedWeapon)
    {
        weapon = ((requestedWeapon - 1) % 3 + 3) % 3 + 1;
        UpdateWeaponVisual();
        message = weapon switch
        {
            1 => "Rifle de pulso seleccionado.",
            2 => "Canon de plasma seleccionado.",
            _ => "Espada de fuego seleccionada."
        };
    }

    private void ActivatePilotAbility()
    {
        if (abilityCooldown > 0f)
        {
            message = $"Habilidad recargando: {abilityCooldown:0}s.";
            return;
        }

        switch (pilotIndex)
        {
            case 0:
                overchargeSeconds = 8f;
                plasmaEnergy = 100f;
                message = "FULGOR: reactor sobrecargado. Plasma ilimitado durante 8 s.";
                break;
            case 1:
                pilotDamageBoostSeconds = 8f;
                message = "BRASA: filo incendiario activado. Danio aumentado durante 8 s.";
                break;
            default:
                float restored = MathF.Min(35f, playerHealthMax - playerHealth);
                playerHealth = MathF.Min(playerHealthMax, playerHealth + 35f);
                message = restored > 0f
                    ? $"BASTION: blindaje reparado (+{restored:0} de integridad)."
                    : "BASTION: blindaje completo; la habilidad no era necesaria.";
                break;
        }

        Model abilityEffect = pilotIndex switch { 1 => fireModel, 2 => armorModel, _ => energyModel };
        SpawnBurst(playerPosition + new Vector3(0f, 1.6f, 0f), abilityEffect, 22, 0.2f, 4.2f, 0.72f);
        ApplyCameraImpulse(0.18f, 0.1f);
        hitFeedbackText = "HABILIDAD ACTIVADA";
        hitFeedbackColor = new Color4(0.25f, 0.9f, 1f, 1f);
        hitFeedbackSeconds = 0.9f;
        NexusAudioCues.Play("ability");
        abilityCooldown = pilotIndex == 2 ? 18f : 20f;
    }

    private void UpdateWeaponVisual()
    {
        if (riflePart is not null)
            riflePart.Entity.Transform.Scale = weapon == 1 ? riflePart.Scale : Vector3.Zero;
        if (plasmaCannonPart is not null)
            plasmaCannonPart.Entity.Transform.Scale = weapon == 2 ? plasmaCannonPart.Scale : Vector3.Zero;
        if (fireSwordPart is not null)
            fireSwordPart.Entity.Transform.Scale = weapon == 3 ? fireSwordPart.Scale : Vector3.Zero;
    }

    private void ResetBattle()
    {
        RemoveProjectilesAndCells();
        playerPosition = new Vector3(-6f, 0f, -11f);
        monsterPosition = mapIndex switch
        {
            1 => new Vector3(7f, 0f, 11f),
            2 => new Vector3(-6f, 0f, 12f),
            _ => new Vector3(6f, 0f, 11f)
        };
        playerYaw = 0f;
        attackAnimationSeconds = 0f;
        isMoving = false;
        isRunning = false;
        monsterIsMoving = false;
        playerHealth = playerHealthMax;
        monsterHealth = monsterHealthMax;
        plasmaEnergy = 60f;
        overchargeSeconds = 0f;
        pilotDamageBoostSeconds = 0f;
        abilityCooldown = 0f;
        introSeconds = 0f;
        ClearPortals();
        attackCooldown = 0f;
        monsterAbilityCooldown = 0f;
        monsterAttackWindup = 0f;
        icePulseWindup = 0f;
        cameraShakeSeconds = 0f;
        cameraShakeStrength = 0f;
        hitFeedbackSeconds = 0f;
        hazardDamageCooldown = 0f;
        shootCooldown = 0f;
        battleStarted = false;
        ended = false;
        SelectWeapon(1);
        BuildEnergyCells();
        message = "Combate reiniciado. Presiona ESPACIO para comenzar.";
    }

    private void RemoveProjectilesAndCells()
    {
        foreach (Projectile shot in projectiles)
            RemoveEntity(shot.Entity);
        projectiles.Clear();

        foreach (EnergyCell cell in energyCells)
            RemoveEntity(cell.Entity);
        energyCells.Clear();

        foreach (EnemyProjectile shot in enemyProjectiles)
            RemoveEntity(shot.Entity);
        enemyProjectiles.Clear();
    }

    private void FireWeapon()
    {
        shootCooldown = weapon == 3 ? 0.55f : 0.28f;
        attackAnimationSeconds = weapon == 3 ? 0.55f : 0.2f;
        weaponRecoilSeconds = weapon == 3 ? 0f : 0.16f;
        battleStarted = true;

        if (weapon == 3)
        {
            NexusAudioCues.Play("sword");
            ApplyCameraImpulse(0.1f, 0.08f);
            SpawnBurst(playerPosition + new Vector3(0f, 1.4f, 1.1f), fireModel, 7, 0.16f, 3.8f, 0.28f);
            if (Vector3.Distance(playerPosition, monsterPosition) <= 3.8f)
                DamageMonster(42f * CurrentDamageMultiplier(), "Espada de fuego: impacto directo.");
            else
                message = "Acercate a la bestia para golpear con la espada.";
            return;
        }

        float damage;
        float projectileSpeed;
        if (weapon == 2)
        {
            if (overchargeSeconds <= 0f && plasmaEnergy < 12f)
            {
                message = "Plasma sin energia: busca una celda azul.";
                return;
            }

            if (overchargeSeconds <= 0f)
                plasmaEnergy -= 12f;
            damage = 38f * CurrentDamageMultiplier();
            projectileSpeed = 18f;
        }
        else
        {
            damage = 14f * CurrentDamageMultiplier();
            projectileSpeed = 22f;
        }

        Vector3 muzzle = playerPosition + new Vector3(0f, 1.65f, 0f)
            + Vector3.Transform(new Vector3(0.35f, 0f, 1.1f), Quaternion.RotationY(playerYaw));
        Vector3 target = monsterPosition + new Vector3(0f, 1.8f, 0f);
        Vector3 direction = target - muzzle;
        if (direction.LengthSquared() < 0.001f)
            direction = Vector3.UnitZ;
        else
            direction.Normalize();

        var projectileEntity = CreateModelEntity(
            weapon == 2 ? "Disparo de plasma" : "Disparo de rifle",
            weapon == 2 ? energyModel : fireModel,
            muzzle,
            weapon == 2 ? new Vector3(0.22f) : new Vector3(0.12f));

        projectiles.Add(new Projectile(projectileEntity, direction, projectileSpeed, damage));
        NexusAudioCues.Play(weapon == 2 ? "plasma" : "rifle");
        ApplyCameraImpulse(weapon == 2 ? 0.13f : 0.07f, weapon == 2 ? 0.11f : 0.07f);
        SpawnBurst(muzzle, weapon == 2 ? energyModel : fireModel, weapon == 2 ? 10 : 5, weapon == 2 ? 0.15f : 0.1f, 2.8f, 0.2f);
        message = weapon == 2 ? "¡Plasma disparado!" : "Rifle de pulso disparado.";
    }

    private void UpdateProjectiles(float dt)
    {
        for (int i = projectiles.Count - 1; i >= 0; i--)
        {
            Projectile shot = projectiles[i];
            shot.Remaining -= dt;
            shot.Entity.Transform.Position += shot.Direction * shot.Speed * dt;

            if (Vector3.Distance(shot.Entity.Transform.Position, monsterPosition + new Vector3(0f, 1.7f, 0f)) < 1.6f)
            {
                SpawnBurst(shot.Entity.Transform.Position, shot.Damage > 20f ? energyModel : fireModel, shot.Damage > 20f ? 16 : 9, 0.18f, 4.2f, 0.48f);
                DamageMonster(shot.Damage, shot.Damage > 20f ? "¡El plasma golpeó a la bestia!" : "Impacto de rifle.");
                RemoveEntity(shot.Entity);
                projectiles.RemoveAt(i);
            }
            else if (shot.Remaining <= 0f)
            {
                RemoveEntity(shot.Entity);
                projectiles.RemoveAt(i);
            }
        }
    }

    private void UpdateMonster(float dt)
    {
        if (!battleStarted)
            return;

        monsterAbilityCooldown = MathF.Max(0f, monsterAbilityCooldown - dt);

        if (monsterAttackWindup > 0f)
        {
            monsterAttackWindup = MathF.Max(0f, monsterAttackWindup - dt);
            if (monsterAttackWindup <= 0f)
            {
                if (mapIndex == 0)
                {
                    Vector3 charge = playerPosition - monsterPosition;
                    charge.Y = 0f;
                    float chargeDistance = charge.Length();
                    if (chargeDistance > 0.001f)
                    {
                        charge.Normalize();
                        monsterPosition += charge * MathF.Min(6f * monsterMovementScale, MathF.Max(0f, chargeDistance - 2.8f));
                    }
                    if (Vector3.Distance(playerPosition, monsterPosition) <= 4f)
                        DamagePlayer(monsterAttackDamage * 2.45f, "¡ABISARIO te alcanzó en la embestida!");
                    else
                        message = "Esquivaste la embestida de ABISARIO.";
                }
                else if (mapIndex == 1)
                {
                    FireMonsterProjectile();
                }
            }
            return;
        }

        if (mapIndex == 2 && icePulseWindup > 0f)
        {
            icePulseWindup = MathF.Max(0f, icePulseWindup - dt);
            if (icePulseWindup <= 0f)
            {
                if (Vector3.Distance(playerPosition, monsterPosition) <= 7.5f)
                    DamagePlayer(monsterAttackDamage * 2.5f, "¡NIVALITH liberó su pulso glacial!");
                else
                    message = "Esquivaste el pulso glacial de NIVALITH.";
            }
            return;
        }

        Vector3 towardPlayer = playerPosition - monsterPosition;
        towardPlayer.Y = 0f;
        float distance = towardPlayer.Length();

        if (mapIndex == 0 && monsterAbilityCooldown <= 0f && distance > 4f && distance < 18f)
        {
            monsterAbilityCooldown = 6.5f * monsterAttackIntervalScale;
            monsterAttackWindup = 0.72f;
            message = "¡ABISARIO prepara una embestida! Esquiva hacia un lado.";
            return;
        }

        if (mapIndex == 1 && monsterAbilityCooldown <= 0f && distance < 34f)
        {
            monsterAbilityCooldown = 4.2f * monsterAttackIntervalScale;
            monsterAttackWindup = 0.58f;
            message = "¡IGNIVAR carga un proyectil! Muévete para esquivarlo.";
            return;
        }

        if (mapIndex == 2 && monsterAbilityCooldown <= 0f && distance < 10f)
        {
            icePulseWindup = 0.9f;
            monsterAbilityCooldown = 7f * monsterAttackIntervalScale;
            message = "¡NIVALITH está cargando un pulso! Aléjate del monstruo.";
            return;
        }

        if (distance > 2.5f)
        {
            towardPlayer.Normalize();
            monsterPosition += towardPlayer * MathF.Min(1.3f * monsterMovementScale * dt, distance - 2.5f);
        }

        if (distance <= 3.5f && attackCooldown <= 0f)
            DamagePlayer(monsterAttackDamage, "¡La bestia te golpeó! Retrocede y usa el rifle.");
        if (distance <= 3.5f && attackCooldown <= 0f)
            attackCooldown = 1.2f * monsterAttackIntervalScale;
    }

    private void FireMonsterProjectile()
    {
        Vector3 muzzle = monsterPosition + new Vector3(0f, 2.4f, 0f);
        Vector3 direction = playerPosition + new Vector3(0f, 1f, 0f) - muzzle;
        if (direction.LengthSquared() > 0.001f) direction.Normalize();
        else direction = -Vector3.UnitZ;

        Entity entity = CreateModelEntity("Bola de fuego de IGNIVAR", fireModel, muzzle, new Vector3(0.55f));
        enemyProjectiles.Add(new EnemyProjectile(entity, direction, 13f * monsterMovementScale, monsterAttackDamage * 1.35f));
        message = "¡IGNIVAR lanzó una bola de fuego! Muévete para esquivarla.";
    }

    private void UpdateEnemyProjectiles(float dt)
    {
        for (int i = enemyProjectiles.Count - 1; i >= 0; i--)
        {
            EnemyProjectile shot = enemyProjectiles[i];
            shot.Remaining -= dt;
            shot.Entity.Transform.Position += shot.Direction * shot.Speed * dt;
            shot.Entity.Transform.Rotation = Quaternion.RotationY(elapsed * 5f);

            if (Vector3.Distance(shot.Entity.Transform.Position, playerPosition + new Vector3(0f, 1f, 0f)) < 1.15f)
            {
                DamagePlayer(shot.Damage, "La bola de fuego de IGNIVAR impactó.");
                RemoveEntity(shot.Entity);
                enemyProjectiles.RemoveAt(i);
            }
            else if (shot.Remaining <= 0f)
            {
                RemoveEntity(shot.Entity);
                enemyProjectiles.RemoveAt(i);
            }
        }
    }

    private void DamagePlayer(float damage, string feedback)
    {
        if (ended)
            return;

        playerHealth = MathF.Max(0f, playerHealth - damage);
        NexusAudioCues.Play("impact");
        SpawnBurst(playerPosition + new Vector3(0f, 1.45f, 0.35f), fireModel, 16, 0.16f, 3.6f, 0.5f);
        ApplyCameraImpulse(0.4f, 0.34f);
        hitFeedbackText = $"IMPACTO RECIBIDO  -{damage:0}";
        hitFeedbackColor = new Color4(1f, 0.3f, 0.22f, 1f);
        hitFeedbackSeconds = 0.8f;
        attackCooldown = 1.2f * monsterAttackIntervalScale;
        message = feedback;
        if (playerHealth <= 0f)
        {
            ended = true;
            NexusAudioCues.StopCombatEffects();
            NexusAudioCues.Play("defeat");
            RecordMatch(won: false);
            message = "DERROTA — la máquina quedó fuera de combate.";
        }
    }

    private void DamageMonster(float damage, string feedback)
    {
        if (ended)
            return;

        monsterHealth = MathF.Max(0f, monsterHealth - damage);
        NexusAudioCues.Play("impact");
        SpawnBurst(monsterPosition + new Vector3(0f, 2.45f, 1.2f), mapIndex == 2 ? energyModel : fireModel, monsterHealth <= 0f ? 24 : 10, 0.18f, monsterHealth <= 0f ? 6f : 3.5f, monsterHealth <= 0f ? 1f : 0.42f);
        ApplyCameraImpulse(monsterHealth <= 0f ? 0.42f : 0.16f, monsterHealth <= 0f ? 0.2f : 0.1f);
        hitFeedbackText = monsterHealth <= 0f ? "BESTIA DERROTADA" : $"IMPACTO  -{damage:0}";
        hitFeedbackColor = new Color4(1f, 0.62f, 0.22f, 1f);
        hitFeedbackSeconds = monsterHealth <= 0f ? 1.4f : 0.65f;
        message = feedback;
        if (monsterHealth <= 0f)
        {
            ended = true;
            NexusAudioCues.StopCombatEffects();
            NexusAudioCues.Play("victory");
            RecordMatch(won: true);
            message = "¡VICTORIA! La bestia ha sido derrotada.";
        }
    }

    private float CurrentDamageMultiplier()
    {
        return pilotDamageMultiplier * (pilotDamageBoostSeconds > 0f ? 1.6f : 1f);
    }

    private void BuildMech()
    {
        Model chassisModel = pilotIndex switch
        {
            1 => fireModel,
            2 => jointModel,
            _ => armorModel
        };
        Model reactorModel = pilotIndex == 1 ? fireModel : energyModel;
        float armorWidth = pilotIndex == 2 ? 1.38f : 1.18f;
        float shoulderWidth = pilotIndex == 2 ? 0.82f : 0.69f;

        // Original NEXUS silhouettes: a balanced blue vanguard, a hot orange striker,
        // and a broad, heavily plated defender.
        AddPlayerPart("Torso blindado", chassisModel, new Vector3(0f, 1.55f, 0f), new Vector3(1.15f, 1.35f, 0.7f));
        AddPlayerPart("Peto frontal segmentado", chassisModel, new Vector3(0f, 1.75f, 0.39f), new Vector3(armorWidth, 0.72f, 0.22f));
        AddPlayerPart("Reactor de pecho", reactorModel, new Vector3(0f, 1.76f, 0.57f), new Vector3(0.38f, 0.44f, 0.13f));
        AddPlayerPart("Cuello articulado", jointModel, new Vector3(0f, 2.31f, 0f), new Vector3(0.48f, 0.3f, 0.44f));
        AddPlayerPart("Cabeza blindada", chassisModel, new Vector3(0f, 2.58f, 0f), new Vector3(0.68f, 0.54f, 0.62f));
        AddPlayerPart("Visor luminoso", reactorModel, new Vector3(0f, 2.6f, 0.34f), new Vector3(0.48f, 0.14f, 0.12f));
        AddPlayerPart("Cresta del casco", pilotIndex == 1 ? fireModel : jointModel, new Vector3(0f, 2.99f, -0.02f), new Vector3(pilotIndex == 2 ? 0.48f : 0.2f, 0.34f, 0.22f));
        AddPlayerPart("Hombro izquierdo", chassisModel, new Vector3(-0.9f, 2.05f, 0f), new Vector3(shoulderWidth, 0.62f, 0.78f));
        AddPlayerPart("Hombro derecho", chassisModel, new Vector3(0.9f, 2.05f, 0f), new Vector3(shoulderWidth, 0.62f, 0.78f));
        AddPlayerPart("Placa hombro izquierdo", pilotIndex == 1 ? fireModel : chassisModel, new Vector3(-0.94f, 2.33f, 0.08f), new Vector3(0.62f, 0.18f, 0.58f));
        AddPlayerPart("Placa hombro derecho", pilotIndex == 1 ? fireModel : chassisModel, new Vector3(0.94f, 2.33f, 0.08f), new Vector3(0.62f, 0.18f, 0.58f));
        leftArmPart = AddPlayerPart("Brazo izquierdo", jointModel, new Vector3(-1.06f, 1.38f, 0.08f), new Vector3(0.44f, 0.84f, 0.5f));
        rightArmPart = AddPlayerPart("Brazo derecho", jointModel, new Vector3(1.06f, 1.38f, 0.08f), new Vector3(0.44f, 0.84f, 0.5f));
        AddPlayerPart("Guantelete izquierdo", chassisModel, new Vector3(-1.08f, 0.92f, 0.2f), new Vector3(0.52f, 0.42f, 0.58f));
        AddPlayerPart("Guantelete derecho", chassisModel, new Vector3(1.08f, 0.92f, 0.2f), new Vector3(0.52f, 0.42f, 0.58f));
        AddPlayerPart("Mochila de reactor", jointModel, new Vector3(0f, 1.72f, -0.48f), new Vector3(0.76f, 0.9f, 0.34f));
        AddPlayerPart("Propulsor izquierdo", reactorModel, new Vector3(-0.48f, 1.95f, -0.69f), new Vector3(0.2f, 0.58f, 0.22f));
        AddPlayerPart("Propulsor derecho", reactorModel, new Vector3(0.48f, 1.95f, -0.69f), new Vector3(0.2f, 0.58f, 0.22f));
        AddPlayerPart("Cadera blindada", jointModel, new Vector3(0f, 0.82f, 0f), new Vector3(0.94f, 0.42f, 0.62f));
        leftThighPart = AddPlayerPart("Muslo izquierdo", chassisModel, new Vector3(-0.43f, 0.43f, 0f), new Vector3(0.5f, 0.72f, 0.56f));
        rightThighPart = AddPlayerPart("Muslo derecho", chassisModel, new Vector3(0.43f, 0.43f, 0f), new Vector3(0.5f, 0.72f, 0.56f));
        leftLegPart = AddPlayerPart("Greba izquierda", pilotIndex == 2 ? chassisModel : jointModel, new Vector3(-0.43f, 0.28f, 0.18f), new Vector3(0.48f, 0.62f, 0.62f));
        rightLegPart = AddPlayerPart("Greba derecha", pilotIndex == 2 ? chassisModel : jointModel, new Vector3(0.43f, 0.28f, 0.18f), new Vector3(0.48f, 0.62f, 0.62f));
        AddPlayerPart("Rodillera izquierda", reactorModel, new Vector3(-0.43f, 0.48f, 0.49f), new Vector3(0.24f, 0.22f, 0.12f));
        AddPlayerPart("Rodillera derecha", reactorModel, new Vector3(0.43f, 0.48f, 0.49f), new Vector3(0.24f, 0.22f, 0.12f));
        leftFootPart = AddPlayerPart("Pie izquierdo", jointModel, new Vector3(-0.46f, 0.1f, 0.25f), new Vector3(0.66f, 0.25f, 0.88f));
        rightFootPart = AddPlayerPart("Pie derecho", jointModel, new Vector3(0.46f, 0.1f, 0.25f), new Vector3(0.66f, 0.25f, 0.88f));
        riflePart = AddPlayerPart("Rifle de pulso", jointModel, new Vector3(1.02f, 1.58f, 0.66f), new Vector3(0.25f, 0.25f, 0.88f));
        plasmaCannonPart = AddPlayerPart("Canon de plasma", energyModel, new Vector3(1.02f, 1.58f, 0.66f), new Vector3(0.3f, 0.3f, 0.92f));
        fireSwordPart = AddPlayerPart("Espada de fuego", fireModel, new Vector3(-1.12f, 1.56f, 0.56f), new Vector3(0.2f, 1.32f, 0.24f));

        if (pilotIndex == 1)
        {
            AddPlayerPart("Aletas térmicas laterales", fireModel, new Vector3(-0.73f, 1.75f, -0.42f), new Vector3(0.18f, 0.82f, 0.22f));
            AddPlayerPart("Aleta térmica derecha", fireModel, new Vector3(0.73f, 1.75f, -0.42f), new Vector3(0.18f, 0.82f, 0.22f));
        }
        else if (pilotIndex == 2)
        {
            AddPlayerPart("Escudo dorsal izquierdo", armorModel, new Vector3(-1.34f, 1.92f, -0.18f), new Vector3(0.34f, 0.9f, 0.82f));
            AddPlayerPart("Escudo dorsal derecho", armorModel, new Vector3(1.34f, 1.92f, -0.18f), new Vector3(0.34f, 0.9f, 0.82f));
        }
        else
        {
            AddPlayerPart("Aleta de sensor izquierdo", energyModel, new Vector3(-0.75f, 2.34f, -0.25f), new Vector3(0.13f, 0.46f, 0.18f));
            AddPlayerPart("Aleta de sensor derecho", energyModel, new Vector3(0.75f, 2.34f, -0.25f), new Vector3(0.13f, 0.46f, 0.18f));
        }
    }

    private void BuildMonster()
    {
        Model kaijuModel = mapIndex switch
        {
            1 => fireModel,
            2 => armorModel,
            _ => beastModel
        };
        Model glowModel = mapIndex == 1 ? fireModel : energyModel;
        Model ridgeModel = mapIndex == 0 ? beastModel : glowModel;
        float torsoWidth = mapIndex switch { 0 => 2.9f, 1 => 2.5f, _ => 2.35f };
        AddMonsterPart("Bestia: torso colosal", kaijuModel, new Vector3(0f, 1.72f, 0f), new Vector3(torsoWidth, 2.05f, 2.7f));
        AddMonsterPart("Bestia: placas del pecho", mapIndex == 0 ? jointModel : kaijuModel, new Vector3(0f, 1.85f, 1.18f), new Vector3(1.72f, 1.08f, 0.38f));
        AddMonsterPart("Bestia: cuello acorazado", kaijuModel, new Vector3(0f, 2.78f, 0.84f), new Vector3(1.48f, 1.2f, 1.45f));
        AddMonsterPart("Bestia: cráneo", kaijuModel, new Vector3(0f, 3.38f, 1.62f), new Vector3(1.62f, 1.05f, 1.3f));
        AddMonsterPart("Bestia: mandíbula", jointModel, new Vector3(0f, 2.96f, 2.02f), new Vector3(1.22f, 0.34f, 0.78f));
        AddMonsterPart("Bestia: ojo izquierdo", glowModel, new Vector3(-0.48f, 3.48f, 2.28f), new Vector3(0.24f, 0.2f, 0.14f));
        AddMonsterPart("Bestia: ojo derecho", glowModel, new Vector3(0.48f, 3.48f, 2.28f), new Vector3(0.24f, 0.2f, 0.14f));
        AddMonsterPart("Bestia: cuerno izquierdo", ridgeModel, new Vector3(-0.62f, 3.95f, 1.36f), new Vector3(0.26f, 0.64f, 0.34f));
        AddMonsterPart("Bestia: cuerno derecho", ridgeModel, new Vector3(0.62f, 3.95f, 1.36f), new Vector3(0.26f, 0.64f, 0.34f));
        AddMonsterPart("Bestia: placa de frente", ridgeModel, new Vector3(0f, 3.82f, 1.98f), new Vector3(0.98f, 0.18f, 0.28f));
        AddMonsterPart("Bestia: hombro izquierdo", kaijuModel, new Vector3(-1.42f, 2.28f, 0.2f), new Vector3(0.98f, 1.08f, 1.06f));
        AddMonsterPart("Bestia: hombro derecho", kaijuModel, new Vector3(1.42f, 2.28f, 0.2f), new Vector3(0.98f, 1.08f, 1.06f));
        AddMonsterPart("Bestia: brazo izquierdo", kaijuModel, new Vector3(-1.55f, 1.42f, 0.82f), new Vector3(0.62f, 1.08f, 0.72f));
        AddMonsterPart("Bestia: brazo derecho", kaijuModel, new Vector3(1.55f, 1.42f, 0.82f), new Vector3(0.62f, 1.08f, 0.72f));
        AddMonsterPart("Bestia: garra izquierda", ridgeModel, new Vector3(-1.6f, 0.82f, 1.18f), new Vector3(0.66f, 0.48f, 0.78f));
        AddMonsterPart("Bestia: garra derecha", ridgeModel, new Vector3(1.6f, 0.82f, 1.18f), new Vector3(0.66f, 0.48f, 0.78f));
        AddMonsterPart("Bestia: pierna izquierda", kaijuModel, new Vector3(-0.96f, 0.64f, -0.38f), new Vector3(0.84f, 1.1f, 1.02f));
        AddMonsterPart("Bestia: pierna derecha", kaijuModel, new Vector3(0.96f, 0.64f, -0.38f), new Vector3(0.84f, 1.1f, 1.02f));
        AddMonsterPart("Bestia: placas dorsales", ridgeModel, new Vector3(0f, 2.78f, -0.42f), new Vector3(0.32f, 0.92f, 0.36f));
        AddMonsterPart("Bestia: espina dorsal alta", ridgeModel, new Vector3(0f, 3.18f, -0.82f), new Vector3(0.24f, 0.68f, 0.28f));
        AddMonsterPart("Bestia: cola base", kaijuModel, new Vector3(0f, 1.12f, -1.88f), new Vector3(0.7f, 0.66f, 1.62f));
        AddMonsterPart("Bestia: cola punta", ridgeModel, new Vector3(0f, 1.08f, -3.02f), new Vector3(0.36f, 0.42f, 1.08f));

        if (mapIndex == 0)
        {
            // Abisario: a low, broad deep-sea titan with swept side fins.
            AddMonsterPart("Abisario: aleta izquierda", kaijuModel, new Vector3(-1.98f, 2.12f, -0.2f), new Vector3(0.34f, 0.92f, 1.08f));
            AddMonsterPart("Abisario: aleta derecha", kaijuModel, new Vector3(1.98f, 2.12f, -0.2f), new Vector3(0.34f, 0.92f, 1.08f));
            AddMonsterPart("Abisario: branquia luminosa izquierda", glowModel, new Vector3(-1.52f, 2.86f, 0.52f), new Vector3(0.16f, 0.58f, 0.2f));
            AddMonsterPart("Abisario: branquia luminosa derecha", glowModel, new Vector3(1.52f, 2.86f, 0.52f), new Vector3(0.16f, 0.58f, 0.2f));
        }
        else if (mapIndex == 1)
        {
            // Ignivar: a taller volcanic brute with a crown of hot dorsal ridges.
            AddMonsterPart("Ignivar: cresta dorsal 1", fireModel, new Vector3(0f, 3.25f, 0.02f), new Vector3(0.34f, 1.05f, 0.34f));
            AddMonsterPart("Ignivar: cresta dorsal 2", fireModel, new Vector3(0f, 3.08f, -0.68f), new Vector3(0.3f, 0.82f, 0.3f));
            AddMonsterPart("Ignivar: placas de hombro", fireModel, new Vector3(0f, 2.55f, -0.28f), new Vector3(3.35f, 0.3f, 0.62f));
            AddMonsterPart("Ignivar: punta de cola", fireModel, new Vector3(0f, 1.1f, -3.68f), new Vector3(0.56f, 0.56f, 0.72f));
        }
        else
        {
            // Nivalith: a blue armored hunter with a narrow head and crystal-like ridges.
            AddMonsterPart("Nivalith: placa frontal de hielo", energyModel, new Vector3(0f, 3.64f, 2.25f), new Vector3(0.4f, 0.58f, 0.16f));
            AddMonsterPart("Nivalith: espina izquierda", armorModel, new Vector3(-1.08f, 3.06f, -0.55f), new Vector3(0.28f, 0.78f, 0.32f));
            AddMonsterPart("Nivalith: espina derecha", armorModel, new Vector3(1.08f, 3.06f, -0.55f), new Vector3(0.28f, 0.78f, 0.32f));
            AddMonsterPart("Nivalith: placas de antebrazo", armorModel, new Vector3(0f, 1.28f, 1.58f), new Vector3(3.5f, 0.28f, 0.38f));
        }
    }

    private void BuildArena()
    {
        arenaObstacles.Clear();
        sectorHazards.Clear();
        AddStatic("Muro norte", jointModel, new Vector3(0f, 3f, 29f), new Vector3(60f, 6f, 1f));
        AddStatic("Muro sur", jointModel, new Vector3(0f, 3f, -29f), new Vector3(60f, 6f, 1f));
        AddStatic("Muro este", jointModel, new Vector3(29f, 3f, 0f), new Vector3(1f, 6f, 60f));
        AddStatic("Muro oeste", jointModel, new Vector3(-29f, 3f, 0f), new Vector3(1f, 6f, 60f));

        AddStatic("Hangar portuario derrumbado", armorModel, new Vector3(-21f, 4f, -4f), new Vector3(8f, 8f, 12f));
        AddStatic("Torre de control", jointModel, new Vector3(21f, 5f, -5f), new Vector3(5f, 10f, 6f));
        AddStatic("Almacén industrial", armorModel, new Vector3(20f, 3f, 16f), new Vector3(10f, 6f, 8f));
        AddStatic("Ruina costera A", jointModel, new Vector3(-19f, 2.5f, 18f), new Vector3(4f, 5f, 5f));
        AddStatic("Ruina costera B", jointModel, new Vector3(-14f, 1.4f, 21f), new Vector3(4f, 2.8f, 4f));
        AddStatic("Grúa caída", armorModel, new Vector3(0f, 0.8f, -22f), new Vector3(14f, 1.6f, 2f));
        AddStatic("Pilar de contención oeste", energyModel, new Vector3(-25f, 4f, 6f), new Vector3(1.2f, 8f, 1.2f));
        AddStatic("Pilar de contención este", energyModel, new Vector3(25f, 4f, 6f), new Vector3(1.2f, 8f, 1.2f));
        AddStatic("Baliza central", energyModel, new Vector3(0f, 2.5f, 0f), new Vector3(0.55f, 5f, 0.55f));
        AddStatic("Columna de humo A", fireModel, new Vector3(-23f, 2.4f, -20f), new Vector3(1.4f, 4.8f, 1.4f));
        AddStatic("Columna de humo B", fireModel, new Vector3(24f, 2.4f, -18f), new Vector3(1.4f, 4.8f, 1.4f));
        AddStatic("Contenedor de carga azul", armorModel, new Vector3(-14f, 1.3f, -2f), new Vector3(5f, 2.6f, 2.8f));
        AddStatic("Contenedor de carga gris", jointModel, new Vector3(14f, 1.3f, -2f), new Vector3(5f, 2.6f, 2.8f));
        AddStatic("Contenedor de carga volcado", fireModel, new Vector3(-13f, 0.8f, 8f), new Vector3(4f, 1.6f, 2.5f));
        AddStatic("Torre de comunicaciones", jointModel, new Vector3(0f, 6f, -26f), new Vector3(2f, 12f, 2f));
        AddStatic("Restos de barco A", armorModel, new Vector3(11f, 1f, -19f), new Vector3(8f, 2f, 3f));
        AddStatic("Restos de barco B", jointModel, new Vector3(16f, 0.8f, -16f), new Vector3(4f, 1.6f, 2f));
        if (mapIndex == 0)
        {
            AddSectorHazard("Arco eléctrico", energyModel, new Vector3(-13f, 0.18f, 11f), new Vector3(8f, 0.36f, 3f), HazardType.Electric, 12f);
            AddSectorHazard("Charco electrificado", energyModel, new Vector3(13f, 0.18f, -11f), new Vector3(6f, 0.36f, 4f), HazardType.Electric, 12f);
        }
        else if (mapIndex == 1)
        {
            AddStatic("Torre volcánica izquierda", fireModel, new Vector3(-11f, 3.5f, 20f), new Vector3(1f, 7f, 1f));
            AddStatic("Torre volcánica derecha", fireModel, new Vector3(11f, 4.5f, 20f), new Vector3(1.4f, 9f, 1.4f));
            AddSectorHazard("Falla de lava", fireModel, new Vector3(0f, 0.2f, 24f), new Vector3(18f, 0.4f, 2f), HazardType.Lava, 16f);
            AddSectorHazard("Grieta volcánica", fireModel, new Vector3(17f, 0.2f, 1f), new Vector3(2f, 0.4f, 10f), HazardType.Lava, 16f);
        }
        else if (mapIndex == 2)
        {
            AddStatic("Pilar glacial izquierdo", energyModel, new Vector3(-11f, 4f, 20f), new Vector3(1f, 8f, 1f));
            AddStatic("Pilar glacial derecho", energyModel, new Vector3(11f, 5f, 20f), new Vector3(1.4f, 10f, 1.4f));
            AddStatic("Arco de hielo", energyModel, new Vector3(0f, 3f, 24f), new Vector3(14f, 6f, 0.8f));
            AddSectorHazard("Campo de hielo", energyModel, new Vector3(0f, 0.1f, -1f), new Vector3(12f, 0.2f, 10f), HazardType.Ice, 0f);
            AddSectorHazard("Placa glacial", energyModel, new Vector3(17f, 0.1f, 5f), new Vector3(8f, 0.2f, 7f), HazardType.Ice, 0f);
        }
    }

    private void AddSectorHazard(string name, Model model, Vector3 position, Vector3 size, HazardType type, float damage)
    {
        arenaParts.Add(CreateModelEntity(name, model, position, size));
        sectorHazards.Add(new SectorHazard(position, size * 0.5f, type, damage));
    }

    private void UpdateSectorHazards(float dt, bool inCombat)
    {
        hazardDamageCooldown = MathF.Max(0f, hazardDamageCooldown - dt);
        if (!inCombat || !battleStarted || ended || hazardDamageCooldown > 0f)
            return;

        foreach (SectorHazard hazard in sectorHazards)
        {
            if (hazard.Type == HazardType.Ice || !IsInsideHazard(playerPosition, hazard))
                continue;

            string hazardName = hazard.Type == HazardType.Lava ? "la lava" : "el arco eléctrico";
            DamagePlayer(hazard.Damage * difficultyDamageScale, $"¡Cuidado con {hazardName}! Sal de la zona peligrosa.");
            hazardDamageCooldown = 1f;
            return;
        }
    }

    private static bool IsInsideHazard(Vector3 position, SectorHazard hazard)
    {
        return MathF.Abs(position.X - hazard.Center.X) <= hazard.HalfSize.X
            && MathF.Abs(position.Z - hazard.Center.Z) <= hazard.HalfSize.Z;
    }

    private void BuildEnergyCells()
    {
        AddEnergyCell(new Vector3(-10f, 0.45f, 8f));
        AddEnergyCell(new Vector3(10f, 0.45f, -10f));
        AddEnergyCell(new Vector3(0f, 0.45f, -18f));
        AddEnergyCell(new Vector3(-10f, 0.45f, 18f));
        AddEnergyCell(new Vector3(16f, 0.45f, 10f));
        AddEnergyCell(new Vector3(0f, 0.45f, 14f));
    }

    private void CreatePortal(Vector3 center, Model model, string name)
    {
        var segments = new List<Entity>();
        for (int i = 0; i < 12; i++)
            segments.Add(CreateModelEntity($"{name} - segmento {i + 1}", model, center, new Vector3(0.3f, 0.55f, 0.3f)));
        portals.Add(new Portal(center, segments));
    }

    private void UpdatePortalVisuals()
    {
        foreach (Portal portal in portals)
        {
            float pulse = 1f + MathF.Sin(elapsed * 9f) * 0.08f;
            for (int i = 0; i < portal.Segments.Count; i++)
            {
                float angle = i * (MathF.PI * 2f / portal.Segments.Count) + elapsed * 0.5f;
                Entity segment = portal.Segments[i];
                segment.Transform.Position = portal.Center + new Vector3(MathF.Cos(angle) * 1.35f, MathF.Sin(angle) * 2.3f, MathF.Sin(elapsed * 5f + i) * 0.12f);
                segment.Transform.Scale = new Vector3(0.3f * pulse, 0.55f * pulse, 0.3f * pulse);
            }
        }
    }

    private void SpawnBurst(Vector3 center, Model model, int count, float particleSize, float speed, float lifetime)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = i * (MathF.PI * 2f / count) + elapsed * 1.7f;
            float vertical = ((i % 5) - 2) * 0.28f;
            Vector3 direction = new(MathF.Cos(angle), vertical, MathF.Sin(angle));
            direction.Normalize();
            Vector3 scale = new(particleSize * (0.7f + (i % 4) * 0.12f));
            Entity particle = CreateModelEntity("Efecto de combate", model, center, scale);
            visualEffects.Add(new EffectParticle(particle, direction * speed, scale, lifetime * (0.75f + (i % 4) * 0.08f)));
        }
    }

    private void UpdateVisualEffects(float dt)
    {
        cameraShakeSeconds = MathF.Max(0f, cameraShakeSeconds - dt);
        if (cameraShakeSeconds <= 0f)
            cameraShakeStrength = 0f;
        hitFeedbackSeconds = MathF.Max(0f, hitFeedbackSeconds - dt);
        for (int i = visualEffects.Count - 1; i >= 0; i--)
        {
            EffectParticle particle = visualEffects[i];
            particle.Remaining -= dt;
            particle.Entity.Transform.Position += particle.Velocity * dt;
            particle.Velocity += new Vector3(0f, 1.2f, 0f) * dt;
            particle.Entity.Transform.Rotation = Quaternion.RotationYawPitchRoll(elapsed * 3f, elapsed * 2f, elapsed * 2.4f);
            float fade = MathUtil.Clamp(particle.Remaining / particle.Duration, 0f, 1f);
            particle.Entity.Transform.Scale = particle.InitialScale * fade;
            if (particle.Remaining <= 0f)
            {
                RemoveEntity(particle.Entity);
                visualEffects.RemoveAt(i);
            }
        }
    }

    private void ClearPortals()
    {
        foreach (Portal portal in portals)
            foreach (Entity segment in portal.Segments)
                RemoveEntity(segment);
        portals.Clear();
    }

    private void AddEnergyCell(Vector3 position)
    {
        var entity = CreateModelEntity("Celda de plasma", energyModel, position, new Vector3(0.42f));
        energyCells.Add(new EnergyCell(entity, position));
    }

    private void UpdateEnergyCells()
    {
        for (int i = energyCells.Count - 1; i >= 0; i--)
        {
            EnergyCell cell = energyCells[i];
            cell.Entity.Transform.Rotation = Quaternion.RotationY(elapsed * 1.8f);
            if (Vector3.Distance(playerPosition, cell.Position) <= 1.3f)
            {
                plasmaEnergy = MathF.Min(100f, plasmaEnergy + 40f);
                overchargeSeconds = 5f;
                NexusAudioCues.Play("pickup");
                SpawnBurst(cell.Position, energyModel, 12, 0.15f, 3.6f, 0.55f);
                message = "Celda recogida: plasma recargado e infinito durante 5 s.";
                RemoveEntity(cell.Entity);
                energyCells.RemoveAt(i);
            }
        }
    }

    private Part AddPlayerPart(string name, Model model, Vector3 offset, Vector3 scale)
    {
        var part = new Part(name, CreateModelEntity(name, model, playerPosition + offset, scale), offset, scale);
        playerParts.Add(part);
        return part;
    }

    private void AddMonsterPart(string name, Model model, Vector3 offset, Vector3 scale)
    {
        monsterParts.Add(new Part(name, CreateModelEntity(name, model, monsterPosition + offset, scale), offset, scale));
    }

    private void AddStatic(string name, Model model, Vector3 position, Vector3 scale)
    {
        arenaParts.Add(CreateModelEntity(name, model, position, scale));
        arenaObstacles.Add(new ArenaObstacle(position, scale * 0.5f));
    }

    private void MovePlayer(Vector3 movement, float speed, float dt)
    {
        if (mapIndex == 2 && IsOnIce(playerPosition))
            speed *= 0.55f;

        Vector3 delta = movement * speed * dt;
        Vector3 candidate = playerPosition;
        candidate.X = MathUtil.Clamp(candidate.X + delta.X, -27f, 27f);
        if (!IsBlocked(candidate))
            playerPosition.X = candidate.X;

        candidate = playerPosition;
        candidate.Z = MathUtil.Clamp(candidate.Z + delta.Z, -18f, 24f);
        if (!IsBlocked(candidate))
            playerPosition.Z = candidate.Z;
    }

    private void UpdateMovementAnimation(Vector3 previousPosition)
    {
        Vector3 moved = playerPosition - previousPosition;
        moved.Y = 0f;
        isMoving = moved.LengthSquared() > 0.0001f;
    }

    private bool IsOnIce(Vector3 position)
    {
        foreach (SectorHazard hazard in sectorHazards)
            if (hazard.Type == HazardType.Ice && IsInsideHazard(position, hazard))
                return true;
        return false;
    }

    private bool IsBlocked(Vector3 position)
    {
        foreach (ArenaObstacle obstacle in arenaObstacles)
        {
            if (obstacle.Center.Y - obstacle.HalfSize.Y > 2.7f)
                continue;
            if (MathF.Abs(position.X - obstacle.Center.X) < obstacle.HalfSize.X + 0.75f
                && MathF.Abs(position.Z - obstacle.Center.Z) < obstacle.HalfSize.Z + 0.75f)
                return true;
        }

        return false;
    }

    private Entity CreateModelEntity(string name, Model model, Vector3 position, Vector3 scale)
    {
        var entity = new Entity(name);
        entity.GetOrCreate<ModelComponent>().Model = model;
        entity.Transform.Position = position;
        entity.Transform.Scale = scale;
        SceneSystem.SceneInstance.RootScene.Entities.Add(entity);
        return entity;
    }

    private void UpdateParts()
    {
        float arrivalProgress = screen == GameScreen.Battle ? MathUtil.Clamp(1f - introSeconds / 3f, 0f, 1f) : 1f;
        float arrivalScale = 0.12f + arrivalProgress * 0.88f;
        float arrivalLift = (1f - arrivalProgress) * 0.6f;
        float portalTravel = (1f - arrivalProgress) * 5f;
        float dt = MathF.Min((float)Game.UpdateTime.Elapsed.TotalSeconds, 0.05f);
        float targetBlend = isMoving ? 1f : 0f;
        movementBlend += (targetBlend - movementBlend) * MathUtil.Clamp(dt * 7f, 0f, 1f);
        float gaitRate = isRunning ? 12f : 8f;
        float gait = MathF.Sin(elapsed * gaitRate) * movementBlend;
        float legSwing = gait * (isRunning ? 0.55f : 0.36f);
        float bodyBounce = MathF.Abs(MathF.Sin(elapsed * gaitRate)) * movementBlend * (isRunning ? 0.11f : 0.055f);
        Quaternion playerRotation = Quaternion.RotationY(playerYaw);
        float playerBob = MathF.Sin(elapsed * 2.5f) * 0.022f + bodyBounce;
        foreach (Part part in playerParts)
        {
            Vector3 animatedOffset = part.Offset;
            float limbPitch = 0f;
            float roll = part == leftArmPart || part == rightArmPart
                ? -turnDirection * 0.06f * movementBlend
                : -turnDirection * 0.045f * movementBlend;
            if (part == leftThighPart)
            {
                limbPitch = legSwing;
                animatedOffset.Z += legSwing * 0.12f;
            }
            else if (part == rightThighPart)
            {
                limbPitch = -legSwing;
                animatedOffset.Z -= legSwing * 0.12f;
            }
            else if (part == leftLegPart || part == leftFootPart)
            {
                float flex = MathF.Max(0f, -legSwing) * 0.55f;
                limbPitch = legSwing * 0.35f + flex;
                animatedOffset.Z += legSwing * 0.1f;
                animatedOffset.Y += MathF.Max(0f, legSwing) * 0.09f;
            }
            else if (part == rightLegPart || part == rightFootPart)
            {
                float flex = MathF.Max(0f, legSwing) * 0.55f;
                limbPitch = -legSwing * 0.35f + flex;
                animatedOffset.Z -= legSwing * 0.1f;
                animatedOffset.Y += MathF.Max(0f, -legSwing) * 0.09f;
            }
            else if (part == leftArmPart)
            {
                limbPitch = -legSwing * 0.38f;
                if (attackAnimationSeconds > 0f && weapon == 3)
                    limbPitch -= MathF.Sin((1f - attackAnimationSeconds / 0.55f) * MathF.PI) * 1.1f;
            }
            else if (part == rightArmPart)
            {
                limbPitch = legSwing * 0.38f;
                float recoil = weaponRecoilSeconds > 0f ? weaponRecoilSeconds / 0.16f : 0f;
                limbPitch -= recoil * (weapon == 2 ? 0.32f : 0.2f);
                animatedOffset.Z -= recoil * 0.12f;
            }

            if (part.Name.Contains("Torso", StringComparison.Ordinal) || part.Name.Contains("Peto", StringComparison.Ordinal))
            {
                limbPitch = isRunning ? -0.08f : 0f;
                roll -= turnDirection * 0.05f;
            }
            part.Entity.Transform.Position = playerPosition + Vector3.Transform(animatedOffset, playerRotation) + new Vector3(0f, playerBob + arrivalLift, -portalTravel);
            float swordSwing = part == fireSwordPart && attackAnimationSeconds > 0f && weapon == 3
                ? MathF.Sin((1f - attackAnimationSeconds / 0.55f) * MathF.PI) * 1.25f
                : 0f;
            part.Entity.Transform.Rotation = Quaternion.RotationYawPitchRoll(playerYaw, limbPitch, swordSwing + roll);
            bool hiddenWeapon = (part == riflePart && weapon != 1) || (part == plasmaCannonPart && weapon != 2) || (part == fireSwordPart && weapon != 3);
            float scaleFactor = hiddenWeapon ? 0f : arrivalScale;
            part.Entity.Transform.Scale = new Vector3(part.Scale.X * scaleFactor, part.Scale.Y * scaleFactor, part.Scale.Z * scaleFactor);
        }

        Vector3 facing = playerPosition - monsterPosition;
        float monsterYaw = facing.LengthSquared() > 0.001f ? MathF.Atan2(facing.X, facing.Z) : 0f;
        Quaternion monsterRotation = Quaternion.RotationY(monsterYaw);
        float monsterGait = monsterIsMoving ? MathF.Sin(elapsed * 6.5f) * 0.2f : 0f;
        float monsterSway = MathF.Sin(elapsed * 1.8f) * 0.045f + MathF.Abs(monsterGait) * 0.15f;
        foreach (Part part in monsterParts)
        {
            Vector3 animatedOffset = part.Offset;
            float monsterLimbPitch = 0f;
            if (part.Name.Contains("pierna", StringComparison.OrdinalIgnoreCase))
                monsterLimbPitch = part.Offset.X < 0f ? monsterGait : -monsterGait;
            else if (part.Name.Contains("brazo", StringComparison.OrdinalIgnoreCase))
                monsterLimbPitch = part.Offset.X < 0f ? -monsterGait * 0.42f : monsterGait * 0.42f;
            if (part.Name.Contains("cabeza", StringComparison.OrdinalIgnoreCase))
                animatedOffset.Y += MathF.Sin(elapsed * 1.5f) * 0.04f;
            part.Entity.Transform.Position = monsterPosition + Vector3.Transform(animatedOffset, monsterRotation) + new Vector3(0f, monsterSway + arrivalLift, portalTravel);
            part.Entity.Transform.Rotation = Quaternion.RotationYawPitchRoll(monsterYaw, monsterLimbPitch, 0f);
            part.Entity.Transform.Scale = new Vector3(part.Scale.X * arrivalScale, part.Scale.Y * arrivalScale, part.Scale.Z * arrivalScale);
        }
    }

    private void RemoveEntity(Entity entity)
    {
        SceneSystem.SceneInstance.RootScene.Entities.Remove(entity);
    }

    private void UpdateCamera()
    {
        Quaternion facingRotation = Quaternion.RotationY(playerYaw);
        float shakeEnvelope = cameraShakeSeconds > 0f ? cameraShakeSeconds / 0.42f : 0f;
        float shake = MathF.Sin(elapsed * 79f) * cameraShakeStrength * shakeEnvelope;
        Entity.Transform.Position = playerPosition + Vector3.Transform(CameraOffset, facingRotation) + new Vector3(shake, shake * 0.42f, 0f);
        Vector3 lookOffset = Vector3.Transform(new Vector3(0f, 1.4f, 2.5f), facingRotation);
        Vector3 target = playerPosition + lookOffset;
        Vector3 direction = target - Entity.Transform.Position;
        direction.Normalize();
        float yaw = MathF.Atan2(-direction.X, -direction.Z);
        float pitch = MathF.Asin(MathUtil.Clamp(direction.Y, -1f, 1f));
        Entity.Transform.Rotation = Quaternion.RotationYawPitchRoll(yaw, pitch, 0f);
    }

    private void ApplyCameraImpulse(float duration, float strength)
    {
        cameraShakeSeconds = MathF.Max(cameraShakeSeconds, duration);
        cameraShakeStrength = MathF.Max(cameraShakeStrength, strength);
    }

    private void DrawHud()
    {
        string selectedWeapon = weapon switch
        {
            1 => "RIFLE DE PULSO",
            2 => "CANON DE PLASMA",
            _ => "ESPADA DE FUEGO"
        };
        string plasmaStatus = overchargeSeconds > 0f
            ? $"INFINITO {overchargeSeconds:0}s"
            : $"{plasmaEnergy:0}/100";

        if (screen == GameScreen.Battle)
        {
            DebugText.Print($"MISION {mapIndex + 1}/{MapNames.Length} | OBJETIVO: DERROTA A {MonsterNames[mapIndex]}", new Int2(790, 48), new Color4(0.8f, 0.9f, 1f, 1f));
            DebugText.Print($"BESTIA {MonsterNames[mapIndex]} [{BuildHealthBar(monsterHealth, monsterHealthMax)}] {monsterHealth:0}/{monsterHealthMax:0}", new Int2(790, 20), new Color4(1f, 0.42f, 0.18f, 1f));
            DebugText.Print($"{pilotCallsign} [{BuildHealthBar(playerHealth, playerHealthMax)}] {playerHealth:0}/{playerHealthMax:0}", new Int2(410, 690), new Color4(0.15f, 0.9f, 1f, 1f));
            if (hitFeedbackSeconds > 0f)
                DebugText.Print(hitFeedbackText, new Int2(520, 390), hitFeedbackColor);
            if (!ended && playerHealth / playerHealthMax <= 0.25f)
                DebugText.Print("INTEGRIDAD CRITICA - BUSCA COBERTURA", new Int2(820, 690), new Color4(1f, 0.3f, 0.22f, 1f));
            if (monsterAttackWindup > 0f)
            {
                string attackName = mapIndex == 0 ? "ABISARIO: EMBESTIDA" : "IGNIVAR: PROYECTIL";
                DebugText.Print($"ALERTA  {attackName}  {monsterAttackWindup:0.0}s", new Int2(840, 62), new Color4(1f, 0.32f, 0.18f, 1f));
            }
            else if (icePulseWindup > 0f)
            {
                DebugText.Print($"ALERTA  NIVALITH: PULSO GLACIAL  {icePulseWindup:0.0}s", new Int2(780, 62), new Color4(0.25f, 0.88f, 1f, 1f));
            }
        }

        if (ended)
        {
            bool won = monsterHealth <= 0f;
            bool campaignComplete = won && campaignVictories >= MapNames.Length;
            DebugText.Print(campaignComplete ? "CAMPAÑA COMPLETADA" : won ? "MISION COMPLETADA" : "MAQUINA FUERA DE COMBATE", new Int2(24, 240));
            DebugText.Print($"Piloto: {pilotCallsign} / {PilotNames[pilotIndex]}", new Int2(24, 270));
            DebugText.Print($"Sector: {MapNames[mapIndex]} | Victorias: {victories} | Derrotas: {defeats}", new Int2(24, 300));
            DebugText.Print($"Campaña: {campaignVictories}/{MapNames.Length} sectores superados | bajas: {campaignDefeats}", new Int2(24, 328));
            if (won && campaignVictories < MapNames.Length)
                DebugText.Print($"ENTER: continuar a {MapNames[(mapIndex + 1) % MapNames.Length]}", new Int2(24, 358));
            else if (campaignComplete)
                DebugText.Print("ENTER: volver al menu | R: repetir la campaña", new Int2(24, 358));
            else
                DebugText.Print("ENTER: volver al menu", new Int2(24, 358));
            DebugText.Print(won ? "R: repetir sector | ESC: pausa" : "R: reintentar | ESC: pausa", new Int2(24, 388));
            return;
        }

        DebugText.Print($"NEXUS | {MapNames[mapIndex].ToUpperInvariant()} | DIFICULTAD: {DifficultyNames[difficultyIndex].ToUpperInvariant()}", new Int2(24, 20));
        DebugText.Print($"{pilotCallsign} / {PilotNames[pilotIndex]}: {playerHealth:0}/{playerHealthMax:0}    {MonsterNames[mapIndex]}: {monsterHealth:0}/{monsterHealthMax:0}", new Int2(24, 48));
        DebugText.Print($"ARMA {weapon}/3: {selectedWeapon}    PLASMA: {plasmaStatus}", new Int2(24, 76));
        DebugText.Print("W/S avanzar | A/D girar | FLECHAS desplazarse | SHIFT correr", new Int2(24, 104));
        DebugText.Print("CAMBIAR ARMA Q/E, 1-3 o rueda del raton", new Int2(24, 132));
        DebugText.Print("ATACAR ESPACIO o clic izquierdo | REINICIAR R", new Int2(24, 160));
        DebugText.Print(abilityCooldown > 0f ? $"HABILIDAD F: recarga {abilityCooldown:0}s" : "HABILIDAD F: lista", new Int2(24, 188));
        DebugText.Print("ESC: volver al menu e historial", new Int2(24, 216));
        DebugText.Print(message, new Int2(24, 244));
        if (mapIndex == 2 && IsOnIce(playerPosition))
            DebugText.Print("HIELO: velocidad reducida", new Int2(24, 272));
    }

    private static string BuildHealthBar(float value, float maximum, int width = 18)
    {
        float ratio = maximum <= 0f ? 0f : MathUtil.Clamp(value / maximum, 0f, 1f);
        int filled = (int)MathF.Round(ratio * width);
        return new string('#', filled) + new string('-', width - filled);
    }

    private sealed class Part
    {
        public string Name { get; }
        public Entity Entity { get; }
        public Vector3 Offset { get; }
        public Vector3 Scale { get; }

        public Part(string name, Entity entity, Vector3 offset, Vector3 scale)
        {
            Name = name;
            Entity = entity;
            Offset = offset;
            Scale = scale;
        }
    }

    private sealed class ArenaObstacle
    {
        public Vector3 Center { get; }
        public Vector3 HalfSize { get; }

        public ArenaObstacle(Vector3 center, Vector3 halfSize)
        {
            Center = center;
            HalfSize = halfSize;
        }
    }

    private sealed class SectorHazard
    {
        public Vector3 Center { get; }
        public Vector3 HalfSize { get; }
        public HazardType Type { get; }
        public float Damage { get; }

        public SectorHazard(Vector3 center, Vector3 halfSize, HazardType type, float damage)
        {
            Center = center;
            HalfSize = halfSize;
            Type = type;
            Damage = damage;
        }
    }

    private sealed class Projectile
    {
        public Entity Entity { get; }
        public Vector3 Direction { get; }
        public float Speed { get; }
        public float Damage { get; }
        public float Remaining { get; set; } = 2.5f;

        public Projectile(Entity entity, Vector3 direction, float speed, float damage)
        {
            Entity = entity;
            Direction = direction;
            Speed = speed;
            Damage = damage;
        }
    }

    private sealed class EnemyProjectile
    {
        public Entity Entity { get; }
        public Vector3 Direction { get; }
        public float Speed { get; }
        public float Damage { get; }
        public float Remaining { get; set; } = 4f;

        public EnemyProjectile(Entity entity, Vector3 direction, float speed, float damage)
        {
            Entity = entity;
            Direction = direction;
            Speed = speed;
            Damage = damage;
        }
    }

    private sealed class EnergyCell
    {
        public Entity Entity { get; }
        public Vector3 Position { get; }

        public EnergyCell(Entity entity, Vector3 position)
        {
            Entity = entity;
            Position = position;
        }
    }

    private sealed class EffectParticle
    {
        public Entity Entity { get; }
        public Vector3 Velocity { get; set; }
        public Vector3 InitialScale { get; }
        public float Duration { get; }
        public float Remaining { get; set; }

        public EffectParticle(Entity entity, Vector3 velocity, Vector3 initialScale, float duration)
        {
            Entity = entity;
            Velocity = velocity;
            InitialScale = initialScale;
            Duration = duration;
            Remaining = duration;
        }
    }

    private sealed class Portal
    {
        public Vector3 Center { get; }
        public List<Entity> Segments { get; }

        public Portal(Vector3 center, List<Entity> segments)
        {
            Center = center;
            Segments = segments;
        }
    }

    private sealed class MatchRecord
    {
        public string Resultado { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Maquina { get; set; } = string.Empty;
        public string Sector { get; set; } = string.Empty;
        public string Dificultad { get; set; } = "Veterano";
        public string Fecha { get; set; } = string.Empty;
    }
}
