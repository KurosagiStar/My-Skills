---
name: vrchat-avatar-toggles
description: Añade o arregla toggles en avatares de VRChat (SDK3, Unity) - ropa, accesorios, props, audios o música - y conjuntos de outfits con o sin piezas individuales, creando GameObjects, animaciones, capa FX, parámetro y menú/submenú con un script de editor, y probándolos en Play Mode con Gesture Manager. También armas nuevas montadas sobre el sistema de otra, cambios de material, efectos temporizados, poses en la capa Action, activación por gestos de mano, iconos del menú, versiones izquierda/derecha de clips y máscaras, y assets con locomotion propia o versión Quest. Usar cuando se pida crear toggles, menús de ropa u outfits, submenús, parámetros o capas FX en un avatar de VRChat, cuando un toggle no funciona o una animación no activa un objeto, o cuando la cadera, los pies o la cámara se comportan mal con una animación.
---

# Toggles en avatares de VRChat

## Regla principal
No des el trabajo por terminado revisando archivos. VRCFury y NDMF/Modular Avatar regeneran el FX al entrar en Play Mode, y un toggle correcto en disco puede fallar ahí. Prueba siempre con `templates/ToggleTest.cs`; si no puedes, dilo claramente.

## 1. Inspeccionar
- Escena abierta: `Library/LastSceneManagerSetup.txt`. Unity abierto con este proyecto: `Get-Process Unity | select Id,MainWindowTitle` (puede haber varios).
- En el `.unity`, busca `expressionsMenu:`, `expressionParameters:` y `customExpressions` para saber qué assets usa el avatar. Puede haber varios avatares en la escena; no los confundas.
- Lee el menú, los parámetros y el FX. Imita sus convenciones: nombres, Write Defaults, carpetas.
- Límites: 8 controles por menú y 256 bits sincronizados (Int/Float 8, Bool 1).

## 2. Diseñar
- Opciones excluyentes: un solo Int (0 = apagado, 1..N). Un único on/off independiente: Bool.
- Int en el menú: controles Toggle con el mismo parámetro y distinto `value`. Pulsar el activo vuelve a 0.
- `saved`: sí para ropa; no para música, o sonará sola al cambiar de mundo. `networkSynced`: sí si los demás deben verlo u oírlo.
- Cada clip escribe el estado de TODOS los objetos del grupo.

### Outfits: pregunta siempre antes de crear
Primero inspecciona las mallas de cada ropa y agrúpalas en conjuntos y piezas (torso, pantalón, zapatos, guantes, accesorios). Después pregunta al usuario con AskUserQuestion, nombrando los conjuntos y piezas que encontraste, salvo que ya lo haya dicho:

1. **Tipo de toggle**
   - **Solo conjuntos:** se elige una ropa completa. Menú simple y 8 bits en total.
   - **Conjuntos + piezas:** además, cada conjunto tiene un submenú para quitar o poner sus partes. Más control, más capas y 1 bit por pieza.
2. **Solo si hace falta:** qué ropa va por defecto, si alguna pieza se comparte entre conjuntos, y si al cambiar de conjunto las piezas se recuerdan o vuelven a estar todas puestas (por defecto: se recuerdan).

Si una ropa es una única malla, sus piezas no se pueden separar con toggles de objeto: dilo antes de ofrecerlo (habría que separarla en Blender o usar blendshapes o materiales que ya existan). Excepción: si la pieza es una isla suelta de la malla, se separa con un script (ver «Separar una pieza de una malla»).

Si el usuario quiere combinar piezas de conjuntos distintos (chaqueta de uno con pantalón de otro), es otro diseño: un Int por categoría (torso, pantalón, zapatos), 8 bits cada uno.

**Solo conjuntos**
- Un Int `Outfits` guardado y sincronizado; 0 = ropa por defecto. Una capa FX con un estado por conjunto.
- Cada clip escribe TODAS las mallas de todos los conjuntos, más lo que cambie en el cuerpo: blendshapes de encoger, slots de material, pelo o accesorios incompatibles.
- Menú: `Outfits` > un Toggle por conjunto. El de la ropa por defecto usa valor 0.

**Conjuntos + piezas**
- El mismo Int, más un Bool guardado por pieza (`Outfit/Suit/Jacket`), con valor por defecto 1 (puesta).
- Que cada malla la escriba una sola capa. Las mallas con toggle propio salen de la capa de conjuntos y tienen su capa de dos estados:
  - Visible: `Outfits Equals n` Y `pieza If`.
  - Oculta: dos transiciones, `Outfits NotEqual n` y `pieza IfNot`.
  - Pieza compartida por varios conjuntos: una transición a Visible por conjunto; para ocultarla por conjunto, una sola transición con todos los `NotEqual`.
