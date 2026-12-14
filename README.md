# NEXUS: El Umbral de Fuego

Juego 2D de acción y exploración para Windows, desarrollado en C# con Windows Forms. La versión jugable principal vive en `Misión 2 Nexus V2.0/`; la solución de la raíz abre ese juego directamente.

## Clonar, abrir y jugar

1. En Visual Studio 2022, selecciona **Clonar un repositorio** y pega la URL de este repositorio.
2. Cuando termine la clonación, abre el archivo **`NEXUS.slnx`** que está en la carpeta raíz del repositorio.
3. Espera a que Visual Studio restaure los paquetes NuGet.
4. Pulsa **F5** o el botón verde **Iniciar**. `Misión 2 Nexus V2.0` está configurado como proyecto de inicio.

También se puede ejecutar desde PowerShell, con .NET 10 SDK instalado:

```powershell
dotnet run --project ".\Misión 2 Nexus V2.0\Misión 2 Nexus V2.0.csproj"
```

## Juego y controles

El proyecto incluye una portada animada, selección de tres robots, tres zonas de campaña y tres bestias jefes enfrentadas una tras otra, plataformas, portales, armas, habilidades, ataques de fuego y garras, barras de vida, pausa, ajustes y guardado local. La interfaz, el juego, las animaciones y la lógica están implementados en C#; los archivos `.ogg` son las pistas de música del juego.

| Acción | Teclas |
| --- | --- |
| Mover y explorar | A/D o flechas |
| Saltar | Espacio, W o flecha arriba |
| Ataque principal | J o X |
| Técnica especial | K o C |
| Escudo | L o Mayús |
| Recuperar energía | E o F |
| Pausar o volver | Esc |

La música se puede escoger o silenciar en **Ajustes / Música** y su selección se conserva para la siguiente sesión. Créditos y licencias de las pistas: [`Misión 2 Nexus V2.0/Assets/Music/ATTRIBUTION.md`](<Misión 2 Nexus V2.0/Assets/Music/ATTRIBUTION.md>).

## Organización

- `Misión 2 Nexus V2.0/`: juego 2D activo, código C#, música y guía de ejecución.
- `NEXUS-2D/`, `NEXUS-Stride/` y `NEXUS.WinForms/`: prototipos y trabajos previos conservados como referencia; no son proyectos de inicio y no se cargan en `NEXUS.slnx`.
- `docs/` y `sql/`: documentación y materiales académicos previos.

Para ver el código del juego, abre el proyecto `Misión 2 Nexus V2.0` en el Explorador de soluciones de Visual Studio.
