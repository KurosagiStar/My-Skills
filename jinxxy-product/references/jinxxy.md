# Panel de Jinxxy
Comprobado el 28-12-2026 con Claude in Chrome. Si la interfaz cambió, manda lo que se ve. Usa `browser_batch` y refs de `find`; las coordenadas cambian con el tamaño de la ventana.

Páginas: `https://dashboard.jinxxy.com/products/<id>/` + `setup` (datos, versiones, miniatura), `description` (vistas previas y texto), `contents` (archivos).

## Crear y Setup
- Crear pide aceptar "Have reviewed all marketplace rules": solo con permiso del usuario. Luego nombre y precio base (el de Personal).
- Categoría para juegos de mundo: World Asset > Games. Etiquetas usadas: `vrchat`, `udon`, `game`, `truth-or-dare`.
- Props de avatar: Avatar Part or Prop > Unisex > tipo (p. ej. Weapon). El tipo es un desplegable con buscador: elígelo y espera a que se cierre antes de seguir, o el Enter de las etiquetas lo cambia.
- Etiquetas: el campo pierde el foco. Añádelas **de una en una** (clic, escribir, Enter) y mira el resultado.
- Los precios se muestran como `10,99`, pero se escriben `10.99`. Triple clic antes de escribir.
- "Show Generative AI Disclosure" abre un cuadro de texto. "Allow promotion" puede salir encendido o apagado; al encenderlo propone un 5 %. Compruébalo tras recargar.
- Cada bloque tiene su propio "Save Changes". Guarda ese, no otro.

## Versiones
Dos, `Personal License` y `Commercial License`, con precio y una frase cada una. Tienen su propio botón de guardar.

## Descripción (editor Lexical)
Escribir a mano estropea el formato. Enfoca el editor con un clic y pega HTML desde `javascript_tool`:
```js
const ed=document.querySelector('main [contenteditable=true]'); ed.focus();
const dt=new DataTransfer(); dt.setData('text/html',html); dt.setData('text/plain',' ');
ed.dispatchEvent(new ClipboardEvent('paste',{clipboardData:dt,bubbles:true,cancelable:true}));
```
Para corregir texto ya puesto, cambia los nodos con la API del editor; tocar el DOM no se guarda:
```js
const e=ed.__lexicalEditor; e.update(()=>{for(const [k,n] of [...e.getEditorState()._nodeMap]) if(n.getType()==='text') n.setTextContent(n.getTextContent().replace(/viejo/g,'nuevo'));});
```
Debe aparecer "Unsaved Changes"; después guarda. Emojis restantes: `ed.innerText.match(/\p{Extended_Pictographic}/gu)`.
`javascript_tool` corta las cadenas a unos 1000 caracteres: lee por partes.

## Archivos
- Usa `file_upload` con la ref del `file-input`. No hagas clic en la zona de subida: abre un diálogo de Windows que no se puede manejar.
- Elegir el archivo no lo sube: falta "Start upload".
- Máximo 10 MB por llamada de `file_upload`. Si el rar pesa más y el usuario te pide subirlo: divide una copia con `split -b 9000000`, crea en la página un `input` temporal, sube cada trozo ahí, únelos con `new File([...])`, compara el SHA-256 con el original y ponlo en el `input` de archivos con `DataTransfer` y un evento `change`. Probado con 62 MB.
- La carpeta del producto debe estar compartida con la sesión: pídela con `request_directory`.
- Subir un rar con el mismo nombre sustituye al anterior y conserva el acceso. Mira antes si el producto ya está publicado: si lo está, confirma con el usuario.
- Rar en `contents`: el botón es "Upload 1 File". Después activa el interruptor de "Base Product"; se guarda solo y debe poner "All Versions". Sin eso, el comprador no lo recibe.
- Miniatura en `setup`: una imagen, hasta 10 MB.
- Vistas previas en `description`: hasta 5 a la vez. Sube el video solo y después las capturas.

## Orden y borrado de vistas previas
- El video va primero, pero subirlo antes no lo garantiza: recarga y mira el orden. Arrastrar con el ratón no funciona; usa el teclado: `document.querySelectorAll('div[aria-roledescription=sortable]')[i].focus()`, Espacio, flechas (cuadrícula de 4 columnas), Espacio, con 1 s entre teclas. Se guarda solo.
- Las capturas de una misma tanda pueden quedar en otro orden.
- Borrar: menú de tres puntos > Delete > "Delete Preview". Hazlo de una en una sobre la primera casilla y no pases del número de antiguas.
