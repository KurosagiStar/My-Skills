# Assets que mueven el cuerpo entero (locomotion propia, avatar elevado, patas extra)

Aprendido con un asset de patas mecánicas que levanta al avatar (SDK 3.10.x, VRCFury, con y sin GoGo Loco). **Confirmado en VRChat solo en PC de escritorio.** Sin confirmar: VR, trackers y un Quest real. Dilo al entregar.

## Qué va en cada capa
- **Base:** la pose y la altura del cuerpo. VRCFury sustituiría la locomotion del avatar, así que se añade después, sobre una copia del controller que ya tenga (por defecto, GoGo Loco u otro): `IVRCSDKPreprocessAvatarCallback` con `callbackOrder` -1100 (después de VRCFury y antes de que el SDK quite los componentes de editor). Lo que genera el asset para VRCFury va antes: -20000.
- **Locomotion original aparcada:** mientras el asset está activo, todos sus estados pasan a uno propio y sus Any State llevan la condición contraria. Si sigue viva, recupera cadera, pies y vista cada vez que el jugador arranca o para.
- **FX (por VRCFury):** props, sonidos, menú y los `VRCAnimatorTrackingControl` de cadera y pies. VRCFury repite cada 3 s las órdenes de seguimiento que conoce; una añadida después se pierde.
- Las capas de Base que solo calculan parámetros llevan una máscara sin ninguna parte del cuerpo.
- Un parámetro que usan capas añadidas después de VRCFury debe ir como global (`AddGlobalParam`), o se renombra.

## Seguimiento
- **Pies que dan pasitos solos al parar:** es el Auto-Footsteps de VRChat. Se quita con pies y cadera en Animation desde el FX, no pidiendo al comprador que desmarque la casilla.
- **Cabeza y manos:** en Tracking, para poder mirar y agarrar. La cabeza pasa a Animation solo mientras el cuerpo sube o baja.
- **Cadera que se dobla unos segundos después de parar:** la cabeza animada quedaba 2,6 cm por encima de la cámara, y VRChat dobla la cadera porque la columna no cabe. Toma la cámara con el cuerpo en lo más alto del vaivén y déjalo colgar unos 3 cm por debajo. Mide cabeza contra cámara en todas las poses antes de buscar otra causa.
- **Cámara que no sube con el cuerpo:** `VRCAnimatorTemporaryPoseSpace` mueve la vista una vez por estado. Parte la subida en unos 30 estados cortos.

## Movimiento
- La velocidad de VRChat salta de golpe a cero, y el giro con ratón llega a tirones (valor, cero, valor). Suavízalos en el FX con blend trees que dependan del tiempo entre fotogramas; usados directamente, las patas parpadean.
- Ritmo y longitud del paso salen de la velocidad real del suelo (andar + girar). Divide por la escala del avatar para que valga en cualquier tamaño.
- `RootT` va en unidades del avatar: metros / (`humanScale` × escala).
- Un blend tree directo dura la suma de sus hijos. Con 4 clips de 1 s, el estado va a velocidad 4.
- No subas el cuerpo con una capa aditiva: se pierde el desplazamiento lateral. Mezcla cada pose en versión baja y alta con un parámetro de altura.
- Un cuerpo que flota lleva brazos casi quietos y un vaivén lento que no sigue los pasos. Si el pecho se mueve, los brazos lo exageran: compénsalo en la columna.
- Una capa con máscara de piernas que pasa por un estado sin pose deja las piernas congeladas al apagar. Dos estados, los dos con sus curvas, y las esperas en otra capa.
- Lo que cuelga del mundo mientras está desplegado vuelve a seguir el pecho al guardarse (peso del `VRCParentConstraint`). Comprueba la posición guardada también con una animación secundaria activa: un "golpecito" sacaba la pata de su sitio.

### Ciclo de pasos sin resbalar
Un pie es la suma de varios transforms anidados (adelante, lado, giro, altura), cada uno con su blend tree según la velocidad.
- **En el suelo** (55 % del ciclo), el pie retrocede en línea recta, a velocidad constante. **En el aire** vuelve con una curva que empieza y acaba a esa misma velocidad.
- Zancada = velocidad / ritmo. Ritmo usado: `min(0.7 + 0.4 × velocidad, 3.2)` ciclos por segundo. Menos ritmo da pasos más grandes; con muchos pasitos se ve mal.
- Al girar, cada pie recorre la tangente a su posición, y ese giro suma a la velocidad del suelo.
- Con 6 patas, dos grupos de 3 alternados. Las pisadas suenan con dos fuentes, en un ciclo paralelo al de los pasos.
- Mide el resbalón en metros con el pie apoyado; no lo juzgues solo a ojo.
- Son animaciones: no se adaptan a escaleras ni a desniveles. Dilo.

### Poses que funcionaron
- **Flotando quieto:** cuerpo recto, brazos sueltos, una pierna estirada con la punta hacia abajo y la otra algo recogida. Inclinado en reposo se ve raro, y las dos piernas dobladas parecen sentadas.
- **Avanzando:** se inclina unos 14° (25° corriendo), baja los brazos y las piernas se quedan atrás un instante (0,28 s de retraso sobre el cuerpo).
- Inclina alrededor de la cabeza, no de la cadera: así la vista no se mueve.
- Saltar o caer necesita su propia pose, para el cuerpo y para las patas.
- Ajusta la pose sobre el avatar del usuario y contra su imagen de referencia, no sobre un maniquí.

## Herramienta para el comprador
- A la vista solo lo que se mueve (la mochila); lo demás, en un único objeto contenedor.
- Un botón **Start Setup** que muestra una vista previa transparente, selecciona sola la pieza que se mueve y abre un panel flotante en la escena con los mismos ajustes y **Finish Setup**: al seleccionar la pieza, el Inspector del asset desaparece.
- **Auto Fit** respeta la altura elegida a mano. Deshacer debe devolver ajustes y objetos.
- Nada de la vista previa se guarda ni se sube: termínala al pedir la build. Las animaciones se regeneran en cada subida, en archivos aparte.
- Revisa el prefab final: ni huecos vacíos en el Full Controller ni scripts perdidos.
- Al renombrar un campo usa `[FormerlySerializedAs]`, o el comprador pierde su ajuste.

## Versión Quest / Android
- Shaders: solo los móviles de VRChat (`Toon Standard` es lo más parecido a Poiyomi). Audio de avatar: no permitido; quítalo al construir.
- Presupuesto en móvil: más de 20.000 triángulos es Very Poor; para Medium, hasta 15.000 y 2 mallas y 2 materiales en todo el avatar. Si el asset gasta 10.000, avisa al comprador de lo que le queda.
- Malla ligera con el detalle horneado, misma jerarquía y mismos huesos, para compartir animaciones. Un prefab aparte y además una casilla para cambiar sin perder el ajuste.
- Pasar las reglas en modo Android no es haberlo probado en un visor.

## Probar
- Simula velocidades, giros a tirones, paradas en todas las direcciones, encender y apagar rápido, y siempre **con y sin GoGo Loco**. Repite con dos estaturas.
- Gesture Manager no reproduce cómo VRChat mezcla seguimiento y animación. Para esos fallos hace falta que el usuario suba el avatar.
- Cuando diga "sigue igual", comprueba primero la hora de su última subida frente a la del arreglo.
- Pide el síntoma con tiempos ("¿justo al parar o a los 2 segundos?"). Dio la causa antes que las capturas.
