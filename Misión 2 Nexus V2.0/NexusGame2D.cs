using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
using NAudio.Wave;
using NAudio.Vorbis;

namespace Nexus2D;

internal static class Bootstrap
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new NexusMainForm());
    }
}
internal enum ScreenMode { MainMenu, RobotSelect, Playing, Paused, Settings, Bestiary, Controls, OperationMap, Credits, Victory, Defeat }

internal sealed class RobotSpec
{
    public string Name { get; init; } = "";
    public string Role { get; init; } = "";
    public string Weapon { get; init; } = "";
    public string Skill { get; init; } = "";
    public Color Accent { get; init; }
    public float Speed { get; init; }
    public int MaxHealth { get; init; }
    public int Damage { get; init; }
}

internal sealed class GameWorld
{
    public readonly RobotSpec[] Robots =
    {
        new() { Name="BASTIÓN", Role="Defensa pesada", Weapon="Martillo de asedio", Skill="Escudo cinético", Accent=Color.FromArgb(55,207,224), Speed=4.2f, MaxHealth=180, Damage=25 },
        new() { Name="FULGOR", Role="Asalto de plasma", Weapon="Glaive de plasma + cañón", Skill="Corte de reactor", Accent=Color.FromArgb(255,128,54), Speed=5.1f, MaxHealth=140, Damage=34 },
        new() { Name="VÉRTICE", Role="Intercepción veloz", Weapon="Lanzas electromagnéticas", Skill="Impulso de fase", Accent=Color.FromArgb(156,132,255), Speed=6.2f, MaxHealth=125, Damage=22 }
    };
    public readonly string[] StageNames = { "MUELLE DE KAIRO", "DISTRITO EN LLAMAS", "FOSA DEL UMBRAL" };
    public readonly string[] BossNames = { "ABISARIO", "BRASA ROJA", "NOCTURNA" };
    public readonly string[] Objectives = { "Activa las anclas y derrota al Abisario.", "Cruza el distrito y detén a Brasa Roja.", "Cierra la brecha y derrota a Nocturna." };
    public readonly Color[] Accents = { Color.FromArgb(40,220,238), Color.FromArgb(255,139,59), Color.FromArgb(147,133,255) };
    public readonly List<RectangleF> Platforms = new();
    public readonly List<Pickup> Pickups = new();
    public readonly List<BossProjectile> BossProjectiles = new();
    public readonly HashSet<Keys> Down = new();
    public ScreenMode Screen = ScreenMode.MainMenu;
    public int RobotIndex, Stage, SelectedStage, MusicIndex=0;
    public int ProfileId, CampaignId;
    public string PlayerName="";
    public string PersistenceStatus="Guardado local activo";
    public bool Muted;
    public float PlayerX=160, PlayerY=480, VY, CameraX, BossX=1840, BossY=458;
    public float SafePlayerX=160, SafePlayerY=540;
    public int PlayerFacing=1;
    public int BossFacing=-1;
    public float PlayerHealth=140, BossHealth=260, Energy=100;
    public float AttackTimer, AttackEffect, SpecialTimer, BossAttackTimer, BossAttackEffect, BossFireTimer, BossJumpTimer, BossJumpTime, Invulnerability, AnimationTime;
    public float WorldWidth=4550;
    public int Anchors=0, Combo=0, Score=0;
    public bool Grounded, Shielding, BossDefeated, BossClawActive, HasSave;
    public int SaveStage;

    public RobotSpec Hero => Robots[RobotIndex];
    public string Boss => BossNames[Stage];
    public bool HasCampaign => HasSave;
    public int PickupMask
    {
        get
        {
            int mask=0;
            for(int i=0;i<Pickups.Count&&i<31;i++)if(Pickups[i].Collected)mask|=1<<i;
            return mask;
        }
    }
    public GameWorld() { LoadSave(); }

    public void NewGame(int robot,int stage=0)
    {
        RobotIndex=Math.Clamp(robot,0,Robots.Length-1);Stage=Math.Clamp(stage,0,StageNames.Length-1);SelectedStage=Stage;Score=0;StartStage();Screen=ScreenMode.Playing;
    }
    public void ContinueGame()
    {
        if(!HasSave) return;
        Stage=Math.Clamp(SaveStage,0,2); RobotIndex=Math.Clamp(RobotIndex,0,2); StartStage(); Screen=ScreenMode.Playing;
    }

    public void RestoreCampaign(NexusSavedCampaign save)
    {
        CampaignId=save.CampaignId;ProfileId=save.ProfileId;PlayerName=save.PlayerName;
        RobotIndex=Math.Clamp(save.RobotIndex,0,Robots.Length-1);Stage=Math.Clamp(save.Stage,0,StageNames.Length-1);SelectedStage=Stage;
        StartStage();
        Score=Math.Max(0,save.Score);PlayerHealth=Math.Clamp(save.PlayerHealth,1,Hero.MaxHealth);Energy=Math.Clamp(save.Energy,0,100);
        Anchors=Math.Clamp(save.Anchors,0,7);Combo=Math.Max(0,save.Combo);BossHealth=Math.Max(0,save.BossHealth);
        PlayerX=Math.Clamp(save.PlayerX,0,WorldWidth-80);PlayerY=Math.Clamp(save.PlayerY,80,640);CameraX=Math.Clamp(save.CameraX,0,WorldWidth-1280);
        BossX=Math.Clamp(save.BossX,0,WorldWidth-100);BossDefeated=save.BossDefeated;MusicIndex=Math.Clamp(save.MusicIndex,0,2);Muted=save.Muted;
        for(int i=0;i<Pickups.Count&&i<31;i++)Pickups[i].Collected=(save.PickupMask&(1<<i))!=0;
        SafePlayerX=PlayerX;SafePlayerY=PlayerY;VY=0;Grounded=true;HasSave=true;SaveStage=Stage;Screen=ScreenMode.Playing;
        PersistenceStatus=$"Campaña SQL {CampaignId} · {PlayerName}";
    }
    public void StartStage()
    {
        PlayerX=160;PlayerY=442;SafePlayerX=160;SafePlayerY=540;VY=0;CameraX=0;PlayerHealth=Hero.MaxHealth;Energy=100;
        BossX=1860;BossY=400;BossHealth=260+Stage*100;AttackTimer=AttackEffect=SpecialTimer=BossAttackTimer=BossAttackEffect=BossFireTimer=BossJumpTime=Invulnerability=AnimationTime=0;
        BossFacing=-1;BossClawActive=false;BossJumpTimer=95;BossProjectiles.Clear();
        Anchors=0;Combo=0;BossDefeated=false;Grounded=false;Shielding=false;
        Platforms.Clear();Pickups.Clear();
        float[] tops=Stage switch { 0=>new float[]{565,510,575,485,555,520,590,505,565,545,520,580}, 1=>new float[]{570,500,548,475,555,505,585,480,550,510,575,520}, _=>new float[]{585,520,470,535,490,560,505,455,530,485,555,505} };
        for(int i=0;i<tops.Length;i++)
        {
            float x=i*370;float width=(i%3==0)?330:285;
            Platforms.Add(new RectangleF(x,tops[i],width,170));
            if(i%2==1) Platforms.Add(new RectangleF(x+120,tops[i]-125,165,30));
        }
        Platforms.Insert(0,new RectangleF(0,605,400,190));
        Platforms.Add(new RectangleF(WorldWidth-350,565,350,220));
        for(int i=0;i<7;i++)Pickups.Add(new Pickup(540+i*555,Stage==2?430+(i%2)*60:460+(i%3)*25,PickupKind.Anchor));
        Pickups.Add(new Pickup(910,445,PickupKind.Repair));Pickups.Add(new Pickup(2870,455,PickupKind.Repair));
        SaveStage=Stage;HasSave=true;Save();
    }

