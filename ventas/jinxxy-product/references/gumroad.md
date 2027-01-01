# Publicar en Gumroad

Comprobado el 01-01-2027 con Claude in Chrome, con dos productos. Si la interfaz cambió, manda lo que se ve. Mismos textos, capturas y rar que en Jinxxy.

- **"Publish and continue" lo pone a la venta.** Solo con orden clara; si no, "Save changes" y queda sin publicar.
- Alta: `https://gumroad.com/products/new`, Digital product, nombre y precio de Personal. En ese campo los céntimos van con coma: `10,99`. Mira el valor escrito antes de seguir.
- **Descripción:** pega HTML en `.tiptap` con un `ClipboardEvent`, igual que en Jinxxy. Sin emojis.
- **Summary:** `Unity package + PDF guides`.
- **Versiones:** "Add version" dos veces. "Additional amount" se **suma** al precio base: Commercial a 19.99 sobre 10.99 es `9`.
- **Miniatura:** cuadrada, 600×600 o más, máximo 5 MB. Admite GIF animado: 600 px, 8 a 15 fps y pocos colores. Para bajar peso, acelera el bucle antes que reducir el tamaño.
- **Cover:** hasta 8. Sube el video solo y espera a que termine; después, con "+", hasta 7 capturas de una vez (10 MB por llamada).
- Si el video empieza con un fundido desde negro, la página se ve negra: corta el fundido.
- **Archivo**, en Content: primero, en el selector de versión, "Use the same content for all versions" (avisa de que borra lo de las otras: hazlo con todas vacías). El rar grande va por partes con un `input` temporal y SHA-256, como en Jinxxy, y se pone en `input[type=file][name=file]`. Debe decir "Editing: All versions".
- **Share**, tras publicar: categoría `3D > VRChat > Avatar Systems` (para sistemas de avatar) y etiquetas de una en una, escribir y Enter. Guarda.
- **Comprobar:** recarga Product y Content antes de publicar. Después abre la página pública y mírala también sin sesión: precios de las dos licencias y botón de compra.
- Gumroad Discover pide al menos una venta, 100 USD de saldo y su revisión. Hasta entonces solo se vende por enlace y perfil: díselo.
