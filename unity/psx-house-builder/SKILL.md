---
name: psx-house-builder
description: Diseña y construye casas interiores en Unity URP con el kit modular "PSX Furniture" (Larkmoor) del proyecto PSX Game - muros, suelos, techos, puertas, escaleras, ático, sótano y muebles colocados con un script de editor que además comprueba huecos, puertas bloqueadas y solapes, y saca imágenes. Incluye medidas, pivotes, orientación, materiales PSX y piezas móviles. Usar cuando se pida crear, ampliar, amueblar o corregir una casa, habitación, planta o nivel con estas piezas, asignar sus materiales o texturas, o hacer que sus puertas, cajones y lámparas funcionen.
---

# Casas con el kit PSX Furniture

## Punto de partida
- Proyecto: `PROYECTO`, en `references/local.md`; si no existe, pregunta la ruta y créalo (Unity 6000.3, URP). No es repositorio git: no hay forma de deshacer desde git.
- Kit: `Assets/World/Models/House/Main House/Interior/` → `FBX/01_Building_Kit` (77 piezas) y `FBX/02..07` (105 muebles). Nivel de ejemplo en `Example_Level/`, instanciado en `Assets/Scenes/Main Map.unity`.
- La casa de prueba ya hecha: `Assets/Scenes/Casa Grande.unity` y `Main House/Casa_Grande.prefab` (20x16 m, 4 niveles, 943 piezas). Fue un ensayo para ver si era posible; no la sobrescribas sin permiso.
- **No tocar `Main Map.unity`** salvo que el usuario lo pida. Construye en escena y prefab nuevos.

Antes de diseñar, acuerda con el usuario lo que cambie el resultado: tamaño, plantas, habitaciones, y si va en escena propia o dentro de `Main Map`.

## Archivos de la skill
- `templates/PsxHouseBuilder.cs`: constructor completo y probado, con la Casa Grande como ejemplo. Parte de él.
- `references/medidas-kit.txt`: límites reales de cada pieza en Unity (min/max respecto al pivote) y posición de sus piezas hijas. Primera columna = carpeta.
- `references/README-pack.md`: guía del autor. Usa ejes de Blender/glTF; **para Unity manda lo de abajo**.
- `references/asset_manifest.json`: `stands_on` y `moving_parts` de cada modelo.

## Reglas del kit (en ejes de Unity, comprobadas)
- Cuadrícula de 2 m, con piezas `_1m` de ajuste. Muro 2.60 m; **planta cada 2.80 m**: niveles en y = -2.8, 0, 2.8, 5.6.
- **Pivote:** los muros se extienden 2 m hacia **-X local** desde el pivote y miran a **+Z local**, centrados en la línea de cuadrícula. Suelos y techos ocupan de (-2,-2) a (0,0) en XZ. Con yaw 0 el pivote es la esquina de X y Z **máximas**.

| Mira a | yaw | El muro ocupa desde el pivote |
|---|---|---|
| +Z | 0 | x-2 .. x |
| -Z | 180 | x .. x+2 |
| +X | 90 | z .. z+2 |
| -X | -90 | z-2 .. z |

- Suelo en la altura del nivel; techo en nivel + 2.6. Las piezas `floor/ceiling_*_1m` miden 1 m en X y 2 m en Z.
- `corner_post_*` en toda esquina o cruce en T (y - 0.01). La plantilla los coloca sola.
- **Puertas:** hueco 0.90 x 2.05 centrado a 1 m del pivote. La puerta usa la rotación del muro, desplazada 0.556 m hacia -X local. La hoja es el primer hijo, con pivote en la bisagra; abre hacia +Z del muro girando **+100° en Y** en Unity (el manifiesto dice -100 porque es glTF).
- **Ventanas:** cortina en el centro del hueco, a 0.06 m de la línea. `window_boards` usa el mismo pivote y rotación que el muro.
- **Muebles:** el frente es +Z local; la espalda va a unos 7-8 cm de la línea del muro. Cuadros, estantes y apliques, a **5.2 cm**.