    public void Tick(float dt)
    {
        if(Screen!=ScreenMode.Playing)return;
        float step=Math.Clamp(dt*60,0,2.2f); AnimationTime+=dt; AttackTimer=Math.Max(0,AttackTimer-step);AttackEffect=Math.Max(0,AttackEffect-step);
        SpecialTimer=Math.Max(0,SpecialTimer-step);BossAttackTimer=Math.Max(0,BossAttackTimer-step);BossAttackEffect=Math.Max(0,BossAttackEffect-step);BossFireTimer=Math.Max(0,BossFireTimer-step);BossJumpTimer=Math.Max(0,BossJumpTimer-step);BossJumpTime=Math.Max(0,BossJumpTime-step);Invulnerability=Math.Max(0,Invulnerability-step);
        RobotSpec spec=Hero;
        float move=0;
        if(Down.Contains(Keys.A)||Down.Contains(Keys.Left))move-=1;
        if(Down.Contains(Keys.D)||Down.Contains(Keys.Right))move+=1;
        if(move!=0)PlayerFacing=move<0?-1:1;
        PlayerX=Math.Clamp(PlayerX+move*spec.Speed*step,0,WorldWidth-80);
        if((Down.Contains(Keys.Space)||Down.Contains(Keys.W)||Down.Contains(Keys.Up))&&Grounded){VY=-12.5f;Grounded=false;}
        VY=Math.Min(15,VY+.55f*step);float oldBottom=PlayerY+65;PlayerY+=VY*step;Grounded=false;
        foreach(RectangleF p in Platforms)
            if(PlayerX+30>p.Left && PlayerX+4<p.Right && oldBottom<=p.Top && PlayerY+65>=p.Top && VY>=0)
            {PlayerY=p.Top-65;VY=0;Grounded=true;SafePlayerX=PlayerX;SafePlayerY=PlayerY;}
        // A missed jump returns the mech to its last platform instead of letting it vanish below the arena.
        if(PlayerY>740)
        {PlayerX=SafePlayerX;PlayerY=SafePlayerY;VY=0;Grounded=true;PlayerHealth=Math.Max(1,PlayerHealth-12);Invulnerability=75;}
        Shielding=Down.Contains(Keys.L)||Down.Contains(Keys.ShiftKey);
        if((Down.Contains(Keys.J)||Down.Contains(Keys.X))&&AttackTimer<=0)
        {AttackTimer=20;AttackEffect=12;HitBoss(spec.Damage);}
        if((Down.Contains(Keys.K)||Down.Contains(Keys.C))&&SpecialTimer<=0&&Energy>=35)
        {Energy-=35;SpecialTimer=100;AttackEffect=24;HitBoss(spec.Damage*2.25f);}
        if((Down.Contains(Keys.E)||Down.Contains(Keys.F))&&Energy<100)Energy=Math.Min(100,Energy+.65f*step);
        // Pickups are collected by touch; anchors are spread through the long arena.
        foreach(Pickup p in Pickups.Where(p=>!p.Collected))
            if(Math.Abs(PlayerX-p.X)<48 && Math.Abs(PlayerY+34-p.Y)<72)
            {p.Collected=true;if(p.Kind==PickupKind.Anchor)Anchors++;else PlayerHealth=Math.Min(spec.MaxHealth,PlayerHealth+42);}
        // Each operation has its own living kaiju: it tracks the mech, leaps and alternates ranged fire with close claws.
        if(!BossDefeated)
        {
            float distance=PlayerX-BossX;
            BossFacing=distance<0?-1:1;
            if(Math.Abs(distance)>145&&Math.Abs(distance)<720)BossX+=Math.Sign(distance)*.78f*step;
            if(BossJumpTimer<=0&&Math.Abs(distance)<620&&BossJumpTime<=0){BossJumpTime=48;BossJumpTimer=155;}
            float jumpArc=0;
            if(BossJumpTime>0){float progress=1-BossJumpTime/48f;jumpArc=(float)Math.Sin(progress*Math.PI)*132;}
            BossY=455+(float)Math.Sin(AnimationTime*2.2f)*6-jumpArc;
            if(Math.Abs(distance)<182&&BossAttackTimer<=0)
            {
                BossAttackTimer=67;BossAttackEffect=22;BossClawActive=true;
                // The sweeping claw only connects at close range; the shield reduces its hit.
                if(Invulnerability<=0){PlayerHealth-=Shielding?5:21;Invulnerability=38;Combo=0;}
            }
            else if(Math.Abs(distance)>=182&&Math.Abs(distance)<600&&BossFireTimer<=0)
            {
                BossFireTimer=104;
                BossClawActive=false;
                float targetY=PlayerY+30-(BossY-35);
                float vx=BossFacing*6.4f,vy=Math.Clamp(targetY/Math.Max(1,Math.Abs(distance)/6.4f),-3.5f,3.5f);
                BossProjectiles.Add(new BossProjectile(BossX+BossFacing*120,BossY-42,vx,vy));
                BossAttackEffect=10;
            }
        }
        for(int i=BossProjectiles.Count-1;i>=0;i--)
        {
            BossProjectile shot=BossProjectiles[i];shot.X+=shot.VX*step;shot.Y+=shot.VY*step;shot.VY+=.10f*step;shot.Life-=step;
            if(Math.Abs(shot.X-PlayerX)<42&&Math.Abs(shot.Y-(PlayerY+27))<64)
            {if(Invulnerability<=0){PlayerHealth-=Shielding?4:16;Invulnerability=36;Combo=0;if(PlayerHealth<=0){PlayerHealth=0;Screen=ScreenMode.Defeat;}}BossProjectiles.RemoveAt(i);}
            else if(shot.Life<=0||shot.X<0||shot.X>WorldWidth||shot.Y>760)BossProjectiles.RemoveAt(i);
        }
        CameraX=Math.Clamp(PlayerX-430,0,WorldWidth-1280);
        if(BossDefeated&&PlayerX>WorldWidth-210)
        {if(Stage<2){Stage++;StartStage();}else{Screen=ScreenMode.Victory;SaveStage=0;HasSave=false;Save();}}
    }

    private void HitBoss(float damage)
    {
        if(BossDefeated||Math.Abs(PlayerX-BossX)>240)return;
        BossHealth-=damage;Combo++;Score+=15;
        if(BossHealth<=0){BossHealth=0;BossDefeated=true;Score+=350;Energy=100;}
    }
    public void LoadSave()
    {
        try{string path=SavePath;if(File.Exists(path)){string[] v=File.ReadAllText(path).Split('|');if(v.Length>=3){HasSave=v[0]=="1";SaveStage=int.Parse(v[1]);RobotIndex=int.Parse(v[2]);if(v.Length>=4)MusicIndex=Math.Clamp(int.Parse(v[3]),0,2);if(v.Length>=5)Muted=v[4]=="1";}}}catch{HasSave=false;}
    }
    public void Save()
    {
        try{Directory.CreateDirectory(Path.GetDirectoryName(SavePath)!);File.WriteAllText(SavePath,$"{(HasSave?1:0)}|{SaveStage}|{RobotIndex}|{MusicIndex}|{(Muted?1:0)}");}catch{}
    }
    private static string SavePath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NEXUS","save.dat");
}

internal enum PickupKind { Anchor, Repair }
internal sealed class BossProjectile(float x,float y,float vx,float vy)
{
    public float X=x,Y=y,VX=vx,VY=vy,Life=150;
}
internal sealed class Pickup(float x,float y,PickupKind kind)
{
    public float X=x,Y=y;public PickupKind Kind=kind;public bool Collected;
}

internal sealed class NexusMainForm : Form
{
    private readonly GameWorld game=new();
    private readonly NexusSqlPersistence sql=new();
    private readonly NexusMusic music=new();
    private int playingMusicIndex=-1;
    private DateTime lastSqlSaveUtc=DateTime.MinValue;
    private readonly System.Windows.Forms.Timer timer=new(){Interval=16};
    private DateTime lastFrame=DateTime.UtcNow;
    private readonly Random random=new(73);
    private readonly List<(float X,float Y,float R,float Speed)> motes=new();
    private RectangleF[] menuButtons=Array.Empty<RectangleF>();
    private RectangleF[] robotCards=Array.Empty<RectangleF>();
    private RectangleF[] musicCards=Array.Empty<RectangleF>();
    private int hoveredMenu=-1, hoveredRobot=-1, hoveredMusic=-1;
    private bool settingsReturnToPause;

    public NexusMainForm()
    {
        this.Text="NEXUS: EL UMBRAL DE FUEGO";MinimumSize=new Size(1000,680);Size=new Size(1440,900);StartPosition=FormStartPosition.CenterScreen;
        BackColor=Color.FromArgb(5,12,21);DoubleBuffered=true;KeyPreview=true;
        for(int i=0;i<150;i++)motes.Add((random.Next(1280),random.Next(720),random.Next(1,4),random.Next(5,24)));
        timer.Tick+=(_,_)=>{DateTime now=DateTime.UtcNow;float dt=(float)(now-lastFrame).TotalSeconds;lastFrame=now;game.Tick(dt);PersistCampaignIfDue(now);UpdateMusic();Invalidate();};timer.Start();
        KeyDown+=OnGameKeyDown;KeyUp+=(_,e)=>game.Down.Remove(e.KeyCode);MouseMove+=OnGameMouseMove;
        Deactivate+=(_,_)=>
        {
            game.Down.Clear();
            if(game.Screen==ScreenMode.Playing)game.Screen=ScreenMode.Paused;
        };
        FormClosing+=(_,_)=>{if(game.CampaignId>0)SaveCampaignToSql();game.Save();timer.Stop();music.Dispose();};
    }

