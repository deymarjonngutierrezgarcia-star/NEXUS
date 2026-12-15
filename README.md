# NEXUS: El Umbral de Fuego

Juego 2D de acción y exploración para Windows. Implementado en C# con Windows Forms, dibujo 2D, lógica de campaña, controles de teclado, audio y persistencia local/SQL Server.

## Estado de entrega

El juego compila en configuración Release y se ejecutó una campaña de prueba. La integración SQL requiere aplicar los scripts a una instancia compatible: en la prueba de aceptación la instancia accesible no tenía `dbo.Profiles`, por lo que la partida continuó con guardado local. La publicación de GitHub Release `v1.0.0` queda pendiente de corregir ese esquema y completar la prueba SQL de extremo a extremo. No se presenta esa prueba como aprobada.

## Clonar y ejecutar

1. En Visual Studio 2022, usa **Clonar un repositorio** y pega `https://github.com/deymarjonngutierrezgarcia-star/NEXUS.git`.
2. Abre `NEXUS.slnx` en la raíz del clon.
3. Instala el SDK de .NET 10, restaura los paquetes NuGet y selecciona el proyecto **Misión 2 Nexus V2.0** como inicio.
4. Pulsa **F5**. La partida inicia en modo local aun cuando no haya SQL disponible.
5. Para habilitar guardado SQL, configura e inicializa la base según [la guía de despliegue](docs/TECNICO_DESPLIEGUE.md).

Desde PowerShell, con .NET 10 SDK:

```powershell
dotnet run --project ".\Misión 2 Nexus V2.0\Misión 2 Nexus V2.0.csproj"
```

## Juego y controles

Hay tres robots seleccionables, tres zonas y tres jefes consecutivos. El personaje puede moverse, saltar, atacar, usar técnica, escudo y recuperar energía. Las bestias persiguen al jugador, saltan y atacan cuerpo a cuerpo o a distancia.

| Acción | Teclas |
| --- | --- |
| Mover | A/D o flechas |
| Saltar | Espacio, W o flecha arriba |
| Ataque principal | J o X |
| Técnica especial | K o C |
| Escudo | L o Mayús |
| Recuperar energía | E o F |
| Pausar / volver | Esc |

La música se selecciona o silencia en **Ajustes / Música**. Los créditos y licencias están en [`ATTRIBUTION.md`](Misión%202%20Nexus%20V2.0/Assets/Music/ATTRIBUTION.md).

## Documentación y entregables

- [Engineering Review](ENGINEERING_REVIEW.md)
- [Manual de usuario](docs/USUARIO.md)
- [Manual técnico y despliegue](docs/TECNICO_DESPLIEGUE.md)
- [Informe QA y aceptación](docs/QA_ACEPTACION.md)
- [Aportes individuales](docs/APORTES_INDIVIDUALES.md)
- [Guion para video demo de 3–5 min](docs/VIDEO_DEMO_GUIÓN.md)
- [Operación Memoria: integración SQL](docs/NEXUS_Operacion_Memoria_SQL.md)
- Presentación de defensa: [NEXUS_Pitch_Tecnico.pptx](entregas/NEXUS_Pitch_Tecnico.pptx)
- Evidencias de prueba: [selección de robot](evidencias/02_seleccion_robot.png), [aviso de SQL pendiente](evidencias/03_sql_schema_pendiente.png) y [partida](evidencias/04_partida_muelle.png).

**Estado de publicación:** el GitHub Release `v1.0.0` existente es anterior a esta versión 2D y no debe usarse como descarga. El paquete actual está publicado como [pre-lanzamiento `v1.0.0-rc1`](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/releases/tag/v1.0.0-rc1). Permite jugar en modo local. No es una versión estable: faltan validar el guardado SQL de extremo a extremo y probar el ZIP en una instalación limpia. El informe QA detalla esos bloqueos.

## Estructura

- `Misión 2 Nexus V2.0/`: único proyecto activo, código C#, configuración y pistas de música.
- `sql/`: creación de `NexusDB`, tablas y datos iniciales.
- `docs/`: guías, QA y enlaces de evidencias.
- `evidencias/`: capturas obtenidas durante la prueba de aceptación.
- `entregas/`: presentación de defensa. El candidato local no se versiona en esta rama hasta completar la aceptación del release.

Los directorios `bin/` y `obj/` son resultados locales de compilación y no se necesitan para clonar ni compilar el proyecto.

