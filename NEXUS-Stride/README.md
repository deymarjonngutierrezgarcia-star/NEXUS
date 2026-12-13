# NEXUS — prototipo 3D jugable en Stride

Juego de acción 3D para Stride 4.4.3 y .NET 10. Incluye menú, selección de tres mechas y sectores, arena de 60 x 60 con biomas, portales animados, peligros, tres armas, habilidades, IA y ataques distintos para las bestias, celdas de plasma y ajustes de audio. Los mechas tienen armaduras y siluetas propias para cada piloto; Abisario, Ignivar y Nivalith tienen placas, garras, cuernos y rasgos distintos.

## Abrir

1. Extrae el ZIP completo.
2. En Stride Launcher, inicia Stride 4.4.3.
3. En Game Studio, elige **Buscar proyecto existente** y selecciona `NEXUS.slnx` dentro de la carpeta `NEXUS`.
4. Espera a que Stride importe los assets y pulsa el triángulo verde para ejecutar.

## Menús

- Menú principal: flechas arriba/abajo para recorrer **Iniciar combate**, **Exploración**, **Detalles**, **Historial** y **Audio y música**; confirma con **Enter**.
- En **Audio y música**, usa izquierda/derecha o **Q/E** para elegir entre dos temas de menú y dos de combate, ajustar volúmenes y silenciar la música. Los ajustes se guardan en el equipo. Los efectos de combate siguen activos cuando silencias la música.
- Al pausar o terminar una partida, los efectos de disparos, impactos y habilidades que seguían reproduciéndose se detienen; el sonido final de victoria o derrota se escucha aparte.
- En selección de máquina y sector, usa **Q/E** o las flechas izquierda/derecha y confirma con **Enter**.
- En selección de sector, usa **arriba/abajo** para escoger dificultad: **Cadete** reduce vida, daño y ritmo de la bestia; **Veterano** es el nivel estándar; **Titán** aumenta resistencia, daño, velocidad y frecuencia de ataques. La elección se guarda en el equipo y figura en el historial.
- Después de elegir la máquina, escribe tu nombre de piloto (hasta 12 letras o números) y confirma con **Enter**.
- Exploración permite recorrer el sector sin combate y recoger celdas de energía.
- La selección de sector actualiza el escenario y presenta el ataque especial de la bestia.
- El historial conserva los últimos 100 resultados en el equipo, incluso al cerrar el juego.

## Controles

- **W / S**: avanzar y retroceder según hacia dónde mira el mecha.
- **A / D**: girar el mecha; las flechas izquierda/derecha lo desplazan lateralmente.
- **Shift**: correr.
- **Q / E**, rueda del ratón o **1 / 2 / 3**: cambiar de arma.
- **Espacio** o clic izquierdo: iniciar el combate y disparar o atacar con el arma seleccionada. Puedes mantener pulsado para disparar continuamente.
- En combate, la vida de la bestia aparece arriba a la derecha y la del mecha abajo al centro, ambas con barra y cifra exacta.
- Al escoger el sector, espera a que la animación de entrada por los portales termine; después comienza el combate con **Espacio**.
- Puerto de Ceniza tiene charcos eléctricos, Cordillera Roja tiene lava y el hielo del Abismo Glacial reduce la velocidad.
- **F**: activar la habilidad de la máquina elegida (sobrecarga de plasma, aumento de daño o reparación).
- El mecha tiene animación procedural de marcha/carrera, flexión de piernas, balanceo de brazos al girar, retroceso al disparar y balanceo de espada. Las bestias también balancean sus extremidades al desplazarse.
- Antes de los ataques especiales de las bestias aparece una alerta para que puedas esquivar; el pulso glacial de NIVALITH tiene su propia cuenta regresiva.
- Los impactos muestran cuánto daño causaron, hacen vibrar brevemente la cámara y activan partículas; las habilidades también tienen un efecto visual. Si la integridad baja del 25 %, aparece una advertencia.
- **Esc** durante una partida abre la pausa: puedes continuar, reiniciar el sector o salir al menú. El combate y la música se pausan mientras eliges.
- Al elegir cualquier sector, la campaña recorre los tres sectores en orden y muestra el progreso. Al completar los tres, **R** vuelve a empezar desde el sector elegido inicialmente.
- **Backspace**: borrar caracteres del nombre de piloto durante la selección.
- **R**: reiniciar la partida.
- **Esc**: volver al menú y consultar el historial guardado en este equipo.
- Al terminar una misión, **Enter** continúa al siguiente sector si ganaste; **R** repite el sector.
- En exploración, **W/S** avanza o retrocede, **A/D** gira y las flechas laterales desplazan la máquina; las celdas azules recargan el plasma.
- Recoge los cubos azules del mapa para recuperar plasma y obtener unos segundos de energía ilimitada.

Los personajes usan un estilo 3D geométrico blindado con acentos de energía azul y fuego naranja. Son diseños originales de NEXUS inspirados en el tono de ciencia ficción de la referencia; no son modelos tomados de la película. El rifle alterna disparos grabados de armas reales; el cañón de plasma, la espada y los impactos usan efectos con licencia abierta. Los temas musicales elegidos están incluidos en el proyecto. No hace falta descargar assets adicionales. Consulta `NEXUS.Game/Resources/Audio/AUDIO_CREDITS.md` para los créditos y licencias.

## Estructura

- `NEXUS.Game/Assets`: escena, modelos procedurales y materiales.
- `NEXUS.Game/NexusArenaController.cs`: menús, selecciones, movimiento, armas, enemigos, energía e interfaz.
- `NEXUS.Game/Resources/Audio`: temas, efectos de sonido y archivo de créditos/licencias.
- `NEXUS.Windows`: punto de entrada para Windows.

El juego original de Windows Forms no está incluido ni reemplazado. Esta solución está pensada para añadirse al repositorio GitHub dentro de una carpeta separada llamada `NEXUS-Stride/`. Consulta `GITHUB_PUBLICACION.md` para agregarla al repositorio y publicarla.
