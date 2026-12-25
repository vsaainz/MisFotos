# 📷 Mis Fotos

**Tu Google Fotos, pero en tu propio disco.** App web local para Windows que importa tu biblioteca de Google Takeout, la ordena por fecha y la enseña como Google Fotos… o como iCloud, con un botón.

![Mis Fotos con el aspecto de Google Fotos](docs/img/google.png)

> Todas las fotos de las capturas son paisajes inventados, generados por ordenador.

## Qué hace

- **Importa Google Takeout** directamente de los ZIP: fechas, álbumes, favoritas, lugares y fotos en movimiento.
- **Sin duplicados**: cada archivo se guarda una sola vez, aunque venga en varios álbumes.
- **Todo por fechas**, con barra lateral de años para deslizarse por la biblioteca.
- **Mapa** con todas las fotos que traen lugar.
- **Álbumes, favoritas, vídeos, archivo, papelera y buscador.**
- **Añadir fotos** arrastrándolas a la ventana, y carpeta configurable en Ajustes.
- **Dos aspectos**, Google Fotos e iCloud, en claro y en oscuro.
- **Privada**: funciona en tu PC y solo responde en tu PC.

## Capturas

| Aspecto de iCloud | Foto abierta en iCloud |
|---|---|
| ![Aspecto de iCloud](docs/img/icloud.png) | ![Visor de iCloud](docs/img/icloud_visor.png) |

| Mapa con el grupo entero | Información de la foto |
|---|---|
| ![Mapa](docs/img/mapa.png) | ![Información](docs/img/visor.png) |

![Álbumes](docs/img/albumes.png)

## Ponerla en marcha

Hace falta Windows, .NET 11, MySQL Server 8.4 y `ffmpeg`/`ffprobe` en el PATH.

1. Copia `MisFotos\appsettings.ejemplo.json` como `MisFotos\appsettings.json`, pon una clave y elige la carpeta de las fotos.
2. Ejecuta `arrancar.ps1` y abre http://localhost:5170.
3. En **Importar**, elige los ZIP de Google Takeout.

## Cómo está montada

- Web: http://localhost:5170 (Blazor, carpeta `MisFotos`). Se arranca y se para con `arrancar.ps1` y `parar.ps1`.
- Base de datos: MySQL propia en el puerto 3310 (`arrancar_mysql.ps1`, datos en `mysql3310`, base `misfotos`). La clave está en `MisFotos\appsettings.json`. Ese archivo no se sube a GitHub.
- Fotos: en `C:\Mis Fotos\AAAA\MM\`. La carpeta se cambia en Ajustes, que ofrece mover lo que ya hay (copia, comprueba y quita).
- Son fotos privadas y la app no tiene contraseña: solo responde en este PC (`AllowedHosts`, y `Program.cs` rechaza peticiones de otras webs).

## Importar (Takeout)

Lee los ZIP sin descomprimirlos a mano y no modifica los originales. Hay que marcar juntos todos los trozos de una exportación, porque la foto y su ficha `.json` pueden venir en ZIP distintos. Se puede parar y repetir: lo importado se apunta en la tabla `importados`.

- Fecha: ficha de Google; si la foto trae la misma con su hora local, esa. Sin ficha: datos de la foto y después el nombre. Si no hay nada, va a «Revisar fechas».
- Repetidas: por huella SHA-256. Se guarda una y se le suman los álbumes.
- Fotos en movimiento: un vídeo sin ficha, con el mismo nombre que una foto y de 6 segundos o menos, se une a ella.
- Lo borrado para siempre no vuelve al importar (tabla `borradas`), pero sí si se sube a mano.

## Piezas

- `Servicios\ServicioImportacion.cs`: ZIP y carpetas. `ServicioFotos.cs`: guardar, fechas y acciones. `ServicioMetadatos.cs`: lectura de archivos y ffmpeg. `ServicioMiniaturas.cs`: miniaturas en segundo plano. `ServicioTraslado.cs`: mover de carpeta. `ApiFotos.cs`: direcciones de la galería.
- `wwwroot\galeria.js`: cuadrícula, barra de años, visor, selección y subida. Solo dibuja lo que se ve.
- `.miniaturas` y `.temporal`, dentro de la biblioteca, se pueden borrar con la app parada: se rehacen.
- Hace falta `ffmpeg` y `ffprobe` en el PATH (o su carpeta en `appsettings.json`).

Es una copia, no una copia de seguridad: conviene tener `C:\Mis Fotos` también en otro disco, junto con `mysql3310` (álbumes, favoritas y fechas).

## Mapa

La vista «Mapa» agrupa las fotos que traen lugar; el panel de información enseña el mapa de cada una. Usa Leaflet 1.9.4 (en `wwwroot\leaflet`) y los planos de OpenStreetMap: necesita internet y ese servidor ve la zona que se mira, nunca las fotos. Si solo se cambia `galeria.js` o `app.css` basta con recargar la página, sin parar la app.

Al pulsar un grupo se abre a la derecha un panel con todas sus fotos por días; la chincheta del panel acerca el mapa a esa zona.

## Aspecto

El selector «Google / iCloud» junto al buscador cambia el aspecto de toda la app (`data-estilo` en `<html>`, estilos al final de `app.css`, cuadrícula en `colocarCuadrados` de `galeria.js`). Se recuerda en cada navegador.

## Fuera por ahora

Caras, búsqueda por contenido y acceso desde el móvil.
