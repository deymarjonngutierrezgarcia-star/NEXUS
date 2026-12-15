# QA & Acceptance Report — NEXUS

**Versión revisada:** pre-lanzamiento `v1.0.0-rc1` publicado desde la rama `main`

**Fecha de revisión:** 15/12/2026

**Entorno:** Windows 64 bits; configuración Release; SQL Server objetivo no identificado con certeza.

## Criterios y resultados

| ID | Criterio / prueba | Esperado | Resultado observado | Estado |
| --- | --- | --- | --- | --- |
| BLD-01 | `dotnet build` Release del `.csproj` | Compila sin errores | Compilación correcta, 0 errores; 1 `NU1900` al consultar metadatos de vulnerabilidad NuGet por acceso denegado | Pasa con advertencia |
| UI-01 | Iniciar la aplicación | Abre portada y permite navegar | La aplicación abrió y mostró menú, zonas y opciones | Pasa |
| UI-02 | Selección de robot y nueva campaña | Se puede elegir robot y comenzar | Selección de robots y campaña iniciada con Bastión observadas; captura en `evidencias/02_seleccion_robot.png` | Pasa en smoke test |
| GAME-01 | Partida y HUD | Muestra zona, vida, energía, objetivo y controles | Partida en Muelle de Kairo visible y personaje dibujado; captura en `evidencias/04_partida_muelle.png` | Pasa en smoke test |
| SQL-01 | Crear/consultar perfil SQL | Usa `dbo.Profiles` en `NexusDB` | Modal real informó `Invalid object name 'dbo.Profiles'`; no se pudieron verificar guardado/restauración SQL | Bloqueada |
| SAVE-01 | Respaldo sin esquema SQL | La aplicación permite seguir con almacenamiento local | Tras el aviso SQL, la partida continuó y se vio el nivel | Pasa modo local observado |
| SQL-02 | Guardar, cerrar, reabrir y recuperar campaña en SQL | El estado persiste y se recupera igual | No ejecutada: primero debe aplicarse el esquema en la instancia correcta | Pendiente |
| REL-01 | Instalación y ejecución en Windows limpio | El ZIP abre sin el SDK del equipo de desarrollo | Paquete de release no validado en máquina limpia | Pendiente |
| GH-01 | Publicar versión actual con asset en GitHub | Descarga identificable y notas de versión | Se publicó [`v1.0.0-rc1`](https://github.com/deymarjonngutierrezgarcia-star/NEXUS/releases/tag/v1.0.0-rc1) como pre-lanzamiento, con `NEXUS-Windows-v1.0.0-rc1.zip` (14,3 MB, SHA-256 visible en GitHub). El `v1.0.0` previo sigue apuntando al paquete antiguo; la versión estable actual no se publicó | Parcial |
| VIDEO-01 | Video comercial de 3–5 min | URL disponible en README | Guion temporizado preparado; aún no hay archivo/video ni URL de grabación | Pendiente |

## Evidencia real incluida

- [`02_seleccion_robot.png`](../evidencias/02_seleccion_robot.png): pantalla de selección.
- [`03_sql_schema_pendiente.png`](../evidencias/03_sql_schema_pendiente.png): aviso observado de tabla faltante.
- [`04_partida_muelle.png`](../evidencias/04_partida_muelle.png): partida ejecutada en la primera zona.

Las capturas son de la sesión local. Respaldan únicamente lo que aparece en ellas; no prueban todas las funciones ni una integración SQL exitosa.

## Errores y acciones correctivas

El bloqueo de SQL se debe resolver en la base/instancia que usa la aplicación: ejecutar `sql/01_crear_base.sql`, después `sql/02_crear_tablas.sql`, confirmar que la variable `NEXUS_SQLSERVER`/`NEXUS_SQL_CONNECTION` apunta a esa misma instancia y revisar los permisos Windows. Luego repetir SQL-01 y SQL-02, anexar capturas/consultas reales y actualizar este informe.

`NU1900` fue una advertencia de acceso a metadatos de auditoría de paquetes, no un error de compilación. Debe repetirse la consulta de vulnerabilidades desde una red autorizada antes de una distribución pública.

## Decisión de aceptación

**Aceptación académica del prototipo 2D:** la app compila y arranca, ofrece una campaña local y tiene juego, menús y controles observados.

**Release comercial/producción `v1.0.0`: NO APROBADA todavía.** Restan prueba de persistencia SQL de extremo a extremo, prueba del paquete en equipo limpio, video real y reconciliar el `v1.0.0` previo con el producto 2D. La pre-release RC1 no se debe presentar como producto estable ni listo para implementación real.

