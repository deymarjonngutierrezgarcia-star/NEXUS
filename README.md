# NEXUS: El Umbral de Fuego

El videojuego principal de este repositorio es una aventura **2D de acción y plataformas para Windows**, desarrollada en C# con Windows Forms.

## Abrir el juego en Visual Studio

Abre [`NEXUS.slnx`](NEXUS.slnx) en Visual Studio. Esta solución abre directamente el juego 2D y lo establece como proyecto de inicio. Así el docente puede explorar sus archivos C# desde el Explorador de soluciones y ejecutarlo con **Iniciar** (triángulo verde) o `F5`.

1. Clona este repositorio desde GitHub.
2. En Visual Studio elige **Archivo → Abrir → Proyecto o solución** y selecciona `NEXUS.slnx` en la carpeta clonada.
3. Espera a que Visual Studio restaure los paquetes NuGet.
4. Pulsa **F5** para iniciar con depuración o **Ctrl+F5** para iniciar sin depuración.

El proyecto principal es [`NEXUS-2D/NEXUS-2D.csproj`](NEXUS-2D/NEXUS-2D.csproj). La lógica, interfaz, controles, niveles, robots, jefes, habilidades, audio y persistencia del juego están implementados en archivos C# dentro de `NEXUS-2D/src/`. Los archivos de imagen e icono son recursos visuales, no código del juego.

Guía completa: [NEXUS-2D/README.md](NEXUS-2D/README.md).

## Contenido del juego

- Tres robots seleccionables: Bastión, Fulgor y Vértice, con armas y habilidades diferentes.
- Tres sectores: Puerto del Umbral, Bastión en Llamas y Fosa Nocturna.
- Tres bestias jefes: Abisario, Brasa Roja y Nocturna.
- Plataformas, enemigos, trampas, cristales, checkpoints, portales, combate y progreso guardado.
- Portada animada y música original generada en C#; **M** activa o silencia la música.
- SQL Server es opcional; si no está disponible, las partidas se guardan localmente.

## Ejecutar

Requiere Windows y .NET 10 SDK (incluido en Visual Studio 2022 con desarrollo de escritorio .NET). Desde la raíz:

```powershell
dotnet run --project .\NEXUS-2D\NEXUS-2D.csproj
```

## Organización del repositorio

- `NEXUS-2D/`: juego 2D principal.
- `NEXUS-Stride/`: prototipo 3D anterior, conservado en el mismo repositorio.
- `NEXUS.WinForms/` y `Misión 2 Nexus V2.0/`: proyectos académicos existentes.
- `sql/` y `docs/`: scripts y documentación histórica del proyecto.
