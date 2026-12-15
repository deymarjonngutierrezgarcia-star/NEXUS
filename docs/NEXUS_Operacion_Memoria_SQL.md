# NEXUS: Operación Memoria — Entrega de implementación

## Qué incluye

La persistencia está integrada en el juego 2D actual, implementado en C# Windows Forms. `NexusSqlPersistence.cs` usa ADO.NET (`Microsoft.Data.SqlClient`) y parametriza los valores SQL. Desde la interfaz se puede crear un perfil y una campaña, abrir campañas guardadas, continuar una expedición, eliminarla, guardar con F5 y conservar los cambios al cerrar. El juego intenta guardar el progreso cada 12 segundos mientras la partida está activa. Si SQL Server no está disponible, la partida se inicia y mantiene el guardado local de respaldo; la pantalla informa que la conexión SQL falló.

Se persisten perfil, robot, zona, puntuación, vida, energía, anclas, combo, vida de la bestia, posición del jugador y la bestia, cámara, estado del jefe, recogibles y preferencias de música. Las tablas conservan historial de progreso por zona y eventos de campaña.

## Archivos principales

- `Misión 2 Nexus V2.0/NexusGame2D.cs`: juego y llamadas desde la interfaz.
- `Misión 2 Nexus V2.0/NexusSqlPersistence.cs`: perfiles, consultas, transacciones y cuadros de diálogo.
- `Misión 2 Nexus V2.0/Misión 2 Nexus V2.0.csproj`: dependencia `Microsoft.Data.SqlClient`.
- `sql/01_crear_base.sql`: crea `NexusDB` si aún no existe.
- `sql/02_crear_tablas.sql`: crea las tablas, claves, restricciones e información de los tres robots. Se puede ejecutar otra vez sin borrar campañas.

## Esquema

| Tabla | Propósito |
| --- | --- |
| `Profiles` | Indicativo y fecha de creación del jugador. |
| `Robots` | Catálogo de Bastión, Fulgor y Vértice, con rol, arma, técnica y estadísticas. |
| `PlayerSettings` | Pista de música y silencio por perfil. |
| `Campaigns` | Identidad, estado y fechas de cada campaña. |
| `CampaignState` | Último estado que se restaura al continuar. |
| `StageProgress` | Avance separado de cada zona de la campaña. |
| `CampaignEvents` | Registro de creación, guardados manuales y salida al menú. |

Las claves primarias y foráneas vinculan el perfil, el catálogo de robots, las campañas y su progreso. `UNIQUE` evita repetir indicativos; `CHECK` limita la zona, el volumen de energía y otros valores. Los guardados de estado y progreso se confirman juntos con una transacción. La tabla previa `dbo.Partidas` se conserva, sin borrarla ni reutilizarla.

## Preparar SQL Server

1. Iniciar el servicio de SQL Server que tengas instalado (por ejemplo, `SQL Server (SQLEXPRESS)`).
2. Abrir SQL Server Management Studio y conectarse con autenticación de Windows al nombre de instancia correspondiente.
3. Abrir y ejecutar `sql/01_crear_base.sql`; luego abrir y ejecutar `sql/02_crear_tablas.sql`. No se necesita editar credenciales ni incluir secretos en GitHub.
4. Si tu instancia no se llama `SQLEXPRESS`, definir `NEXUS_SQLSERVER` antes de abrir Visual Studio. Ejemplo en PowerShell para la instancia local predeterminada:

   ```powershell
   $env:NEXUS_SQLSERVER = '.\SQLEXPRESS'
   ```

   Si se requiere una configuración especial, `NEXUS_SQL_CONNECTION` acepta una cadena completa de conexión y tiene prioridad sobre la variable de instancia.

## Abrir, guardar y demostrar

1. Clonar el repositorio y abrir `NEXUS.slnx` en Visual Studio 2022 con el SDK de .NET 10.
2. Esperar la restauración NuGet y ejecutar **F5**. SQL Server debe estar iniciado y los dos scripts aplicados para validar la persistencia SQL.
3. Elegir **Nueva campaña**, escribir el indicativo, seleccionar un robot e iniciar.
4. Jugar unos segundos, mover al personaje y recoger un objeto. Pulsar **F5** para escribir un evento de guardado; el juego guarda automáticamente durante la partida y al salir.
5. Cerrar el juego, iniciarlo de nuevo, entrar a **Partidas guardadas** y continuar. La posición, el robot, la zona, los recursos, la vida y el jefe deben corresponder con el guardado.
6. En SQL Server, comprobar los datos con:

   ```sql
   USE NexusDB;
   SELECT p.DisplayName, c.CampaignId, c.Status, s.RobotCode, s.CurrentStage,
          s.Score, s.PlayerHealth, s.Energy, s.Anchors, s.PlayerX, s.PlayerY,
          s.BossHealth, s.BossDefeated, s.PickupMask, c.SavedAt
   FROM dbo.Campaigns AS c
   JOIN dbo.Profiles AS p ON p.ProfileId = c.ProfileId
   JOIN dbo.CampaignState AS s ON s.CampaignId = c.CampaignId
   ORDER BY c.SavedAt DESC;
   ```

   ```sql
   SELECT * FROM dbo.StageProgress ORDER BY CampaignId, StageNumber;
   SELECT * FROM dbo.CampaignEvents ORDER BY CreatedAt DESC;
   ```

## Estado de validación

La compilación ejecutada sobre el proyecto actual terminó con **0 errores** y una advertencia `NU1900`: el entorno bloqueó la consulta a los metadatos de auditoría de paquetes NuGet. La prueba integral de persistencia se considera aprobada solo después de conectar una instancia SQL Server real, guardar una partida, cerrar el proceso y recuperar el mismo registro. Esa prueba de extremo a extremo queda pendiente de realizar en una instancia accesible. Si el servicio está apagado, el juego sigue siendo jugable mediante el guardado local; eso no demuestra la parte SQL. Registra en el acta o en la exposición la salida real que obtengas al realizar la prueba.

