# Portada, capturas y video

`<s>` = carpeta de trabajo en el scratchpad. Plantillas en `templates/`.

## Proyecto temporal de Unity
No abras ni modifiques sus proyectos; solo copia de ellos.
1. Crea `<s>/proj/{Assets/Editor,Assets/Showcase,Packages,ProjectSettings}`.
2. Copia de un proyecto de mundos con el SDK (`MUNDO` en `local.md`): `Packages/com.vrchat.base`, `com.vrchat.worlds`, `manifest.json`, y de `ProjectSettings` `ProjectVersion.txt`, `TagManager.asset`, `DynamicsManager.asset`, `InputManager.asset`.
3. `python -I unpack.py <paquete> <s>/proj` con el producto y con `TMP Essential Resources.unitypackage` (está en `Library/PackageCache`).
4. `Setup.cs` va en `Assets/Editor` y `Director.cs` en `Assets/Showcase`.

### Robots y caminata
- Robot: `Avatar_Utility.fbx`, ya incluido en ClientSim (`com.vrchat.worlds/Integrations/ClientSim/Runtime/Resources/ClientSim/Avatars/VRC_Utility_FullBody/`). Es el gris clásico. El robot con orejas de zorro del SDK de avatares no es el que quiere.
- Los clips `proxy_*` del SDK son **poses fijas**: la locomotion real solo está dentro del juego. Dilo si pide "la locomotion de VRChat".
- `Setup.cs` espera:
  - `Assets/Robot/Anim/proxy_stand_still.anim` (+ .meta), de `com.vrchat.avatars/Samples/AV3 Demo Assets/Animation/ProxyAnim`, de un proyecto de avatares (`AVATAR`).
  - `Assets/Robot/Walk/`, con .meta: `HumanM@Idle01.fbx`, `HumanM@Walk01_Forward.fbx`, `HumanM@Walk01_Forward [RM].fbx` y `HumanM_Model.fbx` (sin el modelo no hay avatar humanoide), del pack "Human Animations" (`CAMINATA`). Vale otra caminata humanoide si cambias los nombres en `Setup.cs`. No subas estos assets: son de terceros.
- La caminata va a 1.5 m/s con el clip a 0.77 (el clip avanza 1.9 m/s). Si cambias una cosa, cambia la otra o los pies resbalan.

### Adaptar los scripts
`Director.cs` y `Setup.cs` son el ejemplo real de Truth or Dare.
- **Reutiliza:** grabación, cámaras, láser, placas, suelo infinito, robots y arranque de ClientSim.
- **Cambia:** ruta del prefab y del programa Udon, `Show()`, y todo lo que use `TruthOrDareManager` o sus variables.
- Para avatares no uses estos: ve a "Productos de avatar".

Lo aprendido:
- Compila Udon con `UdonSharpCompilerV1.CompileSync()` antes de Play, o las variables salen null.
- El jugador local se mueve por el transform de `ClientSimPlayerController`.
- Los jugadores remotos no pueden pulsar botones: su elección se escribe en las variables sincronizadas. El local sí pulsa los botones reales. Cuéntalo así.
- Coloca a los robots para que no se tapen entre ellos, al panel ni a los nombres.

### Productos de avatar
Probado con el cañón: `templates/avatar/` (`Setup`, `CoverShot` y `Scream` van en `Assets/Editor`; `Director` y `Poser` en `Assets/Showcase`). Son el ejemplo real: cambia rutas, parámetros del menú y escenas.
- Packages desde `AVATAR`: `com.vrchat.base`, `com.vrchat.avatars`, `com.vrcfury.vrcfury`, Gesture Manager y `com.vrcfury.temp` con su `package.json` (sin él, VRCFury falla). Defines de Standalone: `VRC_SDK_VRCSDK3;VRC_SDK_VRCSDK3_AVATARS`.
- Importa el producto con `-importPackage`: sirve a la vez de prueba en proyecto limpio.
- VRCFury cambia el avatar por un clon al entrar en Play: vuelve a buscar el descriptor y los huesos.
- Los parámetros se mueven con Gesture Manager, como en el menú. Haz que la toma falle si algo no ocurre de verdad (p. ej. si la antorcha no enciende la mecha).
- Ajusta la escala del producto al robot antes de grabar: si no, el cuerpo atraviesa el modelo.
- `Poser` lleva la mano derecha a un punto con IK y cierra los dedos.
- Los blendshapes de boca del robot apenas se notan. `Scream` quita su boca y pone una abierta con la misma forma; los ojos se quedan.
- En `CoverShot`, tras mover huesos fuera de Play hay que hornear la malla con `BakeMesh` o la pose no se ve.

