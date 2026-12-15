# Manual técnico y de despliegue

## Resumen

NEXUS es una aplicación Windows de escritorio 2D hecha en C# con Windows Forms y .NET 10. La solución de raíz `NEXUS.slnx` inicia el único juego activo, ubicado en `Misión 2 Nexus V2.0/`. El dibujo del juego, la interfaz y las actualizaciones del mundo se hacen desde C#. El audio está en tres archivos OGG reproducidos mediante NAudio. Para persistencia centralizada se utiliza ADO.NET con `Microsoft.Data.SqlClient`; el modo local escribe en `%LOCALAPPDATA%\NEXUS\save.dat`.

## Arquitectura y responsabilidades

| Clase / componente | Responsabilidad |
| --- | --- |
| `Bootstrap` | Arranca el formulario principal. |
| `RobotSpec` | Datos de cada robot: nombre, rol, arma, técnica, color y estadísticas. |
| `GameWorld` | Estado de campaña y simulación: movimiento, saltos, daño, enemigos, portales, progreso y guardado local. Métodos destacados: `NewGame`, `StartStage`, `Tick`, `HitBoss`, `LoadSave`, `Save`. |
| `NexusMainForm` | Ventana, temporizador de actualización, renderizado, menús, entrada de teclado y coordinación con audio y persistencia. |
| `NexusSqlPersistence` | Consultas ADO.NET parametrizadas, transacciones para guardar/cargar y acceso a perfiles, campañas y ajustes. |
| `NexusMusic` | Reproducción, selección, silencio y liberación de recursos de audio. |
| `sql/*.sql` | Creación de la base, relaciones, restricciones y datos iniciales. |

Código fuente principal: [`NexusGame2D.cs`](../Misión%202%20Nexus%20V2.0/NexusGame2D.cs), [`NexusSqlPersistence.cs`](../Misión%202%20Nexus%20V2.0/NexusSqlPersistence.cs) y [`NexusGame2D.csproj`](../Misión%202%20Nexus%20V2.0/Misión%202%20Nexus%20V2.0.csproj).

## Dependencias

- .NET SDK 10 para compilar.
- Windows Forms para interfaz de escritorio.
- `NAudio.Vorbis` y `NAudio.WinMM` para pistas OGG.
- `Microsoft.Data.SqlClient` para SQL Server.

Las referencias NuGet están declaradas en el `.csproj`; no se distribuyen paquetes ni credenciales privadas en el repositorio.

## Modelo SQL

`sql/01_crear_base.sql` crea `NexusDB`. `sql/02_crear_tablas.sql` crea el esquema cuando faltan objetos.

| Tabla | Datos principales |
| --- | --- |
| `Profiles` | Indicativos únicos y fecha de creación. |
| `Robots` | Catálogo y estadísticas de los tres robots. |
| `PlayerSettings` | Pista y silencio por perfil. |
| `Campaigns` | Perfil, título, estado y marcas de tiempo. |
| `CampaignState` | Robot, zona, puntuación, vida, energía, posiciones y jefe actual. |
| `StageProgress` | Progreso separado por zona. |
| `CampaignEvents` | Eventos de creación, guardado y salida. |

El modelo usa claves primarias/foráneas y restricciones `CHECK`/`UNIQUE`. Las consultas de usuario utilizan parámetros SQL, y los guardados compuestos se confirman mediante transacción.

## Configuración de SQL sin secretos

La instancia predeterminada está en el código como `.\SQLEXPRESS`, con autenticación integrada de Windows y base `NexusDB`. No se guarda una contraseña en el repositorio. Cambia el servidor mediante variable de entorno antes de arrancar Visual Studio:

```powershell
$env:NEXUS_SQLSERVER = '.\SQLEXPRESS'
```

Para una cadena completa y administrada localmente:

```powershell
$env:NEXUS_SQL_CONNECTION = 'Server=MI_SERVIDOR;Database=NexusDB;Integrated Security=True;TrustServerCertificate=True'
```

La variable `NEXUS_SQL_CONNECTION` tiene prioridad. No agregues credenciales o contraseñas al código, README, commits ni capturas.

## Preparar base de datos

1. En SSMS, conecta a la misma instancia configurada para el juego usando autenticación de Windows.
2. Abre y ejecuta `sql/01_crear_base.sql`.
3. Abre y ejecuta `sql/02_crear_tablas.sql` en esa conexión.
4. Verifica que existan `dbo.Profiles`, `dbo.Robots`, `dbo.Campaigns` y `dbo.CampaignState`.
5. Comprueba permisos de la cuenta Windows que ejecuta el juego.
6. Inicia el juego, crea un perfil y una campaña. Guarda, cierra, vuelve a abrir y recupera la misma campaña.

La captura de la prueba actual mostró `Invalid object name 'dbo.Profiles'`. Eso significa que la base/esquema que alcanzó la aplicación no contiene la tabla requerida. Los scripts están versionados, pero su aplicación y la validación de restauración deben completarse en la instancia objetivo antes de dar SQL por aceptado.

## Clonar, compilar, ejecutar

```powershell
git clone https://github.com/deymarjonngutierrezgarcia-star/NEXUS.git
cd NEXUS
dotnet restore .\NEXUS.slnx
dotnet build .\NEXUS.slnx -c Release
dotnet run --project ".\Misión 2 Nexus V2.0\Misión 2 Nexus V2.0.csproj"
```

En Visual Studio 2022: abrir `NEXUS.slnx`, esperar NuGet, fijar **Misión 2 Nexus V2.0** como inicio y pulsar F5.

## Publicar un paquete Windows

Para crear una carpeta auto-contenida de Windows x64 (requiere SDK de .NET 10):

```powershell
dotnet publish ".\Misión 2 Nexus V2.0\Misión 2 Nexus V2.0.csproj" -c Release -r win-x64 --self-contained true -o .\publish\NEXUS-Windows
```

Incluye la carpeta `publish\NEXUS-Windows` en un ZIP, conserva `Assets\Music`, y prueba el ejecutable en una máquina Windows limpia. No incluyas `bin`, `obj`, `.vs`, bases de datos personales, ni variables de entorno.

## Mantenimiento

- Añade nuevas pantallas y simulación a `NexusGame2D.cs`; mantiene separación entre estado (`GameWorld`) y controles/render (`NexusMainForm`).
- Añade cambios de esquema como scripts SQL idempotentes y documenta el orden de aplicación.
- Conserva consultas parametrizadas y transacciones de estado.
- Registra errores reales y resultados en `docs/QA_ACEPTACION.md`; no marques como pasada una prueba solo porque la compilación pasó.
- Verifica licencias de cada nuevo archivo de audio o imagen en `Assets/` antes de redistribuir.

