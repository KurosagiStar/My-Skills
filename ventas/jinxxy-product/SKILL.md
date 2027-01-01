---
name: jinxxy-product
description: Prepara y sube un producto de VRChat (mundo, prefab, avatar, ropa o asset) a Jinxxy de principio a fin - portada desde la plantilla de Photoshop, capturas y video showcase grabados en Unity con los robots de VRChat, descripción en inglés, licencias personal y comercial, archivos, etiquetas y aviso de IA - y lo deja sin publicar. Usar cuando se pida subir, postear, preparar, listar o actualizar un producto en Jinxxy, o crear su portada, capturas, showcase o descripción. También para subir esos productos a Booth o Gumroad.
---

# Producto en Jinxxy

## Reglas del usuario
- **No publicar.** Nunca pulses "Publish Product" sin una orden clara. El producto se queda en UNPUBLISHED. Mira el estado al empezar y al terminar, y avisa si cambió.
- Todo lo que ve el comprador va en **inglés**; al usuario se le habla en español.
- **Descripción simple, sin emojis** (tampoco en título ni versiones). Frases cortas y solo datos comprobados en el paquete o la guía.
- **Nada que parezca "AI slop":** sin personajes inventados, salas decoradas con neones ni música generada. Los jugadores del video son los robots de VRChat, caminando de verdad, sobre un mundo vacío con suelo que parece infinito. Textos del video sobrios.
- **La portada no lleva robots ni personajes de relleno:** solo el producto y el título grande, sobre la plantilla. Excepción: si el usuario pide el robot, úsalo con su cara original (ojos y boca del modelo; nada de ojos blancos ni cejas de caricatura).
- **Enséñale 2 o 3 propuestas de portada** ya montadas en la plantilla antes de dar una por final.
- Cada tienda es una orden aparte: permiso para publicar en una no vale para las otras.
- Dos licencias, Personal y Commercial. No inventes precios: si no los dio, pregunta.
- **Créditos:** pregunta de dónde salen los modelos, sonidos y texturas. Con licencia CC BY van en `Credits.txt` dentro del paquete, en la guía y en la descripción. Lo que deduzcas tú, dilo como deducido.
- No modifiques los originales: ni la plantilla, ni el rar, ni sus proyectos. Trabaja en copias.

## 1. Revisar y preguntar
0. Lee `references/local.md` si existe: rutas, proyectos y precios de este PC. No se sube al repositorio. Si no existe, pregunta las rutas que hagan falta y créalo.
1. Lee la carpeta del producto: rar (lista su contenido), `.unitypackage` (`templates/unpack.py`), guía PDF y scripts. De ahí salen las características, versiones y requisitos.
2. Mira en Jinxxy otro producto suyo para seguir su estilo.
3. Pregunta en una sola tanda, con AskUserQuestion, solo lo que falte:
   - **Nombre**, si los archivos no coinciden entre sí.
   - **Precios** y qué permite cada licencia. Por defecto: Personal = mundos propios, públicos o privados, sin ganar dinero; Commercial = mundos monetizados y encargos de clientes; ninguna permite revender ni compartir los archivos. Para avatares o ropa adapta los usos.
   - **Aviso de IA:** qué texto poner.
   - **Promociones automáticas** de Jinxxy: encendidas o apagadas.
   - Permiso para aceptar el recordatorio de reglas del marketplace al crear el producto.
4. Comprueba que Claude in Chrome esté conectado en Brave, donde tiene la sesión de Jinxxy. Si no lo está, pídeselo. No escribas contraseñas.

## 2. Paquete y guía
Si el producto aún es un prefab en su proyecto:
1. Exporta con `templates/avatar/Export.cs` (adáptalo; bórralo del proyecto al terminar) y mira las dependencias: solo pueden quedar fuera de la carpeta el SDK y VRCFury. Los materiales Poiyomi bloqueados pueden apuntar a `_LockedShaderCache` o al paquete de Poiyomi: copia shader y texturas a la carpeta del producto o el comprador lo verá rosa.
2. Impórtalo en un proyecto limpio, sin la carpeta del producto, y comprueba que los archivos aparecen: Unity dice "completado" aunque no instale nada. No reescribas el paquete con `tarfile` (Unity lo ignora): vuelve a exportarlo. Debe dar: 0 scripts perdidos, 0 materiales o mallas perdidos, sin errores de shader.
3. Guías en PDF, inglés y español: `python guide.py <capturas> <salida> <trabajo>` (el texto es el ejemplo del cañón: cámbialo). Deja `guide/en.png` y `es.png` en la carpeta de trabajo para revisarlas: nada debe pisar el pie.
4. `<Nombre> By RoxxieVR.rar` con el `.unitypackage` y los dos PDF. Rehazlo si cambias la guía o el paquete.

## 3. Material
Entregables en `<producto>/Jinxxy/`: `Cover.png` (2048), `Cover - Commercial.png`, `<Nombre> - Cover.psd`, `<Nombre> - Showcase.mp4` y `Screenshots/`. Los temporales van al scratchpad.

Lee [references/media.md](references/media.md) antes de grabar o hacer la portada. Mira siempre el resultado (portada, hoja de fotogramas y capturas) antes de subirlo.

## 4. Descripción
Parte de `templates/description.html`: título, resumen, Features, What's Included, Requirements, Terms of Use con las dos licencias ("You can" / "You cannot"), con líneas separadoras.

## 5. Subir
Sigue [references/jinxxy.md](references/jinxxy.md). Orden: crear, Setup, versiones, descripción, archivos, miniatura, vistas previas. **Recarga y comprueba cada sección** después de guardarla.

- Al reemplazar vistas previas, sube primero las nuevas. Antes de borrar las viejas pide confirmación: en Jinxxy no se puede deshacer. Guarda copia local.
- Aviso de IA básico que eligió: `AI assistance was used to write the description and create the showcase video.` Si la portada o las capturas también se hicieron con IA, díselo y ofrece incluirlas; decide el usuario.

Si también lo quiere en Booth, sigue [references/booth.md](references/booth.md); en Gumroad, [references/gumroad.md](references/gumroad.md).

## 6. Informe final
Breve, con enlace al panel y a los archivos. Di siempre:
- El estado real leído en la página (UNPUBLISHED, UNLISTED o publicado) y el de "Allow promotion".
- En qué estado queda en cada tienda.
- Lo que no se probó: VR, un Quest real o el paquete en un proyecto vacío. Si la portada anuncia Quest sin haberlo probado, avísalo antes de publicar. ClientSim no demuestra la sincronización entre varios clientes reales.
- Que los jugadores son simulados. El video lo indica al final.
- Que el SDK pone condiciones al uso del robot y no se ha confirmado si cubre promocionar un producto de pago, salvo que ya se haya resuelto.

## Skills relacionadas
- Si falta crear o arreglar algo del producto antes de venderlo: toggles, menús o parámetros con `vrchat-avatar-toggles`; fuego, humo, chispas u otros efectos con `vrchat-effects`.