### Grabar
Primero una prueba rápida y después la buena:
```powershell
pwsh -File run.ps1 -s <s> -out fast -extra '-fast'
pwsh -File run.ps1 -s <s> -out full -t 280
```
Debe terminar en `DONE`, sin `FAIL` ni `error CS`. Los `NullReferenceException` de `ClientSimPlayerController.GetMovementInput` son inofensivos. Revisa una hoja: `ffmpeg -nostdin -i raw.mp4 -vf "fps=1/1.5,scale=640:-1,tile=5x5" -frames:v 1 sheet.png`.

## Video
`python vid.py config.json` (ejemplo: `templates/video.config.json`; unos 10 s). Los tiempos de `captions` van en segundos desde el inicio de la toma: ajústalos con `events.txt`. Apunta a unos 40 s y menos de 10 MB: si se pasa, sube `crf` (20 dio 8 MB). `background` es la captura del fondo de la intro.
- Los sonidos deben ser wav: convierte mp3 y ogg con ffmpeg.
- Sonido: solo los del producto y los clics. Música solo si el usuario da una pista.
- Mantén los pasos cortos y el ruido inaudible del script: con silencio digital, el codificador AAC de ffmpeg 9.1 se cuelga.

## Portada
Plantilla: `PLANTILLA` en `local.md` (lienzo 4096). El script usa la que esté abierta en Photoshop, o la abre y la cierra sin guardar. Grupos: `Producto` > `Imagen de producto` y `Commercial use banner`; los grupos de personajes de otros productos se quitan con `removeGroups`. Fuente: `DesignerRegular`.
1. Imagen del producto con transparencia: `Director.cs` guarda `cover_panel_k/_w.png`; únelas con `python alpha.py <s>/full cover_panel`.
2. Fondo de color: `python glow.py glow.png 30,95,235 235,35,95 90,45,170` (colores del producto).
3. Copia `cover.config.json`, ajusta rutas y posiciones, y ejecuta `pwsh -File cover.ps1 -cfg <config>`. Con `preview: true` exporta los PNG y cierra el duplicado; cuando se vea bien, `false` guarda también el PSD.
4. Debe decir `plantilla intacta=true`. Mira los dos PNG: título legible en pequeño y nada tapado ni cortado.
- Sube `Cover.png`; la comercial se entrega sin subir.

### Portada animada
Hecha para un asset de avatar: un bucle de unos 12 s (desplegar, caminar, guardar) con cortes a varios ángulos, grabado en Unity con las animaciones reales. El final enlaza con el principio sin salto.
- Si el usuario pide un avatar suyo en la portada, lleva personaje. Comprueba la ropa en cada fotograma antes de guardarlo: los toggles pueden no estar aplicados.
- Salidas: GIF para la miniatura, MP4 de 1080 px y PNG fijo de 2048. Límites del GIF: Jinxxy 10 MB (540 px), Gumroad 5 MB (600 px). Booth solo admite videos de YouTube.
- Marco: la capa `border` de la plantilla, tal cual. Logos arriba: VRCFury a la izquierda, Poiyomi y PC a la derecha. "PC + Quest" solo si hay versión Quest de verdad.
- Título: que no tape el producto y se lea a 250 px. Si no le gusta la fuente, enseña varias puestas sobre la portada, acordes al producto (DaFont, 1001 Fonts) y con la licencia comercial comprobada en el archivo. Pide permiso antes de descargar y guarda la licencia con las fuentes del proyecto.