### Acabados
- `wall_<estilo>`: mismo acabado por ambas caras. Estilos: `lounge`, `panelled`, `bedroom`, `scullery`, `cellar`, `partition`.
- `partition_<lounge|bedroom|scullery>_panelled`: habitación por el frente (+Z), paneles de pasillo por detrás.
- **Dos acabados sin partition** (p. ej. baño y dormitorio): dos muros espalda con espalda, cada uno desplazado 0.07 m hacia su habitación (`DblX`/`DblZ`). Suma entonces 7 cm a la separación de muebles y cuadros de esa pared.
- Suelos: `lounge` (alfombra), `oak`, `quarry` (cocina/baño), `flagstone` (lavadero/sótano), `bedroom`.

### Escaleras y huecos
- `stairs_oak`, `stairs_banister`, `stairs_cupboard`: mismo pivote; 4 m de largo x 1 m; suben hacia -X local; el lado abierto es -Z local. Desplázalas 0.01 m contra el muro y en el sentido de subida para evitar parpadeo.
- Pegar la escalera a una pared decide el sentido de subida (no hay versión espejo). Subiendo hacia +Z (yaw 90) va contra el muro **este**; subiendo hacia -Z (yaw -90), contra el muro **oeste**.
- Deja al menos 1 m libre arriba y abajo. Al pie de `stairs_cellar` hace falta suelo de sótano más allá del hueco.
- El hueco (1 x 4 m) se deja sin suelo arriba y sin techo abajo, rellenando con piezas de 1 m. Bordes con `landing_edge_*`, de frente al hueco (a unos 5-10 cm si hay muro), y barandillas `banister_landing_*` + `banister_newel`.
- **Ático:** franja de 4 m con cumbrera central. `attic_slope_2m` yaw 0 en el borde de z alta y yaw 180 en el de z baja; `attic_ridge_2m` a nivel + 2.6; en cada extremo dos `attic_gable_*` enfrentados.
- **Trampilla:** `ceiling_house_2m_hatch` y `floor_oak_2m_hatch` en la misma celda, que debe ser la de z alta de la franja; `ladder_attic` en pivote de celda + (-0.85, 0, -0.6). Que no tape una puerta.

### Límites del kit
- No hay fachada ni tejado general: por fuera se ve papel pintado. `wall_lounge_fireplace` sobresale 0.41 m por detrás: ponla en un muro exterior.
- En `Main House/` hay un `victorian house15.obj` con su textura, ajeno al kit y **sin revisar**. Podría ser el exterior: pregunta al usuario y mide sus dimensiones antes de fijar la planta.
- Los FBX no traen colliders ni luces. La plantilla añade ambos.

## Materiales
- Ya están hechos (191 en `Interior/Materials/`) y asignados por remap en la importación de cada FBX: basta instanciar el modelo.
- `M_x` ↔ `T_x`; los sufijos `_Glow` y `_Clear` se ignoran. 184 usan `Assets/Shaders PSX/Shaders/URP_PSX_PBR_Master.shadergraph`.
- Usan `URP_PSX_PBR_Master_with_transparency`: `M_GlassDirty`, `M_GlassDirty_Clear`, `M_GlassDirty_Dark`, `M_StainedGlass`, `M_Cane`, `M_CutPike`, `M_FlameSmall`.
- Referencias del shader: textura base `Texture2D_4450AB74`, affine `Boolean_85059BBE`, jitter `Boolean_43476D73` y su resolución `Vector1_B2CC132F` (256), precisión de color `Boolean_3F1A8DAB` / `Vector1_E8746023` (50), camera clipping `Boolean_D258FF8E`, pixelación `Boolean_193028D2` (apagada), especular `Boolean_7165A49C` (apagado), smoothness `Vector1_6F288C5B` (0), IsLit `Boolean_8BBF99CD`, `_Brightness` (0.2, solo opaco), `_Alpha_Multiplier` / `_Alpha_Clipping` (solo transparente), `_Enable_Emission`, `_Emission_Strenght` (así escrito), `_Emission_Color`, `_Emission_Map`.
- Texturas: Point y sin compresión (ya aplicado a las 293).

