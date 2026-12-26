---
name: vrchat-avatar-toggles
description: Añade o arregla toggles en avatares de VRChat (SDK3, Unity) - ropa, accesorios, props, audios o música - creando GameObjects, animaciones, capa FX, parámetro y menú/submenú con un script de editor, y probándolos en Play Mode con Gesture Manager. Usar cuando se pida crear toggles, submenús, parámetros o capas FX en un avatar de VRChat, o cuando un toggle no funciona o una animación no activa un objeto.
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

## 3. Crear
Con Unity abierto no edites a mano la escena ni el FX: se pisarían con lo que hay en memoria.
1. Copia de seguridad en el scratchpad de la escena, FX, menú, parámetros y `.meta` afectados.
2. Copia `templates/ToggleSetup.cs` a `Assets/ToggleSetup.cs` y edita el bloque CONFIG. Primero con `DryRun = true`, que solo valida. Después vuelve a copiarlo con `false`.
3. Unity compila al recibir el foco: `(New-Object -ComObject WScript.Shell).AppActivate(<pid>)`. Puede devolver False; si no aparece resultado, pide al usuario que haga clic en Unity.
4. Espera `Temp/toggle_setup_result.txt` en la raíz del proyecto (borra antes el anterior). Si no aparece, busca `error CS` en `%LOCALAPPDATA%\Unity\Editor\Editor.log`.

El script se borra a sí mismo. Eso deja un `error CS2001 ... could not be found` pasajero en el log; confirma que después hay un `Tundra build success`.

La plantilla crea opciones con Int, solo guarda la escena si no tenía cambios pendientes, y se detiene si el parámetro, la capa o el submenú ya existen.

### Curvas de m_IsActive
Usa `EditorCurveBinding.FloatCurve` con tangentes `Constant`. No uses `EditorCurveBinding.DiscreteCurve`: con ella los toggles fallaron en un proyecto con VRCFury y con FloatCurve funcionaron. La causa exacta no se demostró: `SampleAnimation`, el preview y el FX sin procesar iban bien con ambas, así que esas pruebas no detectan el fallo.

### Audio
- `loadInBackground = true` en el AudioImporter; el SDK lo pide.
- GameObject apagado, con `playOnAwake`, `loop` si es música, `spatialBlend = 1` y `VRCSpatialAudioSource` (Gain y Far moderados).
- Avisa del peso: canciones largas con Quality 100 % aumentan mucho la descarga; 50-70 % suele bastar.

## 4. Probar en Play Mode
Avisa de que Unity entrará unos segundos en Play Mode. Copia `templates/ToggleTest.cs` a `Assets/ToggleTest.cs`, edita CONFIG y espera `Temp/toggle_test_result.txt`. Necesita Gesture Manager en la escena. Cambia el parámetro directamente, no pulsa los botones del menú: revisa el menú aparte.
Puede tardar 2-3 minutos: Unity avanza despacio sin foco y VRCFury reconstruye el avatar. Si no hay resultado, mira si `Editor.log` sigue creciendo antes de darlo por colgado, y no borres el script a mitad.
En el resultado, `1` es activo, `0` apagado y `*` audio sonando.

## 5. Si un toggle no funciona
Compara el clip con otro del avatar que sí funcione (`diff` de los `.anim`), comprueba que las rutas coinciden con la jerarquía desde la raíz del avatar y ejecuta la prueba en Play Mode. No anuncies una causa hasta reproducir el fallo; si no se reproduce, dilo.

## Informe final
Tabla de valores y objetos, qué se probó y qué no, y si la escena quedó sin guardar.