- Si quitar una pieza deja ver piel, el blendshape de encoger o el material del cuerpo debe seguir a esa pieza, no al conjunto. Comprueba que hay cuerpo debajo; si no lo hay, avisa.
- Volver a poner todo al cambiar de conjunto: `VRCAvatarParameterDriver` con `localOnly` en el estado de cada conjunto. No lo pongas si se deben recordar: también se ejecutaría al cargar el avatar.
- Menú: `Outfits` > un submenú por conjunto, con `Poner conjunto` (el Int) y un Toggle por pieza. Accesorios comunes a todos, en un submenú aparte (`Acc`).
- Presupuesto: 8 bits + 1 por pieza, y 8 controles por submenú. Cuéntalo antes de crear.

`ToggleSetup.cs` sirve para "solo conjuntos" si cada uno es un objeto; si un conjunto son varias mallas, o para piezas, hay que adaptarla.

**Pruebas de outfits:** cada conjunto; en cada uno, todas las piezas puestas, cada una quitada y todas quitadas; cambiar de conjunto con piezas quitadas y volver. Comprueba que nunca quedan mallas de dos conjuntos a la vez.

## 3. Crear
Con Unity abierto no edites a mano la escena ni el FX: se pisarían con lo que hay en memoria.
1. Copia de seguridad en el scratchpad de la escena, FX, menú, parámetros y `.meta` afectados.
2. Copia `templates/ToggleSetup.cs` a `Assets/ToggleSetup.cs` y edita el bloque CONFIG. Primero con `DryRun = true`, que solo valida. Después vuelve a copiarlo con `false`.
3. Unity compila al recibir el foco: `(New-Object -ComObject WScript.Shell).AppActivate(<pid>)`. Un solo foco a veces no basta: repítelo cada ~10 s mientras esperas. Si el usuario está en otra ventana, Windows puede no darle el foco: con computer-use, `Assets > Refresh` en segundo plano funciona. Si sigue sin haber resultado, pide al usuario que haga clic en Unity.
4. Espera `Temp/toggle_setup_result.txt` en la raíz del proyecto (borra antes el anterior). Si no aparece, busca `error CS` en `%LOCALAPPDATA%\Unity\Editor\Editor.log`.

El script se borra a sí mismo. Eso deja un `error CS2001 ... could not be found` pasajero en el log; confirma que después hay un `Tundra build success`.

La plantilla crea opciones con Int, solo guarda la escena si no tenía cambios pendientes, y se detiene si el parámetro, la capa o el submenú ya existen.

Lo que la plantilla no cubre (material, Action, gestos, iconos) se hace con otro script de un solo uso igual: `[InitializeOnLoad]` + `delayCall`, comprobar antes que nada existe ya, escribir el resultado en `Temp/` y borrarse. Si la escena tiene cambios del usuario sin guardar (`scene.isDirty`), no la guardes: pídele Ctrl + S. Después haz `diff` con la copia: solo debería haber líneas añadidas o las que querías cambiar (los `m_Controller` que pasan de 9100000 a 0 son inofensivos).

Los menús, parámetros y FX suelen estar compartidos entre varios avatares de la escena; avisa de a cuáles afecta.

### Curvas de m_IsActive
Usa `EditorCurveBinding.FloatCurve` con tangentes `Constant`. No uses `EditorCurveBinding.DiscreteCurve`: con ella los toggles fallaron en un proyecto con VRCFury y con FloatCurve funcionaron. La causa exacta no se demostró: `SampleAnimation`, el preview y el FX sin procesar iban bien con ambas, así que esas pruebas no detectan el fallo.

### Audio
- `loadInBackground = true` en el AudioImporter; el SDK lo pide.
- GameObject apagado, con `playOnAwake`, `loop` si es música, `spatialBlend = 1` y `VRCSpatialAudioSource` (Gain y Far moderados) con `EnableSpatialization = false`. **Nunca actives la espacialización**, tampoco en props o assets que no sean toggles: se oye muy bajo y el usuario no la quiere. Compruébalo en el prefab final (`grep "EnableSpatialization: 1"`).
- Avisa del peso: canciones largas con Quality 100 % aumentan mucho la descarga; 50-70 % suele bastar.

