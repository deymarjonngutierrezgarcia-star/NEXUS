# Engineering Review — NEXUS: El Umbral de Fuego

**Jornada:** revisión de ingeniería  
**Proyecto:** NEXUS, videojuego 2D de acción y exploración  
**Fecha de revisión:** 15 de diciembre de 2026  
**Repositorio revisado:** [`deymarjonngutierrezgarcia-star/NEXUS`](https://github.com/deymarjonngutierrezgarcia-star/NEXUS), rama `main`  
**Alcance:** esta revisión cubre únicamente NEXUS, conforme a la indicación del docente. No cubre el proyecto semestral grupal.

**Enlace directo para registrar en Moodle:** [ENGINEERING_REVIEW.md — NEXUS](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/blob/main/ENGINEERING_REVIEW.md).



## Misión 01 — Technical Assessment

Los siguientes extractos corresponden al proyecto activo `Misión 2 Nexus V2.0`, implementado con C# y Windows Forms. Las líneas enlazan al código del repositorio.

### 1. Lógica de programación: movimiento y colisiones

**Ubicación:** [`NexusGame2D.cs`, método `GameWorld.Tick` (líneas 128–143)](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/blob/main/Misi%C3%B3n%202%20Nexus%20V2.0/NexusGame2D.cs#L128-L143).

```csharp
if(Screen!=ScreenMode.Playing)return;
float step=Math.Clamp(dt*60,0,2.2f); AnimationTime+=dt; AttackTimer=Math.Max(0,AttackTimer-step);AttackEffect=Math.Max(0,AttackEffect-step);
float move=0;
if(Down.Contains(Keys.A)||Down.Contains(Keys.Left))move-=1;
if(Down.Contains(Keys.D)||Down.Contains(Keys.Right))move+=1;
PlayerX=Math.Clamp(PlayerX+move*spec.Speed*step,0,WorldWidth-80);
if((Down.Contains(Keys.Space)||Down.Contains(Keys.W)||Down.Contains(Keys.Up))&&Grounded){VY=-12.5f;Grounded=false;}
```

El ciclo de actualización procesa la entrada, el movimiento horizontal y el salto, y limita al jugador al ancho de la arena. Es la lógica central que convierte el teclado en acciones del robot. En el mismo método se recorren plataformas, objetos y proyectiles para resolver colisiones y ataques.

### 2. Arreglos y colecciones: robots, niveles y entidades del escenario

**Ubicación:** [`NexusGame2D.cs`, clase `GameWorld` (líneas 37–53)](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/blob/main/Misi%C3%B3n%202%20Nexus%20V2.0/NexusGame2D.cs#L37-L53).

```csharp
public readonly RobotSpec[] Robots =
{
    new() { Name="BASTIÓN", Role="Defensa pesada", Weapon="Martillo de asedio", Skill="Escudo cinético", Accent=Color.FromArgb(55,207,224), Speed=4.2f, MaxHealth=180, Damage=25 },
    new() { Name="FULGOR", Role="Asalto de plasma", Weapon="Glaive de plasma + cañón", Skill="Corte de reactor", Accent=Color.FromArgb(255,128,54), Speed=5.1f, MaxHealth=140, Damage=34 },
    new() { Name="VÉRTICE", Role="Intercepción veloz", Weapon="Lanzas electromagnéticas", Skill="Impulso de fase", Accent=Color.FromArgb(156,132,255), Speed=6.2f, MaxHealth=125, Damage=22 }
};
public readonly string[] StageNames = { "MUELLE DE KAIRO", "DISTRITO EN LLAMAS", "FOSA DEL UMBRAL" };
public readonly List<RectangleF> Platforms = new();
public readonly List<Pickup> Pickups = new();
public readonly HashSet<Keys> Down = new();
```

Los arreglos contienen la configuración fija de los tres robots y las tres zonas. Las listas representan elementos que se agregan o recorren durante una partida; `HashSet<Keys>` guarda las teclas presionadas. Esto facilita seleccionar personajes y procesar escenarios con varios elementos.

### 3. Programación orientada a objetos

**Ubicación:** [`NexusGame2D.cs`, `RobotSpec` y `GameWorld` (líneas 25–37 y 82–105)](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/blob/main/Misi%C3%B3n%202%20Nexus%20V2.0/NexusGame2D.cs#L25-L105).

```csharp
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
    public RobotSpec Hero => Robots[RobotIndex];
    public string Boss => BossNames[Stage];
    public bool HasCampaign => HasSave;
}
```

`RobotSpec` agrupa los datos de un robot; `GameWorld` administra el estado y las reglas de la partida. `NexusSavedCampaign` modela los datos leídos de SQL Server. Son responsabilidades separadas que permiten mantener las estadísticas del personaje, la sesión de juego y la persistencia como objetos con propósitos definidos.

### 4. Windows Forms: eventos de temporizador y teclado

**Ubicación:** [`NexusGame2D.cs`, constructor de `NexusMainForm` (líneas 222–245)](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/blob/main/Misi%C3%B3n%202%20Nexus%20V2.0/NexusGame2D.cs#L222-L245).

```csharp
internal sealed class NexusMainForm : Form
{
    private readonly GameWorld game=new();
    private readonly System.Windows.Forms.Timer timer=new(){Interval=16};

    public NexusMainForm()
    {
        timer.Tick+=(_,_)=>{DateTime now=DateTime.UtcNow;float dt=(float)(now-lastFrame).TotalSeconds;lastFrame=now;game.Tick(dt);PersistCampaignIfDue(now);UpdateMusic();Invalidate();};timer.Start();
        KeyDown+=OnGameKeyDown;KeyUp+=(_,e)=>game.Down.Remove(e.KeyCode);MouseMove+=OnGameMouseMove;
    }
}
```

El formulario recibe eventos reales de Windows Forms. El temporizador actualiza el juego y refresca el dibujo; los eventos de teclado registran y liberan controles; el movimiento del ratón actualiza la selección visual. Estos manejadores conectan la interfaz con el ciclo de juego.

### 5. Integración C# con SQL Server: perfil parametrizado

**Ubicación:** [`NexusSqlPersistence.cs`, método `GetOrCreateProfile` (líneas 61–81)](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/blob/main/Misi%C3%B3n%202%20Nexus%20V2.0/NexusSqlPersistence.cs#L61-L81).

```csharp
using var connection = new SqlConnection(_connectionString);
connection.Open();
using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
using var find = new SqlCommand("SELECT ProfileId FROM dbo.Profiles WITH (UPDLOCK, HOLDLOCK) WHERE DisplayName = @Name;", connection, transaction);
find.Parameters.Add("@Name", SqlDbType.NVarChar, 40).Value = name;
object? existing = find.ExecuteScalar();
```

ADO.NET abre la conexión y busca el perfil con un parámetro tipado dentro de una transacción. Si no existe, el método lo inserta y devuelve su identificador. Los parámetros evitan formar la consulta concatenando directamente el nombre introducido.

**Evaluación técnica:** los cinco conceptos aparecen implementados en el código activo. La integración SQL tiene rutas de creación, lectura, actualización y eliminación para campañas, pero su funcionamiento debe validarse con la instancia correcta; véase la Misión 02.

## Misión 02 — Database Assessment

### Esquema identificado

El script [`sql/02_crear_tablas.sql`](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/blob/main/sql/02_crear_tablas.sql) define siete tablas activas: `dbo.Profiles`, `dbo.Robots`, `dbo.PlayerSettings`, `dbo.Campaigns`, `dbo.CampaignState`, `dbo.StageProgress` y `dbo.CampaignEvents`. El comentario final menciona `dbo.Partidas` como tabla heredada a conservar; los scripts actuales no la crean ni el juego activo la usa.

| Tabla | Create | Read | Update | Delete | Evidencia y observación |
| --- | --- | --- | --- | --- | --- |
| `Profiles` | Sí | Sí | Pendiente | Pendiente | `GetOrCreateProfile` inserta y consulta; no hay métodos de edición o borrado de perfil. |
| `Robots` | Sí | Sí | Sí | N/A | El script usa `MERGE` para insertar/actualizar el catálogo; la aplicación lee sus datos al cargar campañas. Catálogo controlado por la aplicación. |
| `PlayerSettings` | Sí | Sí | Sí | N/A | `GetSettings` lee música/silencio; `WriteSettings` hace inserción o actualización. No hay borrado independiente. |
| `Campaigns` | Sí | Sí | Sí | Sí | `CreateCampaign`, `GetCampaigns`, `LoadCampaign`, `SaveCampaign` y `DeleteCampaign` implementan las cuatro operaciones. |
| `CampaignState` | Sí | Sí | Sí | N/A | `WriteGameState` hace upsert; las campañas guardadas leen este estado mediante `JOIN`. Borrado por cascada al eliminar campaña. |
| `StageProgress` | Sí | Pendiente | Sí | N/A | `WriteStageProgress` hace upsert; el flujo de carga actual no consulta esta tabla por separado. Borrado por cascada. |
| `CampaignEvents` | Sí | Pendiente | N/A | N/A | Se registran eventos con `WriteEvent`; no se encontró una consulta de lectura en la aplicación activa. Se conserva como bitácora y depende de la campaña. |

**Claves y relaciones observadas:** el perfil se relaciona con campañas y ajustes; una campaña se relaciona con el estado actual, el progreso de zona y la bitácora; el estado también referencia el catálogo de robots. Las claves foráneas de ajustes y datos de campaña usan borrado en cascada desde su padre.

### Verificación de guardar y continuar

- **Implementado en C#:** al iniciar una campaña, `CreateCampaign` abre una transacción y escribe campaña, estado, progreso, ajustes y evento inicial. Durante la partida `PersistCampaignIfDue` llama a `SaveCampaign` aproximadamente cada 12 segundos; también se intenta guardar con F5 y al cerrar la ventana.
- **Implementado para continuar:** `GetCampaigns` presenta campañas incompletas; `LoadCampaign` lee los datos y `RestoreCampaign` reconstruye el robot, zona, vida, energía, puntuación, coordenadas, jefe, objetos y música.
- **Resultado de aceptación registrado:** la prueba anterior reportó `Invalid object name 'dbo.Profiles'` en la instancia disponible. Por ello no se confirmó el ciclo SQL completo de crear, guardar, cerrar, continuar y comparar el estado restaurado. La interfaz puede seguir en modo local cuando SQL no está disponible.
- **Límite del respaldo local:** el archivo local conserva metadatos básicos (campaña disponible, zona, robot y música), no el estado exacto de juego; continuar en modo local reinicia la zona. No debe presentarse como recuperación completa de una partida SQL.

### Registro de pruebas y evidencias

Los resultados siguientes se transcriben del [informe QA y aceptación](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/blob/main/docs/QA_ACEPTACION.md) y de las evidencias guardadas en el repositorio. Son pruebas realmente registradas; los estados pendientes no se consideran aprobados.

| ID | Prueba realizada | Resultado observado | Estado | Evidencia |
| --- | --- | --- | --- | --- |
| BLD-01 | Compilar el proyecto en configuración Release | Compilación correcta, 0 errores; quedó una advertencia `NU1900` al consultar metadatos de vulnerabilidad de NuGet por acceso denegado. | Pasa con advertencia | [Informe QA](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/blob/main/docs/QA_ACEPTACION.md) |
| UI-01 | Iniciar la aplicación y recorrer el menú | Se abrió la aplicación y se mostraron el menú, las zonas y las opciones. | Pasa | [Informe QA](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/blob/main/docs/QA_ACEPTACION.md) |
| UI-02 | Seleccionar robot e iniciar campaña | Se observó la selección de Bastión y el inicio de una campaña. | Pasa en prueba de humo | [Captura de selección](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/blob/main/evidencias/02_seleccion_robot.png) |
| GAME-01 | Abrir la primera zona y revisar escena/HUD | Se mostró Muelle de Kairo, el personaje y el HUD de la partida. La captura demuestra esa pantalla, no todas las mecánicas de combate. | Pasa en prueba de humo | [Captura de partida](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/blob/main/evidencias/04_partida_muelle.png) |
| SQL-01 | Crear o consultar el perfil en SQL Server | La aplicación mostró `Invalid object name 'dbo.Profiles'`; la integración no quedó validada en la instancia disponible. | Bloqueada | [Captura del error SQL](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/blob/main/evidencias/03_sql_schema_pendiente.png) |
| SAVE-01 | Continuar después del fallo de SQL | La partida pudo abrirse en modo local. Este respaldo conserva metadatos básicos y no demuestra que se restaure el estado exacto de una partida. | Pasa solo en modo local | [Informe QA](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/blob/main/docs/QA_ACEPTACION.md) |
| SQL-02 | Guardar campaña, cerrar, volver a abrir y comparar el estado recuperado desde SQL | No se ejecutó: primero se debe aplicar el esquema a la instancia usada por la aplicación y confirmar la conexión. | Pendiente; no validada | [Scripts SQL](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/tree/main/sql) |
| REL-01 | Instalar y ejecutar el paquete en un Windows limpio | No se probó en un equipo limpio. | Pendiente | [Informe QA](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/blob/main/docs/QA_ACEPTACION.md) |

**Conclusión de pruebas:** la compilación, el arranque, la selección del robot y la visualización de una partida tienen evidencia registrada. La persistencia SQL de extremo a extremo y la instalación en un Windows limpio siguen pendientes; el proyecto debe presentarse con esos límites explícitos.

> Esta revisión distingue lo que está implementado en el código de lo que se comprobó en ejecución. La presencia de una operación SQL en el código no demuestra por sí sola que funcione contra una instancia configurada.

### Mejoras pendientes de base de datos

1. Aplicar los scripts numerados en la instancia configurada por `NEXUS_SQLSERVER` y confirmar allí las siete tablas, claves y datos iniciales.
2. Ejecutar y registrar una prueba real de guardado y recuperación de una misma campaña tras cerrar y volver a abrir la aplicación.
3. Leer `StageProgress` durante la recuperación o documentar su uso previsto; actualmente se escribe, pero el flujo de carga usa `CampaignState`.
4. Crear una vista/pantalla de historial para consultar `CampaignEvents` o definir una política de retención si no se usará.
5. Decidir e implementar una política de edición y eliminación de perfiles; mantener eliminación de campaña sujeta a confirmación, como hoy.
6. Para despliegue remoto, reemplazar la confianza de certificado no validada por un certificado TLS comprobable y restringir el acceso a la red interna.

## Misión 03 — Infrastructure Request

**Solicitud preliminar para revisión del docente.** NEXUS es un cliente de escritorio Windows Forms. El ejecutable del juego se instala en cada PC cliente; el servidor alojaría únicamente SQL Server y la base `NexusDB`. No se solicita publicar la aplicación ni SQL Server directamente a Internet.

| Elemento solicitado | Propuesta inicial |
| --- | --- |
| Componentes en servidor | Instancia SQL Server y base `NexusDB`; tareas de respaldo y monitoreo. Los assets y el ejecutable del juego permanecen en los equipos cliente. |
| Sistema operativo | Windows Server 2025 Standard en una VM Proxmox, con actualizaciones de seguridad y acceso administrativo restringido. SQL Server 2022 Express es compatible con Windows Server 2025 según la matriz de Microsoft. |
| Software | SQL Server 2022 Express para un piloto académico pequeño; SSMS solo en la estación administrativa. Instalar el runtime/driver del lado cliente mediante el despliegue de la aplicación, no en la VM de base de datos. |
| Recursos iniciales | **2 vCPU, 8 GB RAM, 80 GB SSD** para SO, motor, base y registros. Reservar respaldos fuera del disco de la VM. Solicitud provisional, pendiente de revisar concurrencia y crecimiento medidos. |
| Motor y versión detectados | El código usa SQL Server/T-SQL y `Microsoft.Data.SqlClient` 7.1.2; no fija ni confirma la versión del motor actualmente instalado. Configuración predeterminada del código: `.\SQLEXPRESS`, autenticación integrada. |
| Conexión de clientes | PCs Windows de la red interna o VPN corporativa; DNS privado para el servidor y TCP 1433 limitado por firewall a las estaciones autorizadas. Usar cuentas de dominio con permisos mínimos y cifrado validado. |
| Justificación | La aplicación guarda perfiles y campañas de un juego local de un solo jugador; no aloja simulación ni recursos gráficos en el servidor. La VM propuesta sirve como punto de partida pequeño para un piloto, no como dimensionamiento de producción. |

### Configuración, seguridad y límites de la propuesta

La cadena puede configurarse con `NEXUS_SQLSERVER` o `NEXUS_SQL_CONNECTION`; no se deben subir credenciales al repositorio. El código actual usa autenticación de Windows por defecto y establece `TrustServerCertificate = true`; para clientes remotos hace falta definir identidad, permisos de base, certificado y validación TLS antes de aceptar datos reales. La regla de firewall debe limitarse a las IP/subredes de las PCs cliente.

La versión del motor no está documentada como instalada en el entorno de desarrollo. SQL Server 2022 Express se propone aquí como destino piloto, no como una constatación. Microsoft documenta para Express de SQL Server 2022 límites de 10 GB por base y capacidad de cómputo limitada a un socket o cuatro núcleos; sus fechas de soporte publicadas llegan hasta enero de 2033. Windows Server 2025 tiene soporte extendido publicado hasta noviembre de 2034. Si el docente requiere una edición distinta, o el uso supera esos límites, se debe ajustar la edición, la licencia y los recursos antes de desplegar. Fuentes: [ediciones y características de SQL Server 2022](https://learn.microsoft.com/en-us/sql/sql-server/editions-and-components-of-sql-server-2022/), [límites de capacidad por edición](https://learn.microsoft.com/en-us/sql/sql-server/compute-capacity-limits-by-edition-of-sql-server), [compatibilidad de SQL Server 2022 con Windows Server](https://learn.microsoft.com/en-us/sql/sql-server/install/hardware-and-software-requirements-for-installing-sql-server-2022), [ciclo de vida de SQL Server 2022](https://learn.microsoft.com/en-us/lifecycle/products/sql-server-2022) y [ciclo de vida de Windows Server 2025](https://learn.microsoft.com/lifecycle/products/windows-server-2025).

**Pendiente antes de solicitar asignación definitiva:** medir usuarios concurrentes, tamaño real de `NexusDB` y crecimiento, tiempo de respuesta, política de copias restaurables, identidad/autenticación y versión de SQL Server disponible en el laboratorio. La aprobación de esta VM corresponde al docente.

## Fuentes del repositorio

- [Proyecto activo y controles](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/tree/main/Misi%C3%B3n%202%20Nexus%20V2.0)
- [Persistencia C#](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/blob/main/Misi%C3%B3n%202%20Nexus%20V2.0/NexusSqlPersistence.cs)
- [Scripts de SQL Server](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/tree/main/sql)
- [Informe QA y aceptación](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/blob/main/docs/QA_ACEPTACION.md)

