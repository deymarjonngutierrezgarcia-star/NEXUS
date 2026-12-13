# Publicar NEXUS-Stride en tu repositorio

El juego de Windows Forms puede permanecer en el repositorio. NEXUS-Stride vive en su propia carpeta y usa Stride con C#.

## Incorporar el proyecto

1. Clona tu repositorio y abre una terminal en su carpeta:

   ```powershell
   git clone https://github.com/deymarjonngutierrezgarcia-star/NEXUS.git
   cd NEXUS
   ```

2. Extrae el paquete consolidado y copia la carpeta `NEXUS-Stride` completa a la raíz del repositorio, junto a `NEXUS.WinForms`.

3. Revisa los archivos antes de publicarlos y confirma que no incluyes contraseñas, tokens ni datos personales.

4. Añade y publica la carpeta:

   ```powershell
   git add NEXUS-Stride
   git commit -m "Add Stride 3D NEXUS game"
   git push origin main
   ```

## Clonar y ejecutar para otras personas

```powershell
git clone https://github.com/deymarjonngutierrezgarcia-star/NEXUS.git
cd NEXUS/NEXUS-Stride
```

Después, deben abrir `NEXUS.slnx` con Stride Game Studio 4.4.3 y pulsar Ejecutar. El README principal explica controles y requisitos.

La publicación debe hacerse desde una copia local del repositorio; estos pasos no suben cambios automáticamente.
