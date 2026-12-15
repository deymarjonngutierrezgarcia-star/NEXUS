using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace Nexus2D;

internal sealed class NexusSavedCampaign
{
    public int CampaignId { get; init; }
    public int ProfileId { get; init; }
    public string PlayerName { get; init; } = string.Empty;
    public string RobotName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime SavedAt { get; init; }
    public int RobotIndex { get; init; }
    public int Stage { get; init; }
    public int Score { get; init; }
    public float PlayerHealth { get; init; }
    public float Energy { get; init; }
    public int Anchors { get; init; }
    public int Combo { get; init; }
    public float BossHealth { get; init; }
    public float PlayerX { get; init; }
    public float PlayerY { get; init; }
    public float CameraX { get; init; }
    public float BossX { get; init; }
    public bool BossDefeated { get; init; }
    public int PickupMask { get; init; }
    public int MusicIndex { get; init; }
    public bool Muted { get; init; }

    public override string ToString() => $"{PlayerName}  •  {RobotName}  •  ZONA {Stage + 1}  •  {Score} pts  •  {SavedAt.ToLocalTime():g}";
}

/// <summary>ADO.NET persistence for NEXUS campaign, player, and stage data.</summary>
internal sealed class NexusSqlPersistence
{
    private readonly string _connectionString;

    public NexusSqlPersistence()
    {
        string? full = Environment.GetEnvironmentVariable("NEXUS_SQL_CONNECTION");
        if (!string.IsNullOrWhiteSpace(full))
        {
            _connectionString = full;
            return;
        }

        string server = Environment.GetEnvironmentVariable("NEXUS_SQLSERVER") ?? @".\SQLEXPRESS";
        _connectionString = new SqlConnectionStringBuilder
        {
            DataSource = server,
            InitialCatalog = "NexusDB",
            IntegratedSecurity = true,
            TrustServerCertificate = true,
            ConnectTimeout = 5
        }.ConnectionString;
    }

    public int GetOrCreateProfile(string displayName)
    {
        string name = displayName.Trim();
        if (name.Length is < 2 or > 40) throw new ArgumentException("El nombre debe tener entre 2 y 40 caracteres.");

        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        using var find = new SqlCommand("SELECT ProfileId FROM dbo.Profiles WITH (UPDLOCK, HOLDLOCK) WHERE DisplayName = @Name;", connection, transaction);
        find.Parameters.Add("@Name", SqlDbType.NVarChar, 40).Value = name;
        object? existing = find.ExecuteScalar();
        int profileId = existing is null ? 0 : Convert.ToInt32(existing);

        if (profileId == 0)
        {
            using var insert = new SqlCommand("INSERT dbo.Profiles (DisplayName) OUTPUT INSERTED.ProfileId VALUES (@Name);", connection, transaction);
            insert.Parameters.Add("@Name", SqlDbType.NVarChar, 40).Value = name;
            profileId = Convert.ToInt32(insert.ExecuteScalar());
        }

        transaction.Commit();
        return profileId;
    }