## Cómo construir
1. Dibuja la planta en coordenadas (múltiplos de 2 m, origen en 0,0) y anota puertas, ventanas, escalera y hueco **antes** de amueblar.
2. Copia la plantilla a `Assets/Editor/PsxHouseBuilder.cs`. Cambia `ScenePath`, `PrefabPath`, `Build()`, `FurnishGround()`, `FurnishUpper()`, y en `Check()`/`Shots()` los rectángulos, puntos de prueba, recorridos de escalera y cámaras. El bucle de los postes supone los niveles en el orden baja, alta, ático, sótano.
3. Crea `Library/psx_house.trigger` (con el texto `overwrite` solo si el usuario acepta reemplazar una salida existente). Al enfocar Unity, compila y se ejecuta sola; no corre en Play Mode.
   Desde PowerShell: `(New-Object -ComObject WScript.Shell).AppActivate(<PID de Unity del proyecto>)`. Busca el PID con `Get-Process Unity | select Id,MainWindowTitle`; no muestres la línea de comandos, contiene un token.
4. Espera a `END` en `Library/psx_house.txt` y lee el informe. Si no aparece, busca `error CS` en `%LOCALAPPDATA%\Unity\Editor\Editor.log`.
5. Mira `Library/psx_house_plan{0,1,3}.png` y `psx_house_eye.png`, corrige y repite con `overwrite` (es tu propia salida).
6. Al terminar borra `Assets/Editor/PsxHouseBuilder.cs` y su `.meta`, y los `Library/psx_house*`.

Funciones: `Level` (nivel), `Fill` (suelos/techos; devuelve `""` para hueco o `nombre_1m@` para media celda en la mitad de x baja), `WX`/`WZ` (muro suelto, con puerta opcional), `RowX`/`RowZ` (fila), `DblX`/`DblZ` (muro doble), `P` (pieza libre), `F` (mueble por coordenadas), `A` (mueble contra pared; `side` = hacia dónde mira: N +Z, S -Z, E +X, W -X), `Lamp` (luz).

### Leer el informe
- `NO FLOOR` en la celda de la trampilla del ático: esperado (2 puntos). Cualquier otro hueco es un error.
- `wall leaks` y `blocked` deben ser 0. Causas típicas: silla o hoja abierta delante de un paso.
- `OVERLAP` compara cajas, no mallas: `fire_irons` con `fireplace_mantel` y el teléfono con `telephone_bench` son correctos.
- Las lámparas cuelgan hasta 1.82 m: la plantilla solo da collider a la losa del techo para que no choque la cabeza.

### Trampas ya encontradas
- El efecto CRT entrelazado mezcla fotogramas: renderiza cada toma 4 veces.
- El shader falla con cámara ortográfica: usa planta en perspectiva, ocultando `ceiling_*` y los demás niveles.
- Los recorridos de `Physics` ven también las otras escenas abiertas: filtra por `scene`.
- Luces puntuales sin sombras: atraviesan paredes. Activar sombras en todas cuesta rendimiento.
- Niebla: el pack sugiere 4-20 m; el usuario prefirió dejar **22 m** en la Casa Grande.

## Interactividad (sin hacer todavía)
- 122 piezas móviles son hijos con el pivote en su eje. En `asset_manifest.json`: `open_deg`+`axis` gira, `slide` desliza en metros, `spin` da vueltas. Al pasar a Unity, invierte el signo de los giros en Y (comprobado con las puertas); en otros ejes o en deslizamientos en X, pruébalo antes de aplicarlo en masa.
- Lámparas: `x` y `x_lit` comparten tamaño y origen; se alternan activando uno u otro.
- Sistema del proyecto: `Interactor` (jugador) lanza un rayo de 3 m y busca `IInteractable` **en el mismo objeto que el collider**, así que en una puerta el componente va en la hoja (`*_Leaf`), no en la raíz. `InteractableObject` ejecuta un `InteractionGraphSO`: `ParameterDriver` alterna un bool de un `Animator`, `ItemRequirement` pide un objeto, y hay nodos de estado, bloqueo y audio. Ejemplos en `Assets/Scripts/Interaction/Nodes/` (`InteractionGraph_door (1).asset`). Lee el código actual antes de usarlo.
- El jugador usa `CharacterController`. `ladder_attic` tiene collider, pero hace falta mecánica de trepar. No se ha recorrido ninguna casa en Play.

## Licencia
Uso comercial permitido sin atribución; prohibido revender o redistribuir los modelos o texturas sueltos. Las copias de `references/` son para uso local.
