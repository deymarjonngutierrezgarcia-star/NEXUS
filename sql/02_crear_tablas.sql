USE NexusDB;
GO

/*
   NEXUS: El Umbral de Fuego — persistencia de campaña para el juego 2D C#.
   Script idempotente: crea las tablas faltantes y conserva los datos existentes.
*/
IF OBJECT_ID(N'dbo.Profiles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Profiles
    (
        ProfileId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Profiles PRIMARY KEY,
        DisplayName     NVARCHAR(40) NOT NULL,
        CreatedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_Profiles_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT UQ_Profiles_DisplayName UNIQUE (DisplayName),
        CONSTRAINT CK_Profiles_DisplayName CHECK (LEN(LTRIM(RTRIM(DisplayName))) BETWEEN 2 AND 40)
    );
END;
GO

IF OBJECT_ID(N'dbo.Robots', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Robots
    (
        Code            NVARCHAR(20) NOT NULL CONSTRAINT PK_Robots PRIMARY KEY,
        Name            NVARCHAR(40) NOT NULL CONSTRAINT UQ_Robots_Name UNIQUE,
        Role            NVARCHAR(60) NOT NULL,
        Weapon          NVARCHAR(80) NOT NULL,
        Skill           NVARCHAR(80) NOT NULL,
        MaxHealth       SMALLINT NOT NULL,
        Damage          SMALLINT NOT NULL,
        Speed           DECIMAL(4,2) NOT NULL,
        CONSTRAINT CK_Robots_Stats CHECK (MaxHealth > 0 AND Damage > 0 AND Speed > 0)
    );
END;
GO

IF OBJECT_ID(N'dbo.PlayerSettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PlayerSettings
    (
        ProfileId       INT NOT NULL CONSTRAINT PK_PlayerSettings PRIMARY KEY,
        MusicIndex      TINYINT NOT NULL CONSTRAINT DF_PlayerSettings_Music DEFAULT 0,
        Muted           BIT NOT NULL CONSTRAINT DF_PlayerSettings_Muted DEFAULT 0,
        UpdatedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_PlayerSettings_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_PlayerSettings_Profiles FOREIGN KEY (ProfileId) REFERENCES dbo.Profiles(ProfileId) ON DELETE CASCADE,
        CONSTRAINT CK_PlayerSettings_Music CHECK (MusicIndex BETWEEN 0 AND 2)
    );
END;
GO

IF OBJECT_ID(N'dbo.Campaigns', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Campaigns
    (
        CampaignId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Campaigns PRIMARY KEY,
        ProfileId       INT NOT NULL,
        Title           NVARCHAR(80) NOT NULL,
        Status          NVARCHAR(20) NOT NULL CONSTRAINT DF_Campaigns_Status DEFAULT N'En curso',
        CreatedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_Campaigns_CreatedAt DEFAULT SYSUTCDATETIME(),
        SavedAt         DATETIME2(0) NOT NULL CONSTRAINT DF_Campaigns_SavedAt DEFAULT SYSUTCDATETIME(),
        CompletedAt     DATETIME2(0) NULL,
        CONSTRAINT FK_Campaigns_Profiles FOREIGN KEY (ProfileId) REFERENCES dbo.Profiles(ProfileId) ON DELETE CASCADE,
        CONSTRAINT CK_Campaigns_Status CHECK (Status IN (N'En curso', N'Completada', N'Abandonada'))
    );
    CREATE INDEX IX_Campaigns_Profile_SavedAt ON dbo.Campaigns(ProfileId, SavedAt DESC);
END;
GO

IF OBJECT_ID(N'dbo.CampaignState', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CampaignState
    (
        CampaignId      INT NOT NULL CONSTRAINT PK_CampaignState PRIMARY KEY,
        RobotCode       NVARCHAR(20) NOT NULL,
        CurrentStage    TINYINT NOT NULL,
        Score           INT NOT NULL CONSTRAINT DF_CampaignState_Score DEFAULT 0,
        PlayerHealth    REAL NOT NULL,
        Energy          REAL NOT NULL,
        Anchors         SMALLINT NOT NULL CONSTRAINT DF_CampaignState_Anchors DEFAULT 0,
        Combo           INT NOT NULL CONSTRAINT DF_CampaignState_Combo DEFAULT 0,
        BossHealth      REAL NOT NULL,
        PlayerX         REAL NOT NULL,
        PlayerY         REAL NOT NULL,
        CameraX         REAL NOT NULL CONSTRAINT DF_CampaignState_CameraX DEFAULT 0,
        BossX           REAL NOT NULL,
        BossDefeated    BIT NOT NULL CONSTRAINT DF_CampaignState_BossDefeated DEFAULT 0,
        PickupMask      INT NOT NULL CONSTRAINT DF_CampaignState_PickupMask DEFAULT 0,
        UpdatedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_CampaignState_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_CampaignState_Campaigns FOREIGN KEY (CampaignId) REFERENCES dbo.Campaigns(CampaignId) ON DELETE CASCADE,
        CONSTRAINT FK_CampaignState_Robots FOREIGN KEY (RobotCode) REFERENCES dbo.Robots(Code),
        CONSTRAINT CK_CampaignState_Stage CHECK (CurrentStage BETWEEN 0 AND 2),
        CONSTRAINT CK_CampaignState_NonNegative CHECK (Score >= 0 AND Anchors >= 0 AND Combo >= 0 AND PickupMask >= 0),
        CONSTRAINT CK_CampaignState_Vitals CHECK (PlayerHealth >= 0 AND Energy BETWEEN 0 AND 100 AND BossHealth >= 0)
    );
END;
GO

IF OBJECT_ID(N'dbo.StageProgress', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.StageProgress
    (
        CampaignId      INT NOT NULL,
        StageNumber     TINYINT NOT NULL,
        Anchors         SMALLINT NOT NULL CONSTRAINT DF_StageProgress_Anchors DEFAULT 0,
        Score           INT NOT NULL CONSTRAINT DF_StageProgress_Score DEFAULT 0,
        BossDefeated    BIT NOT NULL CONSTRAINT DF_StageProgress_BossDefeated DEFAULT 0,
        PlayerX         REAL NOT NULL CONSTRAINT DF_StageProgress_PlayerX DEFAULT 0,
        PlayerY         REAL NOT NULL CONSTRAINT DF_StageProgress_PlayerY DEFAULT 0,
        PickupMask      INT NOT NULL CONSTRAINT DF_StageProgress_PickupMask DEFAULT 0,
        UpdatedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_StageProgress_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_StageProgress PRIMARY KEY (CampaignId, StageNumber),
        CONSTRAINT FK_StageProgress_Campaigns FOREIGN KEY (CampaignId) REFERENCES dbo.Campaigns(CampaignId) ON DELETE CASCADE,
        CONSTRAINT CK_StageProgress_Stage CHECK (StageNumber BETWEEN 0 AND 2),
        CONSTRAINT CK_StageProgress_NonNegative CHECK (Anchors >= 0 AND Score >= 0 AND PickupMask >= 0)
    );
END;
GO

IF OBJECT_ID(N'dbo.CampaignEvents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CampaignEvents
    (
        EventId         BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CampaignEvents PRIMARY KEY,
        CampaignId      INT NOT NULL,
        EventType       NVARCHAR(32) NOT NULL,
        Details         NVARCHAR(240) NOT NULL,
        CreatedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_CampaignEvents_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_CampaignEvents_Campaigns FOREIGN KEY (CampaignId) REFERENCES dbo.Campaigns(CampaignId) ON DELETE CASCADE
    );
    CREATE INDEX IX_CampaignEvents_Campaign_CreatedAt ON dbo.CampaignEvents(CampaignId, CreatedAt DESC);
END;
GO

MERGE dbo.Robots AS target
USING (VALUES
    (N'BASTION', N'BASTIÓN', N'Defensa pesada', N'Martillo de asedio', N'Escudo cinético', 180, 25, CAST(4.20 AS DECIMAL(4,2))),
    (N'FULGOR', N'FULGOR', N'Asalto de plasma', N'Glaive de plasma + cañón', N'Corte de reactor', 140, 34, CAST(5.10 AS DECIMAL(4,2))),
    (N'VERTICE', N'VÉRTICE', N'Intercepción veloz', N'Lanzas electromagnéticas', N'Impulso de fase', 125, 22, CAST(6.20 AS DECIMAL(4,2)))
) AS source(Code, Name, Role, Weapon, Skill, MaxHealth, Damage, Speed)
ON target.Code = source.Code
WHEN MATCHED THEN UPDATE SET Name=source.Name, Role=source.Role, Weapon=source.Weapon,
    Skill=source.Skill, MaxHealth=source.MaxHealth, Damage=source.Damage, Speed=source.Speed
WHEN NOT MATCHED THEN INSERT (Code, Name, Role, Weapon, Skill, MaxHealth, Damage, Speed)
    VALUES (source.Code, source.Name, source.Role, source.Weapon, source.Skill, source.MaxHealth, source.Damage, source.Speed);
GO

/* Se conserva dbo.Partidas, tabla legada, para no borrar información anterior. */