    public (int MusicIndex, bool Muted) GetSettings(int profileId)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("SELECT MusicIndex, Muted FROM dbo.PlayerSettings WHERE ProfileId = @ProfileId;", connection);
        command.Parameters.Add("@ProfileId", SqlDbType.Int).Value = profileId;
        connection.Open();
        using var reader = command.ExecuteReader();
        return reader.Read() ? (reader.GetByte(0), reader.GetBoolean(1)) : (0, false);
    }

    public int CreateCampaign(int profileId, int robotIndex, GameWorld game)
    {
        string robotCode = RobotCode(robotIndex);
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        int campaignId;
        using (var create = new SqlCommand(@"
            INSERT dbo.Campaigns (ProfileId, Title, Status)
            OUTPUT INSERTED.CampaignId
            VALUES (@ProfileId, @Title, N'En curso');", connection, transaction))
        {
            create.Parameters.Add("@ProfileId", SqlDbType.Int).Value = profileId;
            create.Parameters.Add("@Title", SqlDbType.NVarChar, 80).Value = $"Campaña {game.Stage + 1} — {game.StageNames[game.Stage]}";
            campaignId = Convert.ToInt32(create.ExecuteScalar());
        }

        WriteGameState(connection, transaction, campaignId, robotCode, game);
        WriteStageProgress(connection, transaction, campaignId, game);
        WriteSettings(connection, transaction, profileId, game.MusicIndex, game.Muted);
        WriteEvent(connection, transaction, campaignId, "Nueva campaña", $"Robot: {robotCode}; sector: {game.Stage + 1}.");
        transaction.Commit();
        return campaignId;
    }

    public IReadOnlyList<NexusSavedCampaign> GetCampaigns()
    {
        const string sql = @"
            SELECT c.CampaignId, c.ProfileId, p.DisplayName, r.Name, c.Status, c.SavedAt,
                   s.RobotCode, s.CurrentStage, s.Score, s.PlayerHealth, s.Energy, s.Anchors,
                   s.Combo, s.BossHealth, s.PlayerX, s.PlayerY, s.CameraX, s.BossX,
                   s.BossDefeated, s.PickupMask, COALESCE(ps.MusicIndex, 0), COALESCE(ps.Muted, 0)
            FROM dbo.Campaigns AS c
            INNER JOIN dbo.Profiles AS p ON p.ProfileId = c.ProfileId
            INNER JOIN dbo.CampaignState AS s ON s.CampaignId = c.CampaignId
            INNER JOIN dbo.Robots AS r ON r.Code = s.RobotCode
            LEFT JOIN dbo.PlayerSettings AS ps ON ps.ProfileId = p.ProfileId
            WHERE c.Status <> N'Completada'
            ORDER BY c.SavedAt DESC;";

        var results = new List<NexusSavedCampaign>();
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        connection.Open();
        using var reader = command.ExecuteReader();
        while (reader.Read()) results.Add(ReadCampaign(reader));
        return results;
    }

    public NexusSavedCampaign? LoadCampaign(int campaignId)
    {
        const string sql = @"
            SELECT c.CampaignId, c.ProfileId, p.DisplayName, r.Name, c.Status, c.SavedAt,
                   s.RobotCode, s.CurrentStage, s.Score, s.PlayerHealth, s.Energy, s.Anchors,
                   s.Combo, s.BossHealth, s.PlayerX, s.PlayerY, s.CameraX, s.BossX,
                   s.BossDefeated, s.PickupMask, COALESCE(ps.MusicIndex, 0), COALESCE(ps.Muted, 0)
            FROM dbo.Campaigns AS c
            INNER JOIN dbo.Profiles AS p ON p.ProfileId = c.ProfileId
            INNER JOIN dbo.CampaignState AS s ON s.CampaignId = c.CampaignId
            INNER JOIN dbo.Robots AS r ON r.Code = s.RobotCode
            LEFT JOIN dbo.PlayerSettings AS ps ON ps.ProfileId = p.ProfileId
            WHERE c.CampaignId = @CampaignId AND c.Status <> N'Completada';";
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@CampaignId", SqlDbType.Int).Value = campaignId;
        connection.Open();
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadCampaign(reader) : null;
    }

    public void SaveCampaign(GameWorld game, string? eventType = null)
    {
        if (game.CampaignId <= 0 || game.ProfileId <= 0) throw new InvalidOperationException("No hay una campaña SQL activa para guardar.");
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        string status = game.Screen == ScreenMode.Victory ? "Completada" : "En curso";

        using (var updateCampaign = new SqlCommand(@"
            UPDATE dbo.Campaigns
            SET Status = @Status, SavedAt = SYSUTCDATETIME(),
                CompletedAt = CASE WHEN @Status = N'Completada' THEN COALESCE(CompletedAt, SYSUTCDATETIME()) ELSE CompletedAt END
            WHERE CampaignId = @CampaignId;", connection, transaction))
        {
            updateCampaign.Parameters.Add("@Status", SqlDbType.NVarChar, 20).Value = status;
            updateCampaign.Parameters.Add("@CampaignId", SqlDbType.Int).Value = game.CampaignId;
            if (updateCampaign.ExecuteNonQuery() != 1) throw new InvalidOperationException("La campaña ya no existe en NexusDB.");
        }

        WriteGameState(connection, transaction, game.CampaignId, RobotCode(game.RobotIndex), game);
        WriteStageProgress(connection, transaction, game.CampaignId, game);
        WriteSettings(connection, transaction, game.ProfileId, game.MusicIndex, game.Muted);
        if (!string.IsNullOrWhiteSpace(eventType))
            WriteEvent(connection, transaction, game.CampaignId, eventType, $"Sector {game.Stage + 1}; puntaje {game.Score}.");
        transaction.Commit();
    }

    public void DeleteCampaign(int campaignId)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand("DELETE dbo.Campaigns WHERE CampaignId = @CampaignId;", connection);
        command.Parameters.Add("@CampaignId", SqlDbType.Int).Value = campaignId;
        connection.Open();
        if (command.ExecuteNonQuery() == 0) throw new InvalidOperationException("La campaña ya no existe.");
    }

    public void SaveSettings(int profileId, int musicIndex, bool muted)
    {
        using var connection = new SqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        WriteSettings(connection, transaction, profileId, musicIndex, muted);
        transaction.Commit();
    }

    private static void WriteGameState(SqlConnection connection, SqlTransaction transaction, int campaignId, string robotCode, GameWorld game)
    {
        const string sql = @"
            UPDATE dbo.CampaignState SET RobotCode=@RobotCode, CurrentStage=@Stage, Score=@Score,
                PlayerHealth=@Health, Energy=@Energy, Anchors=@Anchors, Combo=@Combo, BossHealth=@BossHealth,
                PlayerX=@PlayerX, PlayerY=@PlayerY, CameraX=@CameraX, BossX=@BossX,
                BossDefeated=@BossDefeated, PickupMask=@PickupMask, UpdatedAt=SYSUTCDATETIME()
            WHERE CampaignId=@CampaignId;
            IF @@ROWCOUNT = 0
                INSERT dbo.CampaignState (CampaignId, RobotCode, CurrentStage, Score, PlayerHealth, Energy,
                    Anchors, Combo, BossHealth, PlayerX, PlayerY, CameraX, BossX, BossDefeated, PickupMask)
                VALUES (@CampaignId, @RobotCode, @Stage, @Score, @Health, @Energy, @Anchors, @Combo,
                    @BossHealth, @PlayerX, @PlayerY, @CameraX, @BossX, @BossDefeated, @PickupMask);";
        using var command = new SqlCommand(sql, connection, transaction);
        AddStateParameters(command, campaignId, robotCode, game);
        command.ExecuteNonQuery();
    }

    private static void WriteStageProgress(SqlConnection connection, SqlTransaction transaction, int campaignId, GameWorld game)
    {
        const string sql = @"
            UPDATE dbo.StageProgress SET Anchors=@Anchors, Score=@Score, BossDefeated=@BossDefeated,
                PlayerX=@PlayerX, PlayerY=@PlayerY, PickupMask=@PickupMask, UpdatedAt=SYSUTCDATETIME()
            WHERE CampaignId=@CampaignId AND StageNumber=@Stage;
            IF @@ROWCOUNT = 0
                INSERT dbo.StageProgress (CampaignId, StageNumber, Anchors, Score, BossDefeated, PlayerX, PlayerY, PickupMask)
                VALUES (@CampaignId, @Stage, @Anchors, @Score, @BossDefeated, @PlayerX, @PlayerY, @PickupMask);";
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@CampaignId", SqlDbType.Int).Value = campaignId;
        command.Parameters.Add("@Stage", SqlDbType.Int).Value = game.Stage;
        command.Parameters.Add("@Anchors", SqlDbType.Int).Value = game.Anchors;
        command.Parameters.Add("@Score", SqlDbType.Int).Value = game.Score;
        command.Parameters.Add("@BossDefeated", SqlDbType.Bit).Value = game.BossDefeated;
        command.Parameters.Add("@PlayerX", SqlDbType.Real).Value = game.PlayerX;
        command.Parameters.Add("@PlayerY", SqlDbType.Real).Value = game.PlayerY;
        command.Parameters.Add("@PickupMask", SqlDbType.Int).Value = game.PickupMask;
        command.ExecuteNonQuery();
    }

    private static void WriteSettings(SqlConnection connection, SqlTransaction transaction, int profileId, int musicIndex, bool muted)
    {
        const string sql = @"
            UPDATE dbo.PlayerSettings SET MusicIndex=@MusicIndex, Muted=@Muted, UpdatedAt=SYSUTCDATETIME()
            WHERE ProfileId=@ProfileId;
            IF @@ROWCOUNT = 0 INSERT dbo.PlayerSettings (ProfileId, MusicIndex, Muted)
                VALUES (@ProfileId, @MusicIndex, @Muted);";
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@ProfileId", SqlDbType.Int).Value = profileId;
        command.Parameters.Add("@MusicIndex", SqlDbType.TinyInt).Value = Math.Clamp(musicIndex, 0, 2);
        command.Parameters.Add("@Muted", SqlDbType.Bit).Value = muted;
        command.ExecuteNonQuery();
    }

    private static void WriteEvent(SqlConnection connection, SqlTransaction transaction, int campaignId, string type, string details)
    {
        using var command = new SqlCommand(@"
            INSERT dbo.CampaignEvents (CampaignId, EventType, Details)
            VALUES (@CampaignId, @Type, @Details);", connection, transaction);
        command.Parameters.Add("@CampaignId", SqlDbType.Int).Value = campaignId;
        command.Parameters.Add("@Type", SqlDbType.NVarChar, 32).Value = type.Length > 32 ? type[..32] : type;
        command.Parameters.Add("@Details", SqlDbType.NVarChar, 240).Value = details.Length > 240 ? details[..240] : details;
        command.ExecuteNonQuery();
    }

    private static void AddStateParameters(SqlCommand command, int campaignId, string robotCode, GameWorld game)
    {
        command.Parameters.Add("@CampaignId", SqlDbType.Int).Value = campaignId;
        command.Parameters.Add("@RobotCode", SqlDbType.NVarChar, 20).Value = robotCode;
        command.Parameters.Add("@Stage", SqlDbType.Int).Value = game.Stage;
        command.Parameters.Add("@Score", SqlDbType.Int).Value = Math.Max(0, game.Score);
        command.Parameters.Add("@Health", SqlDbType.Real).Value = Math.Max(0, game.PlayerHealth);
        command.Parameters.Add("@Energy", SqlDbType.Real).Value = Math.Clamp(game.Energy, 0, 100);
        command.Parameters.Add("@Anchors", SqlDbType.Int).Value = Math.Max(0, game.Anchors);
        command.Parameters.Add("@Combo", SqlDbType.Int).Value = Math.Max(0, game.Combo);
        command.Parameters.Add("@BossHealth", SqlDbType.Real).Value = Math.Max(0, game.BossHealth);
        command.Parameters.Add("@PlayerX", SqlDbType.Real).Value = Math.Max(0, game.PlayerX);
        command.Parameters.Add("@PlayerY", SqlDbType.Real).Value = Math.Max(0, game.PlayerY);
        command.Parameters.Add("@CameraX", SqlDbType.Real).Value = Math.Max(0, game.CameraX);
        command.Parameters.Add("@BossX", SqlDbType.Real).Value = Math.Max(0, game.BossX);
        command.Parameters.Add("@BossDefeated", SqlDbType.Bit).Value = game.BossDefeated;
        command.Parameters.Add("@PickupMask", SqlDbType.Int).Value = Math.Max(0, game.PickupMask);
    }

    private static NexusSavedCampaign ReadCampaign(SqlDataReader reader)
    {
        string code = reader.GetString(6);
        return new NexusSavedCampaign
        {
            CampaignId = reader.GetInt32(0), ProfileId = reader.GetInt32(1), PlayerName = reader.GetString(2),
            RobotName = reader.GetString(3), Status = reader.GetString(4), SavedAt = reader.GetDateTime(5),
            RobotIndex = code == "FULGOR" ? 1 : code == "VERTICE" ? 2 : 0,
            Stage = reader.GetInt32(7), Score = reader.GetInt32(8), PlayerHealth = reader.GetFloat(9),
            Energy = reader.GetFloat(10), Anchors = reader.GetInt32(11), Combo = reader.GetInt32(12),
            BossHealth = reader.GetFloat(13), PlayerX = reader.GetFloat(14), PlayerY = reader.GetFloat(15),
            CameraX = reader.GetFloat(16), BossX = reader.GetFloat(17), BossDefeated = reader.GetBoolean(18),
            PickupMask = reader.GetInt32(19), MusicIndex = reader.GetByte(20), Muted = reader.GetBoolean(21)
        };
    }

    private static string RobotCode(int index) => index switch { 1 => "FULGOR", 2 => "VERTICE", _ => "BASTION" };
}

internal sealed class NexusProfileDialog : Form
{
    private readonly TextBox _name = new() { MaxLength = 40, PlaceholderText = "Nombre del jugador" };
    public string PlayerName => _name.Text.Trim();

    public NexusProfileDialog()
    {
        Text = "NEXUS | Perfil"; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false; MaximizeBox = false; ClientSize = new Size(420, 160); BackColor = Color.FromArgb(10, 20, 32); ForeColor = Color.White;
        Controls.Add(new Label { Text = "Escribe el nombre para guardar tu campaña", Left = 22, Top = 18, Width = 370, Height = 25, ForeColor = Color.White });
        _name.SetBounds(22, 52, 370, 34); _name.Font = new Font("Segoe UI", 12); Controls.Add(_name);
        var ok = new Button { Text = "Continuar", DialogResult = DialogResult.OK, Left = 210, Top = 106, Width = 88 };
        var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Left = 304, Top = 106, Width = 88 };
        Controls.Add(ok); Controls.Add(cancel); AcceptButton = ok; CancelButton = cancel;
        ok.Click += (_, _) => { if (PlayerName.Length is < 2 or > 40) { DialogResult = DialogResult.None; MessageBox.Show(this, "El nombre debe tener entre 2 y 40 caracteres.", "NEXUS"); } };
    }
}

internal sealed class NexusSavedGamesDialog : Form
{
    private readonly NexusSqlPersistence _store;
    private readonly ListBox _items = new() { IntegralHeight = false };
    public NexusSavedCampaign? SelectedCampaign { get; private set; }
    public bool HasCampaigns => _items.Items.Count > 0;

    public NexusSavedGamesDialog(NexusSqlPersistence store)
    {
        _store = store; Text = "NEXUS | Campañas guardadas"; StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(680, 390); MinimumSize = new Size(680, 390); BackColor = Color.FromArgb(8, 17, 29); ForeColor = Color.White;
        Controls.Add(new Label { Text = "Selecciona una campaña para continuar o eliminar", Left = 20, Top = 16, Width = 620, Height = 24, ForeColor = Color.White });
        _items.SetBounds(20, 48, 620, 250); _items.Font = new Font("Segoe UI", 10); Controls.Add(_items);
        var cont = new Button { Text = "Continuar", Left = 324, Top = 318, Width = 100 };
        var del = new Button { Text = "Eliminar", Left = 430, Top = 318, Width = 100 };
        var close = new Button { Text = "Cerrar", Left = 536, Top = 318, Width = 100, DialogResult = DialogResult.Cancel };
        Controls.Add(cont); Controls.Add(del); Controls.Add(close); CancelButton = close;
        cont.Click += (_, _) => ContinueSelected(); del.Click += (_, _) => DeleteSelected();
        _items.DoubleClick += (_, _) => ContinueSelected();
        Reload();
    }

    private void Reload()
    {
        _items.DataSource = null;
        _items.DataSource = _store.GetCampaigns().ToList();
    }

    private void ContinueSelected()
    {
        if (_items.SelectedItem is not NexusSavedCampaign save) return;
        SelectedCampaign = _store.LoadCampaign(save.CampaignId);
        if (SelectedCampaign is null) { Reload(); MessageBox.Show(this, "La campaña ya no está disponible.", "NEXUS"); return; }
        DialogResult = DialogResult.OK; Close();
    }

    private void DeleteSelected()
    {
        if (_items.SelectedItem is not NexusSavedCampaign save) return;
        if (MessageBox.Show(this, $"¿Eliminar la campaña de {save.PlayerName}?", "NEXUS", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        _store.DeleteCampaign(save.CampaignId); Reload();
    }
}