### Cambio de material
`EditorCurveBinding.PPtrCurve("Body", typeof(SkinnedMeshRenderer), "m_Materials.Array.data[2]")` con `SetObjectReferenceCurve`, y un clip para el material normal y otro para el nuevo. Comprueba qué slots animan ya las ropas para no pisarlos.

### Añadir o sustituir una malla en un avatar que ya tiene toggles
1. **Revisa la malla importada:** huesos sin asignar (`bones` nulos), `rootBone`, mismo `subMeshCount` que la original y blendshapes. Si un FBX reexportado pierde un blendshape, las curvas que lo animan dejan de hacer nada sin avisar: compara las curvas `blendShape.*` de los clips con los de la malla.
2. **Material igual que otra malla:** copia `sharedMaterials`, pero el orden de las submallas puede ser distinto; pide al usuario que lo mire.
3. **Busca primero si el FX ya distingue el caso** (p. ej. un estado por ropa con y sin camiseta). Si existe, edita solo sus clips y no toques las condiciones.
4. **Escribe las dos mallas en cada clip afectado,** una a 1 y la otra a 0, y apaga la nueva en los demás clips del grupo.
5. **Deja la nueva desactivada en la escena.**
6. **Añádela a todos los clips que ocultan el cuerpo** (`m_Enabled` en teletransportes, invisibilidad, etc.), copiando la curva de la malla a la que acompaña. Si no, se queda flotando a la vista. Lista las mallas del avatar que no aparecen en esos clips para encontrar las que falten.
7. **Prueba:** el cambio en ambos sentidos, el resto de ropas y el efecto de ocultar con la malla nueva puesta.

### Separar una pieza de una malla
- Si la pieza no comparte vértices con el resto, sepárala con un script de Unity: agrupa los vértices en islas (triángulos + vértices en la misma posición), elige las de la pieza por posición y comprueba que los triángulos de las dos mallas suman los de la original. Conserva las submallas del cuerpo, para que sus materiales no se muevan.
- Mira qué queda debajo: donde estaba la pieza puede haber un hueco.
- **Malla vieja en pantalla:** al sustituir una malla ya guardada con `EditorUtility.CopySerialized`, Unity puede seguir dibujando la anterior aunque los datos estén bien; reimportar o llamar solo a `UploadMeshData` no bastó. Rellena la misma malla: `Clear()`, vértices, demás canales, triángulos y `UploadMeshData(false)`. Compruébalo con una captura, no con el registro.

### Arma nueva sobre el sistema de otra
Si el avatar ya tiene un arma que funciona (disparo, cargador, poses de mano), duplica su sistema en una carpeta propia y no toques la original.
1. **Modelo:** separa las piezas (cuerpo, corredera, gatillo, martillo, cargador, balas) y compara medidas y orientación con el arma base. Guarda la licencia junto al asset y di si exige crédito.
2. **Mallas:** pasa cada pieza al espacio local de la pieza equivalente (`base.worldToLocalMatrix * nueva.localToWorldMatrix`, con determinante positivo). Con los mismos pivotes y nombres, los clips, constraints y contacts sirven sin cambios.
3. **Copia la instancia de la escena,** no el prefab: ahí está el ajuste hecho para ese avatar. Copia los controllers, el menú y los parámetros, y renombra el parámetro también en las condiciones.
4. **Rutas que no se ven en los clips:** `SourcePath` de `VRCAnimatorPlayAudio` empieza por el nombre de la raíz del prefab. En el FullController de VRCFury cambia controllers, menú, parámetros y `globalParams`; deja global solo el toggle, para que balas y cargador no se mezclen con los de la otra arma.
5. **Material:** en una copia de un Poiyomi bloqueado, desbloquéala antes de cambiar texturas. De glTF a máscara de Poiyomi: metal (B) → R y rugosidad (G) invertida → G.
6. **Efectos:** mueve fogonazo, bala y trazador si el cañón cambia de largo.
7. **Dos armas en la misma mano:** una capa FX con un estado por arma y un `VRCAvatarParameterDriver` `localOnly` que apaga la otra.
8. **Ocultarla:** añade sus mallas a los clips de teletransporte e invisibilidad (paso 6 de la sección anterior).
9. **Prueba:** sacar, disparar, vaciar, recargar, volver a disparar, cambiar de arma en los dos sentidos y ocultar. Haz fotos del agarre y avisa de que la inclinación fina se ajusta a mano: un cañón largo la hace más visible.

