# Pasar un modelo a Roblox (con el visto bueno)

`unir.py`, `ao.py`, `rugosidad.py` y las carpetas de ejemplo están en `MODELOS` (`references/local.md`); en otro equipo, parte de `lib/union.py`. Una unidad es un stud. El frente es -Z y las mallas llegan giradas 180°; se corrige al colocarlas. Subir, poner en la copia local y pasar al juego en línea son permisos distintos.

1. **`unir.py`**: copia el de `parking/` (sencillo) o `gacha/` (hoja, pieza móvil y cristal). Da un presupuesto de triángulos a cada carpeta en `META`. Roblox no acepta **más de 20.000 triángulos por malla**.
2. **Mallas aparte** para lo transparente y para lo que se mueva.
3. **Sombras y rugosidad**: `ao.py` y `rugosidad.py`. Si hay un color nuevo, `rugosidad.py` se para hasta que lo añadas a su tabla.
4. **Revisar** el GLB final con `scripts/revisar.py modelo.glb roblox` y mirar sus avisos (tabla en `SKILL.md`).
5. **Subir**: lee `CLAUDE.md` y un `SUBIDO.md` reciente. Pide permiso nombrando qué se sube y a qué cuenta.
6. **Cristal en Roblox**: material Glass, sin texturas, transparencia 0.5 y reflejo 0.2.
7. **Comprueba en Play** el tamaño, la orientación, que no estorbe al pasar y que los avisos sigan funcionando. Si la malla sale gris, borra su `SurfaceAppearance` y crea otra igual.
8. **Apunta** en `modelos/<nombre>/SUBIDO.md` los números de modelo, malla y texturas, el tamaño y el centro.

## Lo que brilla o se mueve va en Roblox, no en la malla

- **Texto de letreros:** GUI 2D (`SurfaceGui`) sobre una placa de malla. El usuario lo prefiere así en la máquina de fusión.
- **Ventana o pantalla con dibujo que corre:** un `Beam` curvo con `TextureSpeed`, sin código. La imagen avanza por su **alto**, no por su ancho: gírala 90° antes de subirla, y que se repita sin corte.
- **Cúpulas:** bolas de Roblox, no malla, en SmoothPlastic transparente. Glass puede tapar las partículas de dentro.
- **Órbitas y estelas:** `Trail` movido en el cliente, solo de cerca. Para que se vea el color a pleno sol: colores saturados, `LightEmission` cerca de 0 y `Brightness` cerca de 1 (si suben, todo se queda blanco); el orbe y el líquido, en Neon saturado.
- El resplandor palpita: míralo en Play en dos momentos distintos.
- **Metal:** sin un MetalnessMap propio, el latón parece plástico beige. Metal 0.9 solo en sus piezas, rugosidad cerca de 0.35 y un color más saturado que el del concepto. Ejemplo: `modelos/fusion/laton.py`.
