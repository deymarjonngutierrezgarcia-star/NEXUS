# Manual de usuario — NEXUS: El Umbral de Fuego

## Requisitos

- Windows 10/11 de 64 bits.
- Desde el código: Visual Studio 2022 con el SDK de .NET 10.
- Para partidas guardadas en servidor: SQL Server iniciado y scripts de `sql/` aplicados. El modo local está disponible si no se configura SQL.

## Iniciar el juego desde Visual Studio

1. Clona `https://github.com/deymarjonngutierrezgarcia-star/NEXUS.git`.
2. Abre la solución raíz `NEXUS.slnx`.
3. Espera a que termine la restauración NuGet. Si Visual Studio pregunta el proyecto de inicio, selecciona **Misión 2 Nexus V2.0**.
4. Pulsa **F5** o **Iniciar**. Para cerrar el juego, usa **Esc** y el menú de salida, o la X de la ventana.

Como alternativa, abre PowerShell en la carpeta del repositorio y ejecuta:

```powershell
dotnet run --project ".\Misión 2 Nexus V2.0\Misión 2 Nexus V2.0.csproj"
```

## Menús

- **Nueva campaña:** escribe un indicativo, elige un robot y comienza la zona 1.
- **Continuar / partidas guardadas:** recupera una campaña guardada. La carga de campañas del servidor necesita SQL configurado.
- **Hangar / elegir robot:** revisa Bastión, Fulgor y Vértice.
- **Bestiario:** consulta las tres bestias de la campaña.
- **Mapa de operaciones:** consulta las tres zonas.
- **Controles:** abre el resumen de teclas.
- **Ajustes / música:** elige una pista o silencia el audio.
- **Créditos / salir:** consulta atribuciones y cierra la aplicación.

## Durante la partida

| Acción | Teclas |
| --- | --- |
| Moverse | A/D o flechas izquierda/derecha |
| Saltar | Espacio, W o flecha arriba |
| Ataque principal | J o X |
| Técnica especial | K o C |
| Mantener escudo | L o Mayús |
| Recuperar energía | E o F |
| Pausar / volver | Esc |
| Guardar ahora | F5 |

Activa las anclas cuando la zona lo pida y derrota al jefe para avanzar. Cuida la barra de integridad del robot; la barra del lado opuesto muestra la vida de la bestia. Las tres zonas y los tres jefes se juegan en secuencia. La selección de música se conserva; el audio se puede apagar desde ajustes.

## Capturas de referencia

Selección del robot:

![Selección de robot de la prueba local](../evidencias/02_seleccion_robot.png)

Partida en Muelle de Kairo:

![Partida en curso de la prueba local](../evidencias/04_partida_muelle.png)

Aviso observado cuando el esquema SQL no está instalado:

![Aviso real de esquema SQL pendiente](../evidencias/03_sql_schema_pendiente.png)

La tercera captura explica que la aplicación conserva el modo local. Para habilitar almacenamiento centralizado, solicitar al responsable técnico ejecutar los scripts y validar la conexión; véase [manual técnico](TECNICO_DESPLIEGUE.md).

## Guardado

El juego guarda los datos mínimos de continuidad local en `%LOCALAPPDATA%\NEXUS\save.dat`. Si la integración SQL está configurada, usa el servidor para perfiles y campañas. Una partida local no se sincroniza automáticamente con otro computador.

## Ayuda y solución de problemas

- **No compila al clonar:** confirma que se instaló el SDK .NET 10 y espera la restauración de NuGet.
- **SQL muestra `Invalid object name 'dbo.Profiles'`:** ejecuta `sql/01_crear_base.sql` y luego `sql/02_crear_tablas.sql` contra la misma instancia indicada en la cadena de conexión.
- **La partida inicia pero no veo campañas del servidor:** revisa que el servicio SQL esté activo, que el nombre de instancia coincida y que la cuenta de Windows tenga permisos en `NexusDB`.
- **Sin SQL:** inicia Nueva campaña; el juego debe seguir con guardado local. Esto no valida recuperación SQL.