### Accesorios de un arma (supresor, linterna, láser)
- Un Bool por accesorio, colgado del arma para que se oculte con ella. Supresor guardado; linterna y láser sin guardar y apagados al empezar. Si el FX del arma va por VRCFury, añade los parámetros a `globalParams`.
- **Supresor:** sus dos clips mueven también el fogonazo y el humo a la punta que toque. Pregunta si el disparo debe sonar distinto; hace falta otro audio.
- **Linterna:** `Light` Spot sin sombras y un disco emisivo en la lente. Es una luz en tiempo real: cuenta para el rendimiento, avísalo. Empieza con intensidad baja (0,8 con alcance 12; con 2 quemaba una pared cercana).
- **Láser:** `VRCRaycast` (`VRC.SDK3.Avatars.Components`) mueve un transform hasta el impacto. Usa `HitWorldsAndPlayers` y, si no hay impacto, `SnapToEnd`. El haz es un `SkinnedMeshRenderer` con un hueso en el emisor y otro en el punto, con `localBounds` que cubra toda la distancia para que no desaparezca. Funciona en Play Mode; falta confirmarlo en VRChat y sobre otros jugadores.
- **Al ocultar el avatar:** anima `m_Enabled` de cada malla nueva (lente, punto, haz) y también de la `Light`; si no, la luz sigue encendida.
- **Prueba:** cada uno en los dos sentidos, láser con y sin pared delante, guardar el arma, cambiar a otra y teletransporte. Haz capturas con y sin supresor, también disparando.

### Transiciones
- Una transición sin condiciones ni Exit Time no se ejecuta nunca. Revísalo si una capa hecha por el usuario "no hace nada".
- Desde Any State, `canTransitionToSelf = false`, o el estado se reinicia sin parar.
- Condiciones OR = varias transiciones; dentro de una transición son AND.
- `If`/`IfNot` para Bool, `Equals`/`NotEqual` solo para Int. Comprueba el tipo del parámetro en ese controlador.

### Prefabs de efectos de otro avatar
- Sus clips suelen animar mallas que aquí no existen. Crea clips nuevos con las curvas del efecto y aplica la curva de una de esas mallas (`m_Enabled`) a las del avatar. No toques los originales.
- Revisa el alcance antes de usarlos: efectos de pantalla en esferas o cubos enormes y audio con Far/Gain/VolumetricRadius exagerados molestan a todo el mundo. Pregunta y redúcelo en la instancia y en una copia del material. En shaders con `Cull Front`, el volumen debe ser mayor que el Max Range para que no se vea desde fuera.
- Deja el objeto apagado en la escena y añade un clip "idle" que lo apague todo.

### Partículas, trails y golpes
- **Golpes con contacts:** el toggle va como condición (Bool) en la transición que dispara el golpe, no apagando los objetos. Pregunta si empieza encendido o apagado.
- **Partícula descentrada con el pivote bien:** mira `startSpeed` y la forma de emisión, también en el sistema padre si emite por sub-emitters. Un padre invisible con velocidad desplaza a los hijos. Mide la distancia al centro en Play Mode.
- **Sonidos:** no puedes oírlos. Si el archivo trae varias tomas, usa una con la cola limpia. Compara el volumen con otro sonido equivalente del avatar. Recorta el silencio inicial, analiza la resonancia si suena metálico y pide al usuario que los escuche.
- **`TrailRenderer`:** permitido en PC (SDK 3.10.6: Excellent 1, Good 2, Medium 4, Poor 8). En móvil el límite es 1 y ya cuenta como Poor. Solo se ve en movimiento; apágalo durante teletransportes para que no deje una raya.
- **Trail o efecto en la cara que tapa la vista de quien lleva el avatar:** suele ser Head Chop. VRChat encoge Head en primera persona y un `TrailRenderer` que cuelgue de Head salta entre su sitio y el cuello, dibujando un zigzag (U hacia abajo) delante de la cara.
  - **Arreglo:** no lo cuelgues de Head (tampoco con ArmatureLink). Déjalo en la raíz con un `VRCParentConstraint` a Head y offset cero: el contenedor en la pose de Head y los emisores como hijos, para que respeten la escala del avatar.
  - **Además:** un shader que se desvanezca cerca de la cámara (invisible a menos de 0,4 m, completo desde 1 m). No hace falta ocultarlo solo a quien lo lleva con `IsLocal`; eso también lo esconde en Play y parece roto.
  - **Reprodúcelo antes de arreglar:** cámara en el View Position, avatar en movimiento (adelante, atrás, de lado, girando) y píxeles tapados. Unity no aplica Head Chop: imítalo encogiendo Head solo durante `cam.Render()`, en una pasada aparte, porque afecta a todos los trails que cuelguen de Head. Usa `yield return null`; `WaitForEndOfFrame` no llega si la pestaña Game no se ve. Falta confirmarlo en VRChat.
