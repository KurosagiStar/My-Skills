# Subir a Booth

Comprobado el 29-12-2026 con Claude in Chrome. Si la interfaz cambió, manda lo que se ve. Mismos textos, imágenes y rar que en Jinxxy.

- **No publicar sin orden clara:** el botón es "Save as a draft". "Save to publish", justo al lado, lo pone a la venta. Pulsa por ref, no por coordenadas.
- Pregunta: borrador o publicado, precios en yenes y si hay video en YouTube (Booth no aloja el video de la portada).
- Alta: `https://manage.booth.pm/items/select_type` > 「ダウンロード」商品を登録. Crea ya un borrador; mira antes si hay uno vacío.
- Categoría: 3D Models > 3D Tools & Systems. Envío exterior: Accepted (abrir, flecha abajo, Enter), como en sus otros productos.
- Dos licencias: "Add Variation" > Digital crea dos tarjetas. Personal License y Commercial License, cada una con su precio. En la descripción, precios en JPY.
- **Archivos:** no hay `input` de archivo. Crea uno temporal en la página, súbelos ahí (10 MB por llamada; el rar grande, por partes y con SHA-256) y lanza `dragenter`, `dragover` y `drop` con un `DataTransfer` sobre el elemento cuyas `__reactProps` tienen `onDrop`. `elementFromPoint` no sirve: la captura va a otra escala.
- El rar se sube en la primera licencia; en la segunda abre "Add/Edit Files" y marca la casilla.
- Imágenes: portada primero, de una en una con unos 4,5 s entre ellas. Todas a la vez puede dar "Bad request"; la que falla queda con un signo de prohibido: quítala, súbela y arrástrala a su sitio.
- Etiquetas: escribir y Enter. Un aviso de error se come la que estés escribiendo.
- El guardado tarda hasta 9 s: espera a "Successfully saved!". Después recarga y comprueba imágenes, archivos en las dos licencias y "Draft".
