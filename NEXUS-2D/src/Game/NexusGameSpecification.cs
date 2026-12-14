using System.Text;

namespace NexusCopia;

/// <summary>Ficha técnica visible desde el menú para que el docente pueda revisar el proyecto.</summary>
internal static class NexusGameSpecification
{
    public static string CreateDocument()
    {
        var text = new StringBuilder();
        text.AppendLine("NEXUS: EL UMBRAL DE FUEGO");
        text.AppendLine("Ficha técnica del proyecto · versión 1.0.0");
        text.AppendLine(new string('═', 64));
        text.AppendLine("GÉNERO Y OBJETIVO");
        text.AppendLine("Videojuego 2D de acción, plataformas y combate. El jugador elige un robot, atraviesa sectores, derrota enemigos y jefes, recoge cristales y conserva el avance mediante checkpoints y guardado.");
        text.AppendLine();
        text.AppendLine("TECNOLOGÍA Y ORGANIZACIÓN");
        text.AppendLine("C# · .NET 10 para Windows · Windows Forms · dibujo 2D con GDI+.");
        text.AppendLine("Program.cs inicia MainMenuForm. MainMenuForm gestiona selección y navegación. PlatformerForm contiene simulación, entrada, colisiones, cámara, enemigos, trampas, combate y renderizado. GameCatalog.cs define robots, sectores, jefes, ataques y dificultad. OriginalMusic.cs genera la música en tiempo de ejecución. ProgressStore.cs guarda progreso en SQL Server y utiliza almacenamiento local alternativo si la conexión no está disponible.");
        text.AppendLine("Los archivos PNG/JPEG/ICO son recursos visuales; no contienen reglas ni lógica del juego. Las definiciones jugables residen en código C#.");
        text.AppendLine();
        text.AppendLine("ROBOTS JUGABLES");
        foreach (var hunter in HunterCatalog.All)
            text.AppendLine($"• {hunter.Name} — {hunter.ClassName}: {hunter.Title}. Habilidad: {hunter.AbilityName}. {hunter.AbilityHint}. Daño {hunter.Damage}; alcance {hunter.AttackRange}.");
        text.AppendLine();
        text.AppendLine("SECTORES Y JEFES");
        foreach (var dungeon in DungeonCatalog.All)
        {
            var attacks = string.Join(", ", dungeon.BossAttacks.Select(attack => attack.Name));
            text.AppendLine($"• {dungeon.Name} ({dungeon.Region}) — jefe: {dungeon.BossName}; vida del jefe: {dungeon.BossHealth}; ataques: {attacks}.");
        }
        text.AppendLine();
        text.AppendLine("DIFICULTADES");
        foreach (var difficulty in DifficultyCatalog.All)
            text.AppendLine($"• {difficulty.Name}: {difficulty.Lives} vidas; escala de vida del enemigo {difficulty.EnemyHealthScale:0.##}; escala de vida del jefe {difficulty.BossHealthScale:0.##}.");
        text.AppendLine();
        text.AppendLine("CONTROLES");
        text.AppendLine("A / D o ← / → mover · Espacio / W / ↑ saltar · J / X atacar y activar habilidad · ← / → cambiar sector en el menú · C cambiar robot · V dificultad · Enter iniciar · M música · F5 guardar · Esc guardar y volver al menú.");
        text.AppendLine();
        text.AppendLine("SISTEMAS IMPLEMENTADOS");
        text.AppendLine("Menú interactivo con portada animada y música original; selección de tres robots, tres sectores y tres dificultades; combate cuerpo a cuerpo y a distancia; habilidades; centinelas, trampas y jefes; plataformas, cámara y checkpoints; cristales, vidas, puntaje, experiencia, rango y créditos; continuar expedición; guardado SQL Server con alternativa local.");
        text.AppendLine();
        text.AppendLine("ESTRUCTURA DEL CÓDIGO");
        text.AppendLine("src/UI · formularios y navegación | src/Game · reglas, mapas y catálogos | src/Audio · música generada en C# | src/Models · modelos de partida | src/Data · persistencia | src/Database · esquema SQL | assets · imágenes e icono usados como recursos.");
        return text.ToString();
    }
}