- **Contacts con dedos:** las etiquetas estándar son `HandL`, `FingerL`, `FingerIndexL`, etc. (y `R`). Para aceptar mano o dedos, pon las dos en `collisionTags`.
- **Subir un audio un X %:** el volumen de `AudioSource` acaba en 1; el resto va en `Gain` de `VRCSpatialAudioSource` (dB, `20*log10(factor)`), con máximo 10 en avatares.
- **Volumen regulable en el menú:** control `RadialPuppet` con un Float (8 bits, valor inicial 1) en `subParameters`. Una capa FX con un estado que usa ese Float como Motion Time (`timeParameter`), y un clip con `m_Volume` de todos los audios de 0 a 1 con curva x² (tangentes 0 y 2), para que suba de forma natural. Aquí las tangentes no son `Constant`. El 100 % es el volumen original: para que pueda subir más, hay que aumentar `Gain`. Comprueba que ningún otro clip anime `m_Volume`.

### Efectos que bajan los FPS (disparos, impactos)
- Sospechosos: módulo `Lights` de las partículas (una luz en tiempo real por partícula; cada una redibuja lo que alcanza) y shaders con `GrabPass` (distorsión, efectos de pantalla).
- Mide antes de cambiar: efecto completo, sin luces, sin GrabPass y sin nada, con varias copias del avatar cerca y una pared si hay impacto. En un caso, las luces eran unos dos tercios del coste (de +19 % a +2 % al dejar una luz y quitar la distorsión).
- Al quitar un sistema, borra también su entrada en los sub-emitters del padre. Al quitar luces, desactiva el módulo y vacía su referencia `light`.
- Si el cambio va en el prefab, afecta a todos los avatares que lo usan: dilo. Los números son de Unity en ese PC, no de VRChat.

### Poses en la capa Action (invisible, emotes)
- Si el avatar usa la Action por defecto, copia `vrc_AvatarV3ActionLayer.controller` del SDK, añade ahí los estados y asígnala con `isDefault = false`. Así se conservan emotes y AFK.
- Al entrar: `VRCPlayableLayerControl` Action a 1 y `VRCAnimatorTrackingControl` en Animation. Al salir: peso 0 y Tracking. Write Defaults como el resto de esa capa (off).
- Añade la transición de entrada en todos los estados existentes, no en Any State, que volvería a dispararse desde la propia pose.
- **No dejes el avatar sin nada visible.** Con `CullUpdateTransforms`, Unity deja de escribir los huesos si ninguna malla se ve: con el cuerpo bajo el suelo o todas las mallas apagadas, el avatar no vuelve a aparecer. Añade una malla ancla siempre activa, hija de la raíz (no de un hueso): un `MeshRenderer` con un triángulo degenerado, `mesh.bounds` de unos 2,4 m centrado en el cuerpo y sin sombras. No la incluyas entre las mallas que se apagan.
- Gesture Manager fuerza `AlwaysAnimate` y esconde este fallo. `SequenceTest.cs` vuelve a poner `CullUpdateTransforms`; prueba así cualquier efecto que oculte o mueva todo el cuerpo.

### Locomotion propia, cuerpo elevado o versión Quest
Lee [references/locomotion.md](references/locomotion.md): capas, seguimiento, convivencia con GoGo Loco, herramienta de ajuste y límites de Quest.

### Gestos de mano
`GestureLeft`/`GestureRight` (Int): 0 neutro, 1 puño, 2 abierta, 3 señalar, 4 victoria, 5 rock and roll, 6 pistola, 7 pulgar arriba.
- Pregunta o deja claro si es "mantener" o "alternar".
- Alternar: capa propia de 4 estados (Apagado → Encendiendo → Encendido → Apagando), esperando a que se suelte el gesto antes de aceptar otro. Encendiendo y Apagando escriben un Bool con `VRCAvatarParameterDriver` `localOnly`. Ese Bool, sincronizado y sin guardar, es el que leen FX y Action; si cada capa cuenta gestos por su lado, se pueden desincronizar.
- El toggle del menú solo da permiso: puede guardarse sin que el avatar entre ya activado a un mundo.

