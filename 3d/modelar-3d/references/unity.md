# Pasar un modelo a Unity o VRChat

Aprendido con un prop mecánico articulado para avatar (patas y mochila). La malla se pasó con un archivo propio leído por un script de Unity; el camino por FBX sigue sin probarse de principio a fin.

- **Tamaño:** mide el hueco real en el avatar. El primer accesorio de espalda salió demasiado grande: empieza compacto y liso.
- **Si algo se guarda dentro de otra pieza,** modela el contenedor con las piezas plegadas delante y compruébalo cerrado, abriéndose y abierto.
- **Concepto a medias:** si el usuario va a dibujar encima, dale una captura limpia desde ese ángulo.
- **Mapas:** color, normales, AO, rugosidad, metálico y emisión. La rugosidad uniforme parece plástico: mezcla manchas de uso grandes, huellas medias y grano fino.
- **Una máscara para Standard y Poiyomi:** R metálico, G AO, A suavidad (rugosidad invertida). En Poiyomi, canales de Mochie: metálico 0, rugosidad 3, máscara de reflejos 1; y AO en el canal G.
- **Júzgalo en Unity con el shader final,** no en el render de Blender.
- **Poiyomi:** entrega el material sin bloquear. Se bloquea solo al subir el avatar.
- **Un material y un atlas** para todo el prop.
- **Versión Quest:** otra malla de 10.000 triángulos o menos con el detalle en la textura, mismos huesos y nombres, y shader `Toon Standard` de VRChat. Compara las dos lado a lado.
- **Memoria:** mira la RAM libre antes de hornear con Unity abierto. Si falta, pide al usuario que cierre algo; no lo cierres tú.