    private void StartCampaign(int robot,int stage=0)
    {
        using var profileDialog=new NexusProfileDialog();
        if(profileDialog.ShowDialog(this)!=DialogResult.OK)return;
        try
        {
            int profileId=sql.GetOrCreateProfile(profileDialog.PlayerName);
            (int musicIndex,bool muted)=sql.GetSettings(profileId);
            game.ProfileId=profileId;game.PlayerName=profileDialog.PlayerName;game.CampaignId=0;
            game.MusicIndex=musicIndex;game.Muted=muted;game.NewGame(robot,stage);
            game.CampaignId=sql.CreateCampaign(profileId,game.RobotIndex,game);
            game.PersistenceStatus=$"SQL conectado · campaña {game.CampaignId}";lastSqlSaveUtc=DateTime.UtcNow;
        }
        catch(Exception ex)
        {
            game.ProfileId=0;game.CampaignId=0;game.PlayerName=profileDialog.PlayerName;
            game.NewGame(robot,stage);game.PersistenceStatus="SQL no disponible · guardado local";
            MessageBox.Show(this,"No se pudo conectar o guardar en SQL Server. La partida se iniciará y seguirá guardándose localmente.\n\nRevisa sql/01_crear_base.sql, sql/02_crear_tablas.sql y la variable NEXUS_SQLSERVER.\n\nDetalle: "+ex.Message,"NEXUS | Persistencia",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }
        Invalidate();
    }

    private void OpenSavedCampaigns()
    {
        try
        {
            using var dialog=new NexusSavedGamesDialog(sql);
            if(dialog.ShowDialog(this)==DialogResult.OK&&dialog.SelectedCampaign is NexusSavedCampaign save)
            {game.RestoreCampaign(save);lastSqlSaveUtc=DateTime.UtcNow;}
            else if(!dialog.HasCampaigns&&game.HasCampaign)
            {game.ContinueGame();MessageBox.Show(this,"No hay campañas SQL disponibles. Se abrió el último avance local, que solo conserva zona y robot.","NEXUS",MessageBoxButtons.OK,MessageBoxIcon.Information);}
            else if(!dialog.HasCampaigns)MessageBox.Show(this,"Todavía no hay campañas guardadas. Elige Nueva campaña para crear la primera.","NEXUS",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
        catch(Exception ex)
        {
            if(game.HasCampaign)
            {
                game.ContinueGame();game.PersistenceStatus="SQL no disponible · guardado local";
                MessageBox.Show(this,"No se pudo leer NexusDB. Se abrió el último avance local. Para habilitar el guardado SQL, ejecuta los scripts de la carpeta sql.\n\nDetalle: "+ex.Message,"NEXUS | Persistencia",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
            else MessageBox.Show(this,"No se pudo abrir la lista de campañas. Ejecuta primero los scripts de la carpeta sql y revisa NEXUS_SQLSERVER.\n\nDetalle: "+ex.Message,"NEXUS | Persistencia",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }
        Invalidate();
    }

    private void PersistCampaignIfDue(DateTime now)
    {
        if(game.CampaignId>0&&game.Screen==ScreenMode.Playing&&(now-lastSqlSaveUtc).TotalSeconds>=12)SaveCampaignToSql();
    }

    private void SaveCampaignToSql(string? eventType=null,bool notify=false)
    {
        if(game.CampaignId<=0)return;
        try
        {
            sql.SaveCampaign(game,eventType);lastSqlSaveUtc=DateTime.UtcNow;
            game.PersistenceStatus=$"SQL guardado · {DateTime.Now:HH:mm:ss}";
        }
        catch(Exception ex)
        {
            lastSqlSaveUtc=DateTime.UtcNow;
            game.PersistenceStatus="Error SQL · avance local conservado";
            if(notify)MessageBox.Show(this,"La partida se conservó localmente, pero no se pudo actualizar NexusDB.\n\n"+ex.Message,"NEXUS | Guardado",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }
    }

    private void SaveSettingsToSql()
    {
        if(game.ProfileId<=0)return;
        try{sql.SaveSettings(game.ProfileId,game.MusicIndex,game.Muted);}
        catch(Exception ex){game.PersistenceStatus="No se guardaron los ajustes en SQL";MessageBox.Show(this,"No se pudo guardar la música en NexusDB.\n\n"+ex.Message,"NEXUS | Ajustes",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }

    private void UpdateMusic()
    {
        if(game.Muted){if(music.IsPlaying)music.Stop();return;}
        if(playingMusicIndex!=game.MusicIndex||!music.HasTrack)
        {
            playingMusicIndex=game.MusicIndex;
            music.Play(TrackPath(game.MusicIndex));
        }
        else if(!music.IsPlaying&&music.CanLoop)music.Play(TrackPath(game.MusicIndex));
    }

    private static string TrackPath(int index)=>Path.Combine(AppContext.BaseDirectory,"Assets","Music",index switch
    {
        1=>"The_Final_Battle_CC0.ogg",
        2=>"Batalha_1_CC_BY.ogg",
        _=>"War_Theme_CC0.ogg"
    });

    private void OnGameKeyDown(object? sender,KeyEventArgs e)
    {
        if(e.KeyCode==Keys.F5){SaveCampaignToSql("Guardado manual",true);game.Save();e.SuppressKeyPress=true;return;}
        if(e.KeyCode==Keys.Escape){if(game.Screen==ScreenMode.Playing)game.Screen=ScreenMode.Paused;else if(game.Screen==ScreenMode.Paused)game.Screen=ScreenMode.Playing;else if(game.Screen==ScreenMode.Settings)game.Screen=settingsReturnToPause?ScreenMode.Paused:ScreenMode.MainMenu;else if(game.Screen!=ScreenMode.MainMenu)game.Screen=ScreenMode.MainMenu;Invalidate();return;}
        if(e.KeyCode==Keys.Enter)
        {
            if(game.Screen==ScreenMode.MainMenu){game.Screen=ScreenMode.RobotSelect;}
            else if(game.Screen==ScreenMode.RobotSelect)StartCampaign(game.RobotIndex);
            else if(game.Screen==ScreenMode.OperationMap)StartCampaign(game.RobotIndex,game.SelectedStage);
            else if(game.Screen==ScreenMode.Paused)game.Screen=ScreenMode.Playing;
            else if(game.Screen==ScreenMode.Victory||game.Screen==ScreenMode.Defeat)game.Screen=ScreenMode.MainMenu;
        }
        if(e.KeyCode==Keys.J||e.KeyCode==Keys.K||e.KeyCode==Keys.X||e.KeyCode==Keys.C)e.SuppressKeyPress=true;
        game.Down.Add(e.KeyCode);
    }

    private PointF ToGamePoint(MouseEventArgs e)
        => new(e.X/Math.Max(1,ClientSize.Width/1280f),e.Y/Math.Max(1,ClientSize.Height/720f));

    private void OnGameMouseMove(object? sender,MouseEventArgs e)
    {
        PointF p=ToGamePoint(e);int menu=-1,robot=-1,musicIndex=-1;
        if(game.Screen==ScreenMode.MainMenu)
        {for(int i=0;i<8;i++)if(new RectangleF(58,262+i*48,334,40).Contains(p)){menu=i;break;}}
        else if(game.Screen==ScreenMode.RobotSelect)
        {for(int i=0;i<3;i++)if(new RectangleF(70+i*390,142,350,447).Contains(p)){robot=i;break;}}
        else if(game.Screen==ScreenMode.Settings)
        {for(int i=0;i<3;i++)if(new RectangleF(282,216+i*78,716,60).Contains(p)){musicIndex=i;break;}}
        if(menu!=hoveredMenu||robot!=hoveredRobot||musicIndex!=hoveredMusic)
        {hoveredMenu=menu;hoveredRobot=robot;hoveredMusic=musicIndex;Invalidate();}
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        float sx=ClientSize.Width/1280f,sy=ClientSize.Height/720f;g.ScaleTransform(sx,sy);
        if(game.Screen==ScreenMode.Playing)DrawGameplay(g);else DrawBackdrop(g,game.Screen==ScreenMode.MainMenu?0:game.Stage);
        switch(game.Screen)
        {
            case ScreenMode.MainMenu:DrawMainMenu(g);break;
            case ScreenMode.RobotSelect:DrawRobotSelect(g);break;
            case ScreenMode.Settings:DrawSettings(g);break;
            case ScreenMode.Bestiary:DrawInfo(g,true);break;
            case ScreenMode.Controls:DrawInfo(g,false);break;
            case ScreenMode.OperationMap:DrawOperationMap(g);break;
            case ScreenMode.Credits:DrawCredits(g);break;
            case ScreenMode.Paused:DrawGameplay(g);DrawPause(g);break;
            case ScreenMode.Victory:DrawEnd(g,true);break;
            case ScreenMode.Defeat:DrawEnd(g,false);break;
        }
    }

    private static Brush B(Color c)=>new SolidBrush(c);
    private static void DrawText(Graphics g,string s,float x,float y,float size,Color c,bool bold=false)
    {using Font f=new("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);using Brush b=B(c);g.DrawString(s,f,b,x,y);}
    private static void Center(Graphics g,string s,float x,float y,float size,Color c,bool bold=false)
    {using Font f=new("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);SizeF m=g.MeasureString(s,f);using Brush b=B(c);g.DrawString(s,f,b,x-m.Width/2,y);}
    private static Pen RoundPen(Color color,float width)
        => new Pen(color,width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
    private static void Panel(Graphics g,RectangleF r,Color? tint=null)
    {using Brush b=new SolidBrush(tint??Color.FromArgb(218,5,14,24));using Pen p=new(Color.FromArgb(130,82,145,159),1.2f);g.FillRounded(r,12,b,p);}
    private static void Button(Graphics g,RectangleF r,string text,bool active=false,bool enabled=true)
    {Color fill=active?Color.FromArgb(230,75,215,224):Color.FromArgb(225,15,29,42);Color border=active?Color.FromArgb(255,137,244,246):Color.FromArgb(155,88,120,137);if(!enabled){fill=Color.FromArgb(150,14,23,31);border=Color.FromArgb(90,55,71,80);}using Brush b=B(fill);using Pen p=new(border,active?2:1.3f);g.FillRounded(r,7,b,p);Center(g,text,r.X+r.Width/2,r.Y+r.Height/2-9,15,active?Color.FromArgb(7,26,34):Color.FromArgb(226,236,239),true);}

    private void DrawBackdrop(Graphics g,int stage)
    {
        Color top=Color.FromArgb(7,18,30),bot=Color.FromArgb(20,45,56);
        using(var bg=new LinearGradientBrush(new Rectangle(0,0,1280,720),top,bot,90))g.FillRectangle(bg,0,0,1280,720);
        // storm moon and atmospheric shaft
        using(Brush haze=new SolidBrush(Color.FromArgb(18,65,205,217)))g.FillEllipse(haze,804,52,315,315);
        using(Brush moon=new SolidBrush(Color.FromArgb(28,157,198,203)))g.FillEllipse(moon,856,92,208,208);
        using(var shaft=new LinearGradientBrush(new Rectangle(930,180,165,440),Color.FromArgb(40,50,220,232),Color.FromArgb(0,30,180,205),90))g.FillRectangle(shaft,930,180,165,440);
        for(int i=0;i<motes.Count;i++)
        {var m=motes[i];float y=(m.Y+(float)(DateTime.Now.TimeOfDay.TotalSeconds*m.Speed))%680;using Brush b=new SolidBrush(Color.FromArgb(65+(i%4)*25,i%3==0?255:80,i%3==1?180:128,i%2==0?58:222));g.FillEllipse(b,m.X,y,m.R,m.R);}
        DrawCity(g,stage,0,500,1.0f,Color.FromArgb(10,19,28),false);
        DrawCity(g,stage,0,545,.68f,Color.FromArgb(17,28,37),true);
        PointF[] ground={new(0,592),new(155,566),new(322,599),new(504,563),new(701,596),new(930,565),new(1110,594),new(1280,570),new(1280,720),new(0,720)};
        using Brush groundBrush=new SolidBrush(Color.FromArgb(20,31,39));g.FillPolygon(groundBrush,ground);
        using Pen ridge=new(Color.FromArgb(95,140,151,150),1.5f);g.DrawLines(ridge,ground.Take(8).ToArray());
        for(int i=0;i<38;i++){float x=(i*73+(float)(DateTime.Now.TimeOfDay.TotalSeconds*12))%1280;float y=615+(i*31)%85;using Pen p=new(Color.FromArgb(32,73,193,208),1);g.DrawLine(p,x,y,x+18,y+2);}
    }

    private static void DrawCity(Graphics g,int stage,float camera,float baseline,float scale,Color color,bool lights)
    {
        int[] widths={90,115,130,86,142,105,124,100,147,93,124,131,100,115,148,111};int[] heights={195,258,169,293,226,178,267,196,310,231,183,282,222,255,191,278};
        float x=-((camera*(lights?.22f:.11f))%1550);int idx=0;
        while(x<1300){int w=widths[idx%widths.Length],h=heights[(idx+stage*2)%heights.Length];float roof=baseline-h;
            PointF[] shape={new(x,baseline),new(x,roof+22),new(x+w*.18f,roof),new(x+w*.82f,roof+7),new(x+w,roof+29),new(x+w,baseline)};
            using Brush b=new SolidBrush(color);using Pen p=new(Color.FromArgb(28,111,151,161),1);g.FillPolygon(b,shape);g.DrawPolygon(p,shape);
            if(lights)for(int wx=12;wx<w-9;wx+=18)for(int wy=30;wy<h-12;wy+=29){if(((wx*13+wy*7+idx)%4)!=0){using Brush win=new SolidBrush(Color.FromArgb(22+(wx+wy)%35,stage==1?255:79,stage==1?111:168,stage==2?255:168));g.FillRectangle(win,x+wx,roof+wy,5,8);}}
            x+=w+7;idx++;
        }
    }

    private void DrawMainMenu(Graphics g)
    {
        DrawText(g,"NEXUS",56,44,67,Color.FromArgb(237,244,245),true);DrawText(g,"EL UMBRAL DE FUEGO",60,111,23,Color.FromArgb(82,226,237),true);
        DrawText(g,"CENTRO DE MANDO  //  SECTOR COSTERO 07",842,54,15,Color.FromArgb(255,150,77),true);
        // Main cinematic scene: robots forward, kaiju behind.
        DrawKaiju(g,1014,487,1.08f,0,DateTime.Now.TimeOfDay.TotalSeconds);
        DrawKaiju(g,1171,515,.68f,1,DateTime.Now.TimeOfDay.TotalSeconds+.6);
        DrawRobot(g,740,507,.77f,1,DateTime.Now.TimeOfDay.TotalSeconds,true);
        DrawRobot(g,891,529,.56f,2,DateTime.Now.TimeOfDay.TotalSeconds+.4,true);
        DrawRobot(g,603,532,.52f,0,DateTime.Now.TimeOfDay.TotalSeconds+.8,true);
        Panel(g,new RectangleF(38,174,374,492));
        DrawText(g,"ALERTA NEXUS",59,195,14,Color.FromArgb(255,136,74),true);DrawText(g,"Tres portales se han abierto.",59,221,17,Color.FromArgb(201,217,224));
        string[] names={"NUEVA CAMPAÑA","PARTIDAS GUARDADAS","HANGAR / ELEGIR ROBOT","BESTIARIO KAIJU","MAPA DE OPERACIONES","CONTROLES","AJUSTES / MÚSICA","CRÉDITOS"};
        menuButtons=new RectangleF[names.Length];
        for(int i=0;i<names.Length;i++){RectangleF r=new(58,262+i*48,334,40);menuButtons[i]=r;Button(g,r,names[i],i==hoveredMenu||i==0,true);}
        DrawText(g,game.PersistenceStatus,842,82,12,game.PersistenceStatus.Contains("Error",StringComparison.OrdinalIgnoreCase)||game.PersistenceStatus.Contains("no disponible",StringComparison.OrdinalIgnoreCase)?Color.FromArgb(255,148,98):Color.FromArgb(105,212,222),true);
        DrawCallout(g,440,586,"OBJETIVO ACTUAL",game.Stage<3?game.Objectives[game.Stage]:"DEFENDER EL BASTIÓN");
        DrawText(g,"WASD / FLECHAS: MOVER     ESPACIO: SALTAR     J: ATACAR",446,651,13,Color.FromArgb(113,190,203),true);
        DrawText(g,"© NEXUS  //  PROTOTIPO 2D C#",56,691,12,Color.FromArgb(97,139,155));
    }

    private void DrawCallout(Graphics g,float x,float y,string a,string b)
    {Panel(g,new RectangleF(x,y,738,64),Color.FromArgb(204,8,18,28));DrawText(g,a,x+18,y+9,12,Color.FromArgb(88,223,233),true);DrawText(g,b,x+18,y+30,16,Color.FromArgb(224,235,237),true);}

    private void DrawRobotSelect(Graphics g)
    {
        Center(g,"ELIGE TU MÁQUINA DE COMBATE",640,39,30,Color.FromArgb(235,242,243),true);
        Center(g,"Tres siluetas, armaduras y estilos de juego distintos",640,81,16,Color.FromArgb(163,192,202));
        robotCards=new RectangleF[3];
        for(int i=0;i<3;i++)
        {
            float x=70+i*390;RectangleF r=new(x,142,350,447);robotCards[i]=r;bool sel=game.RobotIndex==i,hover=i==hoveredRobot;
            Panel(g,r,sel?Color.FromArgb(230,9,28,40):hover?Color.FromArgb(225,13,35,48):Color.FromArgb(215,6,16,27));
            using Pen border=new(sel?Color.FromArgb(100,233,239):hover?Color.FromArgb(78,207,225):Color.FromArgb(90,120,140),sel?4:hover?2.5f:1.2f);g.DrawRounded(r,10,border);
            DrawRobot(g,x+175,374,.75f,i,DateTime.Now.TimeOfDay.TotalSeconds,true);
            DrawText(g,game.Robots[i].Name,x+25,414,25,game.Robots[i].Accent,true);DrawText(g,game.Robots[i].Role,x+25,449,16,Color.FromArgb(221,230,232));
            DrawText(g,"ARMA  " + game.Robots[i].Weapon,x+25,484,14,Color.FromArgb(163,191,203));DrawText(g,"TÉCNICA  " + game.Robots[i].Skill,x+25,511,14,Color.FromArgb(163,191,203));
            DrawText(g,$"VIDA {game.Robots[i].MaxHealth}     DAÑO {game.Robots[i].Damage}     VELOCIDAD {game.Robots[i].Speed:0.0}",x+25,548,12,Color.FromArgb(126,211,220),true);
        }
        Button(g,new RectangleF(405,615,225,54),"VOLVER",false);Button(g,new RectangleF(650,615,225,54),"INICIAR CAMPAÑA",true);
        DrawText(g,"Haz clic sobre un robot y confirma con ENTER.",434,684,13,Color.FromArgb(146,178,189));
    }

    private void DrawSettings(Graphics g)
    {
        Panel(g,new RectangleF(230,80,820,560));Center(g,"AJUSTES DE NEXUS",640,111,31,Color.FromArgb(231,241,243),true);
        DrawText(g,"MÚSICA DE COMBATE — el jugador podrá elegir una pista",282,171,18,Color.FromArgb(91,223,234),true);
        string[] tracks={"GUERRA DEL PACÍFICO  •  CC0","THE FINAL BATTLE  •  CC0","ORCHESTRAL BATTLE MUSIC  •  CC BY 3.0"};
        musicCards=new RectangleF[3];for(int i=0;i<3;i++){RectangleF r=new(282,216+i*78,716,60);musicCards[i]=r;Button(g,r,tracks[i],game.MusicIndex==i||i==hoveredMusic,true);}
        DrawText(g,"Las pistas de combate se reproducirán en bucle durante la partida.",282,474,14,Color.FromArgb(172,196,203));
        Button(g,new RectangleF(282,519,230,50),game.Muted?"ACTIVAR MÚSICA":"SILENCIAR MÚSICA",false);
        Button(g,new RectangleF(770,579,228,48),"VOLVER",true);
        DrawText(g,"ESC: volver  •  Clic en una pista para seleccionarla",282,590,13,Color.FromArgb(122,167,179));
    }

    private void DrawOperationMap(Graphics g)
    {
        Center(g,"MAPA DE OPERACIONES",640,55,31,Color.FromArgb(235,242,243),true);
        Center(g,"Selecciona una zona y revisa la amenaza antes de desplegar",640,94,15,Color.FromArgb(163,192,202));
        for(int i=0;i<3;i++)
        {
            float x=70+i*390;RectangleF card=new(x,145,350,423);bool selected=game.SelectedStage==i;
            Panel(g,card,selected?Color.FromArgb(233,9,31,43):Color.FromArgb(220,6,16,27));
            using Pen outline=new(selected?Color.FromArgb(100,233,239):Color.FromArgb(90,120,140),selected?4:1.2f);g.DrawRounded(card,10,outline);
            DrawKaiju(g,x+176,348,.48f,i,DateTime.Now.TimeOfDay.TotalSeconds);
            DrawText(g,$"OPERACIÓN {i+1}",x+24,370,13,Color.FromArgb(110,203,214),true);
            DrawText(g,game.StageNames[i],x+24,396,20,game.Accents[i],true);
            DrawText(g,$"OBJETIVO  {game.Objectives[i]}",x+24,430,13,Color.FromArgb(208,220,224));
            DrawText(g,$"AMENAZA  {game.BossNames[i]}",x+24,472,14,Color.FromArgb(255,163,97),true);
            DrawText(g,new[]{"Muelles inundados y grúas de carga.","Avenidas urbanas entre incendios.","Acantilados dentro de la brecha."}[i],x+24,506,12,Color.FromArgb(157,184,194));
            if(selected)DrawText(g,"SELECCIONADA",x+24,538,12,Color.FromArgb(89,230,237),true);
        }
        Button(g,new RectangleF(398,606,220,52),"VOLVER",false);
        Button(g,new RectangleF(642,606,250,52),"INICIAR OPERACIÓN",true);
    }

    private void DrawInfo(Graphics g,bool bestiary)
    {
        Panel(g,new RectangleF(155,69,970,581));Center(g,bestiary?"BESTIARIO DE LA BRECHA":"CONTROLES DE COMBATE",640,99,30,Color.FromArgb(233,241,242),true);
        if(bestiary)
        {
            for(int i=0;i<3;i++){float x=242+i*270;DrawKaiju(g,x+80,333,.55f,i,DateTime.Now.TimeOfDay.TotalSeconds);DrawText(g,game.BossNames[i],x,420,20,game.Accents[i],true);DrawText(g,new[]{"Acecha los muelles inundados.","Rompe defensas con carga térmica.","Ataca desde la oscuridad."}[i],x-22,452,13,Color.FromArgb(181,205,211));}
        }
        else
        {
            string[] lines={"A / D o FLECHAS   — caminar y explorar","ESPACIO / W       — saltar y alcanzar plataformas","J / X             — ataque principal con arma","K / C             — técnica especial (consume energía)","L / MAYÚS          — mantener escudo (reduce daño)","E / F              — recargar energía mientras avanzas","ESC                — pausa / volver al menú","Las anclas se activan al tocarlas; recoge reparaciones y energía.","Al derrotar a la bestia, cruza el portal para seguir."};
            for(int i=0;i<lines.Length;i++)DrawText(g,lines[i],276,178+i*42,i>=7?14:17,i>=7?Color.FromArgb(255,161,83):Color.FromArgb(204,222,227),i>=7);
        }
        Button(g,new RectangleF(526,584,228,48),"VOLVER",true);
    }
    private void DrawCredits(Graphics g){Panel(g,new RectangleF(260,120,760,470));Center(g,"CRÉDITOS",640,159,31,Color.White,true);Center(g,"NEXUS: EL UMBRAL DE FUEGO",640,230,22,Color.FromArgb(83,223,234),true);Center(g,"Juego 2D desarrollado en C# / Windows Forms",640,285,17,Color.FromArgb(205,221,226));Center(g,"Música de combate: créditos y licencias en ATTRIBUTION.md",640,329,15,Color.FromArgb(168,194,204));Button(g,new RectangleF(405,492,210,52),"VOLVER",false);Button(g,new RectangleF(640,492,235,52),"SALIR DEL JUEGO",true);}

    private void DrawGameplay(Graphics g)
    {
        DrawBackdrop(g,game.Stage);
        GraphicsState old=g.Save();g.TranslateTransform(-game.CameraX,0);
        DrawArena(g);
        DrawPickups(g);
        DrawPortal(g,game.WorldWidth-130,481,game.BossDefeated);
        foreach(BossProjectile shot in game.BossProjectiles)DrawBossFireball(g,shot.X,shot.Y,game.AnimationTime);
        if(!game.BossDefeated)DrawKaiju(g,game.BossX+(game.BossAttackEffect>0?game.BossFacing*17:0),game.BossY+95,1.02f,game.Stage,game.AnimationTime,game.BossFacing);
        DrawRobot(g,game.PlayerX,game.PlayerY+59,.64f,game.RobotIndex,game.AnimationTime,game.AttackEffect>0,game.PlayerFacing);
        if(game.AttackEffect>0)DrawAttackArc(g,game.PlayerX+game.PlayerFacing*72,game.PlayerY+1,game.AttackEffect/12f,game.Hero.Accent,game.PlayerFacing);
        if(game.BossClawActive&&game.BossAttackEffect>0)DrawBossSwipe(g,game.BossX,game.BossY,game.PlayerX,game.PlayerY,game.BossAttackEffect);
        g.Restore(old);
        DrawHUD(g);
    }

    private void DrawArena(Graphics g)
    {
        int stage=game.Stage;Color accent=game.Accents[stage];
        // Map-specific atmosphere and an expansive multi-level route.
        if(stage==0)
        {
            DrawCity(g,0,game.CameraX,516,.50f,Color.FromArgb(10,35,47),true);
            using Brush sea=new SolidBrush(Color.FromArgb(48,16,85,106));g.FillRectangle(sea,0,535,game.WorldWidth,185);
            for(int i=0;i<11;i++){float y=548+i*16;using Pen wave=new(Color.FromArgb(42,100,217,223),1);g.DrawLine(wave,0,y,game.WorldWidth,y+3);}
            // cranes and hanging cable structures make the dock explorable.
            for(int x=430;x<game.WorldWidth;x+=980){using Pen crane=new(Color.FromArgb(93,66,93,100),6);g.DrawLine(crane,x,180,x,513);g.DrawLine(crane,x,198,x+218,210);g.DrawLine(crane,x+218,210,x+218,342);}
        }
        else if(stage==1)
        {
            DrawCity(g,1,game.CameraX,525,.5f,Color.FromArgb(22,27,34),true);
            using Brush glow=new SolidBrush(Color.FromArgb(28,255,92,37));g.FillEllipse(glow,game.CameraX+710,120,420,310);
            for(int x=200;x<game.WorldWidth;x+=340){using Pen fire=new(Color.FromArgb(100,255,112,42),random.Next(10,36));g.DrawLine(fire,x,576,x+random.Next(-30,40),random.Next(462,556));}
            for(int i=0;i<50;i++){float x=(i*137+(float)(game.AnimationTime*45))%game.WorldWidth;float y=170+(i*67)%370;using Brush ember=new SolidBrush(Color.FromArgb(80,255,110,45));g.FillEllipse(ember,x,y,3+i%3,3+i%3);}
        }
        else
        {
            DrawCity(g,2,game.CameraX,516,.49f,Color.FromArgb(8,35,56),false);
            for(int i=0;i<12;i++){float x=(i*340+115-game.CameraX*.28f)%game.WorldWidth;using Pen rib=new(Color.FromArgb(53,91,151,179),7);g.DrawArc(rib,x,160,110,450,195,153);}
            using Brush aura=new SolidBrush(Color.FromArgb(30,36,117,255));g.FillEllipse(aura,game.CameraX+800,100,440,360);
        }
        foreach(RectangleF p in game.Platforms)
        {
            RectangleF r=new(p.X,p.Y,p.Width,p.Height);
            using Brush shadow=new SolidBrush(Color.FromArgb(105,0,0,0));g.FillRectangle(shadow,r.X+9,r.Y+12,r.Width,r.Height);
            using(var body=new LinearGradientBrush(r,Color.FromArgb(64,78,82),Color.FromArgb(18,30,39),90))g.FillRectangle(body,r);
            using Pen edge=new(Color.FromArgb(160,162,168,150),3);g.DrawLine(edge,r.X,r.Y,r.Right,r.Y);
            using Pen trim=new(Color.FromArgb(150,accent),2);g.DrawLine(trim,r.X+5,r.Y+11,r.Right-6,r.Y+11);
            for(float x=r.X+22;x<r.Right-10;x+=50){using Pen seam=new(Color.FromArgb(55,154,180,186),1);g.DrawLine(seam,x,r.Y+25,x,r.Y+Math.Min(r.Height-7,74));}
            for(float x=r.X+15;x<r.Right-9;x+=68){using Brush bolt=new SolidBrush(Color.FromArgb(205,180,184,170));g.FillEllipse(bolt,x,r.Y+4,3,3);}
            if(stage==1)for(float x=r.X+26;x<r.Right-16;x+=90){using Brush hazard=new SolidBrush(Color.FromArgb(215,239,150,54));g.FillPolygon(hazard,new[]{new PointF(x,r.Y+28),new PointF(x+27,r.Y+28),new PointF(x+37,r.Y+38),new PointF(x+10,r.Y+38)});}
        }
        // Long bottom terrain and decorative wreckage.
        using Brush abyss=new SolidBrush(Color.FromArgb(235,13,20,28));g.FillRectangle(abyss,0,700,game.WorldWidth,40);
        for(int x=340;x<game.WorldWidth;x+=640)
        {
            using Brush wreck=new SolidBrush(Color.FromArgb(218,37,49,55));g.FillPolygon(wreck,new[]{new PointF(x,565),new PointF(x+75,541),new PointF(x+158,568),new PointF(x+137,603),new PointF(x+21,602)});
            using Pen rust=new(Color.FromArgb(132,179,103,65),3);g.DrawLine(rust,x+27,566,x+112,576);
        }
    }

    private void DrawPickups(Graphics g)
    {
        foreach(Pickup p in game.Pickups.Where(p=>!p.Collected))
        {
            float pulse=(float)(Math.Sin(game.AnimationTime*4+p.X)*4);Color c=p.Kind==PickupKind.Anchor?Color.FromArgb(58,228,239):Color.FromArgb(105,240,167);
            using Pen ring=new(Color.FromArgb(175,c),2);g.DrawEllipse(ring,p.X-16-pulse/2,p.Y-16-pulse/2,32+pulse,32+pulse);
            using Brush core=new SolidBrush(Color.FromArgb(210,c));g.FillEllipse(core,p.X-6,p.Y-6,12,12);
        }
    }
    private void DrawPortal(Graphics g,float x,float y,bool active)
    {
        Color c=active?Color.FromArgb(62,241,250):Color.FromArgb(92,126,139);
        if(active){using Brush glow=new SolidBrush(Color.FromArgb(28,c));g.FillEllipse(glow,x-78,y-117,156,234);}
        using Pen outer=new(Color.FromArgb(active?190:80,c),15);g.DrawEllipse(outer,x-58,y-91,116,182);
        using Pen inner=new(Color.FromArgb(active?242:95,Color.FromArgb(147,224,229)),4);g.DrawEllipse(inner,x-43,y-76,86,152);
        if(active){using Brush center=new SolidBrush(Color.FromArgb(105,22,180,202));g.FillEllipse(center,x-34,y-66,68,132);using Pen spark=new(Color.FromArgb(230,235,255,249),3);g.DrawLine(spark,x,y-61,x,y+63);}
        Center(g,active?"PORTAL ACTIVO":"PORTAL SELLADO",x,y+100,11,active?c:Color.FromArgb(174,188,190),true);
    }

    private void DrawRobot(Graphics g,float x,float feet,float s,int type,double t,bool striking,int facing=1)
    {
        GraphicsState state=g.Save();g.TranslateTransform(x,feet);g.ScaleTransform(s*facing,s);float bob=(float)Math.Sin(t*5)*2.5f;g.TranslateTransform(0,bob);
        Color accent=game.Robots[type].Accent;bool running=game.Screen==ScreenMode.Playing&&game.Down.Count>0;
        float swing=running?(float)Math.Sin(t*11)*13:0;
        // shadow
        using(Brush sh=new SolidBrush(Color.FromArgb(77,0,0,0)))g.FillEllipse(sh,-61,1,122,15);
        // legs articulated
        using(Pen leg=RoundPen(Color.FromArgb(27,39,49),22))
        {g.DrawLine(leg,-18,-72,-31+swing,-38);g.DrawLine(leg,-31+swing,-38,-46+swing*.6f,-8);g.DrawLine(leg,18,-72,31-swing,-40);g.DrawLine(leg,31-swing,-40,44-swing*.5f,-7);}
        using(Pen armor=new(Color.FromArgb(116,132,133),4)){g.DrawLine(armor,-18,-72,-31+swing,-38);g.DrawLine(armor,-31+swing,-38,-46+swing*.6f,-8);g.DrawLine(armor,18,-72,31-swing,-40);g.DrawLine(armor,31-swing,-40,44-swing*.5f,-7);}
        using(Brush boot=new SolidBrush(Color.FromArgb(118,130,126))) {g.FillPolygon(boot,new[]{new PointF(-58,-8),new PointF(-32,-13),new PointF(-25,-1),new PointF(-65,2)});g.FillPolygon(boot,new[]{new PointF(32,-12),new PointF(57,-7),new PointF(66,2),new PointF(28,2)});}
        // backpack and torso silhouette
        using(Brush pack=new SolidBrush(Color.FromArgb(45,61,71))){g.FillRounded(new RectangleF(-55,-177,27,72),6,pack,null);g.FillRounded(new RectangleF(31,-177,27,72),6,pack,null);}
        using(Brush torso=new LinearGradientBrush(new Rectangle(-37,-180,74,112),Color.FromArgb(130,146,144),Color.FromArgb(42,58,69),35))g.FillPolygon(torso,new[]{new PointF(-38,-174),new PointF(-27,-190),new PointF(28,-190),new PointF(40,-174),new PointF(31,-80),new PointF(18,-65),new PointF(-22,-68),new PointF(-36,-89)});
        using(Pen trim=new(Color.FromArgb(160,203,207,190),2)){g.DrawLine(trim,-27,-181,-18,-98);g.DrawLine(trim,29,-174,23,-105);g.DrawLine(trim,-27,-104,28,-104);}
        // chest plates with differing silhouette per machine
        if(type==0){using(Brush plate=new SolidBrush(Color.FromArgb(74,99,111)))g.FillPolygon(plate,new[]{new PointF(-47,-173),new PointF(-70,-166),new PointF(-68,-135),new PointF(-44,-129),new PointF(-34,-154)});}
        if(type==1){using(Brush plate=new SolidBrush(Color.FromArgb(118,133,131)))g.FillPolygon(plate,new[]{new PointF(-45,-174),new PointF(-69,-151),new PointF(-55,-125),new PointF(-33,-144)});}
        if(type==2){using(Pen wing=RoundPen(Color.FromArgb(147,132,187),6))g.DrawLine(wing,-35,-166,-70,-195);}
        using(Brush reactor=new SolidBrush(Color.FromArgb(255,96,39)))g.FillEllipse(reactor,-13,-151,26,32);
        using(Pen core=new(Color.FromArgb(255,230,145),3))g.DrawEllipse(core,-9,-147,18,23);
        using(Brush core2=new SolidBrush(Color.FromArgb(255,205,121)))g.FillEllipse(core2,-5,-142,10,13);
        // arms with shoulder shells and elbow actuators
        using(Pen arm=RoundPen(Color.FromArgb(36,51,63),18)){g.DrawLine(arm,-39,-165,-57,-126);g.DrawLine(arm,-57,-126,-54,-88);g.DrawLine(arm,39,-165,57,-132);g.DrawLine(arm,57,-132,striking?104:70,striking?-111:-89);}
        using(Pen armor=RoundPen(Color.FromArgb(128,142,139),3)){g.DrawLine(armor,-39,-165,-57,-126);g.DrawLine(armor,-57,-126,-54,-88);g.DrawLine(armor,39,-165,57,-132);g.DrawLine(armor,57,-132,striking?104:70,striking?-111:-89);}
        using(Brush shoulder=new SolidBrush(Color.FromArgb(83,104,113))){g.FillPolygon(shoulder,new[]{new PointF(-55,-179),new PointF(-75,-166),new PointF(-76,-139),new PointF(-50,-132),new PointF(-38,-160)});g.FillPolygon(shoulder,new[]{new PointF(55,-179),new PointF(76,-163),new PointF(74,-137),new PointF(49,-131),new PointF(38,-160)});}
        using(Pen glow=new(accent,3)){g.DrawLine(glow,-69,-163,-52,-158);g.DrawLine(glow,52,-158,68,-161);}
        // helmet
        using(Brush head=new LinearGradientBrush(new Rectangle(-24,-228,48,47),Color.FromArgb(186,192,174),Color.FromArgb(61,77,87),25))g.FillPolygon(head,new[]{new PointF(-23,-212),new PointF(-16,-235),new PointF(15,-235),new PointF(24,-211),new PointF(17,-187),new PointF(-19,-188)});
        using(Brush visor=new SolidBrush(accent))g.FillRectangle(visor,-17,-218,35,7);
        using(Pen visorshine=new(Color.FromArgb(222,255,255,255),1.5f))g.DrawLine(visorshine,-15,-217,14,-217);
        // weapon: distinct, substantial silhouette with energized edge
        if(type==1)
        {
            PointF a=striking?new PointF(99,-112):new PointF(69,-90),b=striking?new PointF(190,-238):new PointF(155,-185);
            using(Pen blade=RoundPen(Color.FromArgb(255,112,44,125),8))g.DrawLine(blade,a,b);
            using(Pen edge=new(Color.FromArgb(255,249,210,165),2.2f))g.DrawLine(edge,a,b);
            PointF[] tip={new(b.X-9,b.Y+16),new(b.X+11,b.Y-15),new(b.X+7,b.Y+21)};using(Brush tipb=new SolidBrush(Color.FromArgb(255,206,112)))g.FillPolygon(tipb,tip);
        }
        else if(type==0)
        {
            using(Pen hammer=new Pen(Color.FromArgb(154,170,164),13){StartCap=LineCap.Square,EndCap=LineCap.Square})g.DrawLine(hammer,new PointF(73,-88),new PointF(115,-125));
            using(Brush head=new SolidBrush(Color.FromArgb(78,99,110)))g.FillRounded(new RectangleF(103,-152,51,39),7,head,null);
            using(Pen edge=new(accent,3))g.DrawLine(edge,107,-149,149,-149);
        }
        else
        {
            using(Pen lance=RoundPen(Color.FromArgb(171,178,191),5))g.DrawLine(lance,73,-91,150,-205);
            using(Pen beam=new(accent,2))g.DrawLine(beam,73,-91,150,-205);
        }
        if(striking)
        {using(Pen arc=new(Color.FromArgb(118,255,171,86),10))g.DrawArc(arc,41,-246,205,163,25,108);using(Pen arc2=new(Color.FromArgb(223,255,235,176),2))g.DrawArc(arc2,50,-238,188,151,28,102);}
        g.Restore(state);
    }

    private void DrawKaiju(Graphics g,float x,float feet,float s,int kind,double t,int facing=1)
    {
        GraphicsState state=g.Save();g.TranslateTransform(x,feet+(float)Math.Sin(t*2.4)*5);g.ScaleTransform(s*facing,s);
        Color hide=kind switch{0=>Color.FromArgb(33,49,61),1=>Color.FromArgb(55,34,32),_=>Color.FromArgb(31,32,55)};
        Color ridge=kind switch{0=>Color.FromArgb(85,106,111),1=>Color.FromArgb(151,75,45),_=>Color.FromArgb(87,78,137)};
        Color glow=kind switch{0=>Color.FromArgb(45,226,247),1=>Color.FromArgb(255,108,46),_=>Color.FromArgb(164,124,255)};
        // long segmented tail
        using(Pen tail=RoundPen(hide,26))g.DrawBezier(tail,-42,-82,-120,-126,-167,-56,-226,-83);
        using(Pen ridges=new(ridge,3))for(int i=0;i<6;i++)g.DrawLine(ridges,-216+i*27,-80+(i%2)*9,-208+i*27,-60+(i%2)*9);
        // legs with joints and talons
        using(Pen limbs=RoundPen(hide,38)){g.DrawLine(limbs,-44,-58,-68,-19);g.DrawLine(limbs,-68,-19,-100,-4);g.DrawLine(limbs,46,-65,71,-24);g.DrawLine(limbs,71,-24,98,-5);}
        using(Pen claws=RoundPen(Color.FromArgb(173,174,162),4)){for(int i=0;i<3;i++){g.DrawLine(claws,-112+i*12,-4,-119+i*12,8);g.DrawLine(claws,86+i*12,-5,91+i*12,8);}}
        // armored body, layered organic plates
        using(Brush body=new LinearGradientBrush(new Rectangle(-126,-226,263,188),hide,ridge,35))g.FillPolygon(body,new[]{new PointF(-126,-154),new PointF(-96,-201),new PointF(-49,-224),new PointF(24,-220),new PointF(95,-194),new PointF(133,-151),new PointF(105,-89),new PointF(46,-57),new PointF(-62,-64),new PointF(-119,-99)});
        using(Pen rib=new(Color.FromArgb(135,152,151),4))for(int i=0;i<6;i++)g.DrawArc(rib,-95+i*9,-200+i*19,184-i*7,97,10,157);
        // dorsal horns and skull crown
        PointF[][] spikes={new[]{new PointF(-92,-189),new PointF(-124,-258),new PointF(-58,-207)},new[]{new PointF(-49,-215),new PointF(-61,-296),new PointF(-17,-222)},new[]{new PointF(-10,-221),new PointF(14,-318),new PointF(29,-216)},new[]{new PointF(28,-216),new PointF(92,-290),new PointF(64,-196)},new[]{new PointF(67,-202),new PointF(143,-256),new PointF(96,-177)}};
        using(Brush sp=new SolidBrush(ridge))foreach(PointF[] tri in spikes)g.FillPolygon(sp,tri);
        // head thrust forward, eye and jaws
        using(Brush skull=new LinearGradientBrush(new Rectangle(71,-226,118,106),ridge,hide,10))g.FillPolygon(skull,new[]{new PointF(73,-206),new PointF(112,-244),new PointF(166,-223),new PointF(193,-189),new PointF(172,-159),new PointF(111,-167)});
        using(Brush eye=new SolidBrush(glow))g.FillEllipse(eye,142,-213,20,15);using(Pen eyeWhite=new(Color.FromArgb(235,255,255,245),2))g.DrawLine(eyeWhite,147,-208,158,-208);
        using(Brush jaw=new SolidBrush(Color.FromArgb(12,17,22)))g.FillPolygon(jaw,new[]{new PointF(150,-166),new PointF(199,-159),new PointF(177,-146),new PointF(145,-152)});
        using(Brush tooth=new SolidBrush(Color.FromArgb(210,208,185)))for(int i=0;i<5;i++)g.FillPolygon(tooth,new[]{new PointF(154+i*7,-161),new PointF(160+i*7,-160),new PointF(158+i*7,-151)});
        // bioluminescent veins across armor
        using(Pen vein=RoundPen(glow,5)){g.DrawLines(vein,new[]{new PointF(-73,-181),new PointF(-39,-157),new PointF(-17,-121),new PointF(19,-107)});g.DrawLines(vein,new[]{new PointF(18,-213),new PointF(30,-179),new PointF(19,-150),new PointF(44,-126)});g.DrawLine(vein,91,-196,108,-178);}
        using(Pen shine=new(Color.FromArgb(78,255,255,255),2)){g.DrawArc(shine,-80,-203,140,114,202,121);g.DrawLine(shine,110,-230,156,-213);}
        g.Restore(state);
    }

    private static void DrawBossFireball(Graphics g,float x,float y,double t)
    {
        float pulse=1+(float)Math.Sin(t*14)*.12f;
        using(Brush aura=new SolidBrush(Color.FromArgb(55,255,82,31)))g.FillEllipse(aura,x-25*pulse,y-25*pulse,50*pulse,50*pulse);
        using(Brush flame=new LinearGradientBrush(new RectangleF(x-13,y-13,26,26),Color.FromArgb(255,255,242,161),Color.FromArgb(255,235,45,17),35))g.FillEllipse(flame,x-13,y-13,26,26);
        using(Brush core=new SolidBrush(Color.FromArgb(255,255,252,211)))g.FillEllipse(core,x-5,y-5,10,10);
    }

    private static void DrawAttackArc(Graphics g,float x,float y,float strength,Color c,int facing)
    {GraphicsState state=g.Save();if(facing<0){g.TranslateTransform(x*2,0);g.ScaleTransform(-1,1);}int alpha=(int)Math.Clamp(140+100*strength,0,255);using Pen p=new(Color.FromArgb(alpha,255,173,61),9);g.DrawArc(p,x-12,y-75,148,134,205,116);using Pen p2=new(Color.FromArgb(220,255,241,186),2);g.DrawArc(p2,x-5,y-68,133,120,208,109);g.Restore(state);}

    private static void DrawBossSwipe(Graphics g,float bossX,float bossY,float playerX,float playerY,float strength)
    {
        float pulse=Math.Clamp(strength/20f,0,1),mid=(bossX+playerX)*.5f;
        using(Pen swipe=RoundPen(Color.FromArgb((int)(225*pulse),255,91,48),16*pulse))g.DrawBezier(swipe,bossX-65,bossY-35,mid+15,playerY-145,mid-40,playerY-25,playerX+35,playerY+4);
        using(Pen core=RoundPen(Color.FromArgb((int)(245*pulse),255,224,151),4*pulse))g.DrawBezier(core,bossX-67,bossY-35,mid+13,playerY-145,mid-42,playerY-25,playerX+35,playerY+4);
        using(Brush impact=new SolidBrush(Color.FromArgb((int)(65*pulse),255,75,38)))g.FillEllipse(impact,playerX-40,playerY-36,80,70);
    }

    private void DrawHUD(Graphics g)
    {
        GameWorld w=game;Color c=w.Hero.Accent;
        Panel(g,new RectangleF(24,18,365,96),Color.FromArgb(235,4,12,21));DrawText(g,"NEXUS // "+w.Hero.Name,43,31,18,Color.FromArgb(232,241,242),true);DrawText(g,"INTEGRIDAD",43,58,11,Color.FromArgb(169,193,201),true);DrawBar(g,43,76,220,14,w.PlayerHealth,w.Hero.MaxHealth,Color.FromArgb(44,219,210));DrawText(g,$"{Math.Max(0,w.PlayerHealth):0}",272,74,13,Color.White,true);DrawText(g,"ENERGÍA",304,57,10,Color.FromArgb(169,193,201),true);DrawBar(g,304,76,69,14,w.Energy,100,c);
        Panel(g,new RectangleF(888,18,368,96),Color.FromArgb(235,4,12,21));Center(g,w.Boss,1072,30,17,Color.FromArgb(242,226,215),true);Center(g,w.BossDefeated?"PORTAL DESBLOQUEADO":"VIDA DE LA BESTIA",1072,56,10,Color.FromArgb(195,170,161),true);DrawBar(g,916,80,312,14,w.BossHealth,260+w.Stage*100,Color.FromArgb(246,80,48));
        Panel(g,new RectangleF(400,18,470,91),Color.FromArgb(226,4,12,21));DrawText(g,$"{w.Stage+1}/3  •  {w.StageNames[w.Stage]}",420,31,16,c,true);DrawText(g,w.Objectives[w.Stage],420,55,12,Color.FromArgb(189,210,214));DrawText(g,$"ANCLAS  {Math.Min(w.Anchors,2)}/2     COMBO  x{w.Combo}     PUNTAJE  {w.Score}",420,78,11,Color.FromArgb(119,198,207),true);
        if(!w.BossDefeated&&Math.Abs(w.PlayerX-w.BossX)<260)DrawText(g,"¡ATACA!  J   •   TÉCNICA  K   •   ESCUDO  L",390,132,12,Color.FromArgb(255,170,88),true);
        Panel(g,new RectangleF(332,647,618,55),Color.FromArgb(229,4,11,20));
        string[] keys={"A/D  MOVER","ESPACIO  SALTAR","J  ARMA","K  TÉCNICA","L  ESCUDO","E  RECARGA"};
        for(int i=0;i<keys.Length;i++)DrawText(g,keys[i],351+i*99,666,10,i==2?c:Color.FromArgb(189,207,211),true);
        // slim world progress indicator
        using(Brush back=new SolidBrush(Color.FromArgb(94,3,11,18)))g.FillRounded(new RectangleF(387,628,507,8),4,back,null);
        using(Brush fill=new SolidBrush(c))g.FillRounded(new RectangleF(387,628,507*Math.Clamp(w.PlayerX/w.WorldWidth,0,1),8),4,fill,null);
        if(!w.BossDefeated&&Math.Abs(w.PlayerX-w.BossX)<360)
        {Panel(g,new RectangleF(493,152,294,40),Color.FromArgb(224,44,15,17));Center(g,Math.Abs(w.PlayerX-w.BossX)<182?"¡CUIDADO: GARRA CARGADA!":"¡CUIDADO: BOLA DE FUEGO!",640,164,12,Color.FromArgb(255,190,164),true);}
    }
    private static void DrawBar(Graphics g,float x,float y,float width,float height,float value,float max,Color color)
    {using Brush b=new SolidBrush(Color.FromArgb(100,31,43,51));g.FillRounded(new RectangleF(x,y,width,height),height/2,b,null);float p=Math.Clamp(value/Math.Max(1,max),0,1);using Brush f=new SolidBrush(color);g.FillRounded(new RectangleF(x,y,width*p,height),height/2,f,null);}

    private void DrawPause(Graphics g)
    {using Brush shade=new SolidBrush(Color.FromArgb(183,0,5,11));g.FillRectangle(shade,0,0,1280,720);Panel(g,new RectangleF(425,180,430,360));Center(g,"PAUSA TÁCTICA",640,215,32,Color.White,true);Button(g,new RectangleF(487,279,306,48),"CONTINUAR",true);Button(g,new RectangleF(487,344,306,48),"AJUSTES / MÚSICA",false);Button(g,new RectangleF(487,409,306,48),"VOLVER AL MENÚ",false);DrawText(g,"ESC para continuar",565,489,13,Color.FromArgb(145,178,190));}
    private void DrawEnd(Graphics g,bool win)
    {DrawBackdrop(g,2);using Brush shade=new SolidBrush(Color.FromArgb(195,0,5,12));g.FillRectangle(shade,0,0,1280,720);Panel(g,new RectangleF(330,158,620,406));Center(g,win?"HUMANIDAD DEFENDIDA":"SEÑAL PERDIDA",640,198,34,win?Color.FromArgb(94,227,219):Color.FromArgb(255,125,79),true);Center(g,win?"Los tres portales han sido sellados.":"La bestia ha superado las defensas.",640,270,18,Color.FromArgb(221,231,232));Center(g,$"PUNTAJE FINAL  {game.Score}",640,324,19,Color.FromArgb(255,184,101),true);Button(g,new RectangleF(482,389,316,54),"VOLVER AL CENTRO DE MANDO",true);}

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);PointF point=ToGamePoint(e);float x=point.X,y=point.Y;
        if(game.Screen==ScreenMode.Playing)
        {
            if(x>1195&&y<55)game.Screen=ScreenMode.Paused;
            return;
        }
        if(game.Screen==ScreenMode.MainMenu)
        {
            for(int i=0;i<menuButtons.Length;i++)if(menuButtons[i].Contains(x,y))
            {switch(i){case 0:game.Screen=ScreenMode.RobotSelect;break;case 1:OpenSavedCampaigns();break;case 2:game.Screen=ScreenMode.RobotSelect;break;case 3:game.Screen=ScreenMode.Bestiary;break;case 4:game.SelectedStage=game.Stage;game.Screen=ScreenMode.OperationMap;break;case 5:game.Screen=ScreenMode.Controls;break;case 6:settingsReturnToPause=false;game.Screen=ScreenMode.Settings;break;case 7:game.Screen=ScreenMode.Credits;break;}break;}
        }
        else if(game.Screen==ScreenMode.RobotSelect)
        {
            for(int i=0;i<robotCards.Length;i++)if(robotCards[i].Contains(x,y)){game.RobotIndex=i;break;}
            if(new RectangleF(650,615,225,54).Contains(x,y))StartCampaign(game.RobotIndex);
            if(new RectangleF(405,615,225,54).Contains(x,y))game.Screen=ScreenMode.MainMenu;
        }
        else if(game.Screen==ScreenMode.Settings)
        {
            for(int i=0;i<musicCards.Length;i++)if(musicCards[i].Contains(x,y)){game.MusicIndex=i;SaveSettingsToSql();}
            if(new RectangleF(282,519,230,50).Contains(x,y)){game.Muted=!game.Muted;SaveSettingsToSql();}
            if(new RectangleF(770,579,228,48).Contains(x,y))game.Screen=settingsReturnToPause?ScreenMode.Paused:ScreenMode.MainMenu;
        }
        else if(game.Screen==ScreenMode.OperationMap)
        {
            for(int i=0;i<3;i++)if(new RectangleF(70+i*390,145,350,423).Contains(x,y)){game.SelectedStage=i;break;}
            if(new RectangleF(642,606,250,52).Contains(x,y))StartCampaign(game.RobotIndex,game.SelectedStage);
            if(new RectangleF(398,606,220,52).Contains(x,y))game.Screen=ScreenMode.MainMenu;
        }
        else if(game.Screen==ScreenMode.Paused)
        {
            if(new RectangleF(487,279,306,48).Contains(x,y))game.Screen=ScreenMode.Playing;
            else if(new RectangleF(487,344,306,48).Contains(x,y)){settingsReturnToPause=true;game.Screen=ScreenMode.Settings;}
            else if(new RectangleF(487,409,306,48).Contains(x,y)){SaveCampaignToSql("Salida al menú",true);game.Screen=ScreenMode.MainMenu;game.Save();}
        }
        else if(game.Screen==ScreenMode.Bestiary||game.Screen==ScreenMode.Controls)
        {if(new RectangleF(526,584,228,48).Contains(x,y))game.Screen=ScreenMode.MainMenu;}
        else if(game.Screen==ScreenMode.Credits)
        {if(new RectangleF(405,492,210,52).Contains(x,y))game.Screen=ScreenMode.MainMenu;else if(new RectangleF(640,492,235,52).Contains(x,y))Close();}
        else if(game.Screen==ScreenMode.Victory||game.Screen==ScreenMode.Defeat)game.Screen=ScreenMode.MainMenu;
        Invalidate();
    }
}

internal sealed class NexusMusic : IDisposable
{
    private WaveOut? output;
    private VorbisWaveReader? reader;
    private string? currentPath;
    private string? failedPath;
    public bool IsPlaying=>output?.PlaybackState==PlaybackState.Playing;
    public bool HasTrack=>currentPath!=null;
    public bool CanLoop=>currentPath!=null&&failedPath!=currentPath;

    public void Play(string path)
    {
        if(!File.Exists(path)){Stop();return;}
        if(currentPath==path&&IsPlaying)return;
        if(failedPath==path)return;
        Stop();
        try
        {
            reader=new VorbisWaveReader(path);
            output=new WaveOut();
            output.Init(reader);
            currentPath=path;
            output.Play();
        }
        catch
        {
            failedPath=path;
            Stop();
        }
    }

    public void Stop()
    {
        try{output?.Stop();}catch{}
        output?.Dispose();output=null;
        reader?.Dispose();reader=null;
        currentPath=null;
    }

    public void Dispose()=>Stop();
}

internal static class GraphicsExtensions
{
    public static void FillRounded(this Graphics g,RectangleF r,float radius,Brush fill,Pen? outline)
    {
        using GraphicsPath path=Rounded(r,radius);g.FillPath(fill,path);if(outline!=null)g.DrawPath(outline,path);
    }
    public static void DrawRounded(this Graphics g,RectangleF r,float radius,Pen outline)
    {using GraphicsPath path=Rounded(r,radius);g.DrawPath(outline,path);}
    private static GraphicsPath Rounded(RectangleF r,float radius)
    {
        float d=radius*2;GraphicsPath p=new();p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
    }
}