**Cambiar la pose de un gesto**
- Si la capa Gesture es la de por defecto, copia `vrc_AvatarV3HandsLayer` del SDK, cambia solo el clip de ese gesto en las dos manos y asigna la copia con `isDefault = false`. No edites la del SDK.
- Mira antes qué efectos usan ya ese gesto. Al buscar una pose en otro avatar, lee su controller: puede estar en otro gesto del que recuerda el usuario.
- Agarrar un objeto con una pose: ajusta dedos y objeto sobre una copia temporal, con imágenes desde varios ángulos. Avisa de que el retoque fino suele ser manual.

### Parámetros locales entre capas
Un parámetro que solo existe en el FX (p. ej. balas) puede usarse en Gesture si se declara allí con el mismo nombre, tipo y valor por defecto. Funcionó con drivers en Gesture Manager; en VRChat la documentación oficial no lo deja claro, así que dilo.

### Izquierda / derecha
- Máscara humanoide: `m_Mask` son 13 enteros (Root, Body, Head, LeftLeg, RightLeg, LeftArm, RightArm, LeftFingers, RightFingers, LeftFootIK, RightFootIK, LeftHandIK, RightHandIK). Intercambia los pares.
- Clip de dedos: cambia `RightHand.` por `LeftHand.` con los mismos valores; los músculos ya son simétricos. En `m_ClipBindingConstant`, los dedos derechos son 117-136 y los izquierdos 97-116.
- Comprueba que el estado use el clip del mismo lado que su máscara; si no, no mueve nada.

### Iconos del menú
PNG 256×256 con transparencia, dibujado a 2048 y reducido. Importar con `alphaIsTransparency`, sin mipmaps, Clamp, máx. 256, CompressedHQ. Míralo también a ~72 px sobre fondo oscuro: símbolos simples, sin texto pequeño, y borde claro si es negro.

## 4. Probar en Play Mode
Avisa de que Unity entrará unos segundos en Play Mode. Copia `templates/ToggleTest.cs` a `Assets/ToggleTest.cs`, edita CONFIG y espera `Temp/toggle_test_result.txt`. Necesita Gesture Manager en la escena. Cambia el parámetro directamente, no pulsa los botones del menú: revisa el menú aparte. Comprueba también el valor al cargar. Si cambias el valor por defecto de un parámetro guardado en un avatar ya subido, VRChat puede recordar el anterior: apagarlo una vez o Reset Avatar.
Puede tardar 2-3 minutos: Unity avanza despacio sin foco y VRCFury reconstruye el avatar. Si no hay resultado, mira si `Editor.log` sigue creciendo antes de darlo por colgado, y no borres el script a mitad.
Para efectos temporizados, gestos, poses o varios parámetros usa `templates/SequenceTest.cs`: ejecuta una lista de (parámetro, valor, segundos) y registra cada cambio de mallas visibles, altura de cadera, objetos, parámetros y músculos. Resultado en `Temp/sequence_test_result.txt`. Un paso `("@nombre", valor, segundos)` llama a `Act()`, para mover contacts, hacer fotos o mirar lo que un parámetro no cubre. Incluye los casos raros: encender y apagar muy rápido, apagar a mitad, activar durante un emote y cambiar de ropa mientras está activo.

**Contacts en Play Mode:** mueve el receptor hasta el emisor, no al revés; los emisores de manos y dedos los crea el SDK. VRCFury renombra objetos (`[VF###] ...`), así que busca el receptor por el sufijo de su parámetro. Para probar solo dedos, destruye antes los emisores de la mano en Play. Esto comprueba la lógica, no si el gesto es cómodo en VR.

En el resultado, `1` es activo, `0` apagado y `*` audio sonando.

## 5. Si un toggle no funciona
Compara el clip con otro del avatar que sí funcione (`diff` de los `.anim`), comprueba que las rutas coinciden con la jerarquía desde la raíz del avatar y ejecuta la prueba en Play Mode. No anuncies una causa hasta reproducir el fallo; si no se reproduce, dilo.

## Informe final
Unity puede volver a guardar archivos ajenos al entrar en Play Mode (p. ej. menús de props): míralo con `find -newermt` y dilo. Lo que no se ve en Gesture Manager: guardado entre mundos, cómo lo ven otros, cámara y seguimiento en VR.

Tabla de valores y objetos, qué se probó y qué no, y si la escena quedó sin guardar.

## Skills relacionadas
- Si el objeto lleva fuego, humo, chispas u otros efectos: `vrchat-effects`.
- Si se va a vender o subir a Jinxxy: `jinxxy-product`.
