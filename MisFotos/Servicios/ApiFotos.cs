using System.Collections.Concurrent;
using System.Data;
using System.Globalization;
using System.IO.Compression;
using System.Text.RegularExpressions;
using MisFotos.Datos;

namespace MisFotos.Servicios
{
    public record PeticionAccion(int[] arrIds, string strAccion, string? strValor);
    public record PeticionAlbum(string strNombre, int[]? arrIds);

    // Comentario: Direcciones que usa la galería (wwwroot/galeria.js).
    public static class ApiFotos
    {
        private static readonly ConcurrentDictionary<string, int[]> dicDescargas = new();
        private static readonly string[] arrMeses = { "enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre" };

        public static void FuncionMapear(WebApplication app)
        {
            app.MapGet("/api/linea", (string? vista, int? album, string? q) => FuncionLinea(vista ?? "fotos", album ?? 0, q ?? ""));
            app.MapGet("/api/foto/{id:int}", FuncionDetalle);
            app.MapPost("/api/accion", (PeticionAccion peticion, ServicioFotos servicioFotos) =>
            {
                try { servicioFotos.FuncionAccion(peticion.arrIds, peticion.strAccion, peticion.strValor ?? ""); return Results.Ok(); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or FormatException) { return Results.BadRequest(ex.Message); }
            });
            app.MapGet("/api/albumes", () =>
            {
                using AccesoBD accesoBD = new();
                return accesoBD.ObtenerDataTable("select id, nombre from albumes order by nombre").Rows.Cast<DataRow>().Select(f => new { id = Convert.ToInt32(f["id"]), nombre = (string)f["nombre"] }).ToList();
            });
            app.MapPost("/api/albumes", (PeticionAlbum peticion, ServicioFotos servicioFotos) =>
            {
                if (string.IsNullOrWhiteSpace(peticion.strNombre)) return Results.BadRequest("El álbum necesita un nombre.");
                int iAlbum = servicioFotos.FuncionCrearAlbum(peticion.strNombre);
                servicioFotos.FuncionAccion(peticion.arrIds ?? [], "album_anadir", iAlbum.ToString());
                return Results.Ok(new { id = iAlbum });
            });
            // Comentario: Estado de la importación, para mirarlo sin abrir la pantalla.
            app.MapGet("/api/importacion", (ServicioImportacion i) => new { enMarcha = i.bEnMarcha, fase = i.strFase, error = i.strError, fichas = i.iFichas, hechas = i.iHechas, total = i.iTotal, nuevas = i.iNuevas, repetidas = i.iRepetidas, saltadas = i.iSaltadas, fallos = i.iFallos, gb = Math.Round(i.lBytes / 1e9, 1), gbTotal = Math.Round(i.lBytesTotal / 1e9, 1) });
            app.MapPost("/api/subir", FuncionSubirAsync).DisableAntiforgery();

            app.MapGet("/miniatura/{id:int}", (int id, ServicioFotos f, ServicioMiniaturas m, HttpContext c) => FuncionDerivadoAsync(id, "m", f, m, c));
            app.MapGet("/ver/{id:int}", async (int id, ServicioFotos servicioFotos, ServicioMiniaturas m, HttpContext c) =>
            {
                DataRow? fila = servicioFotos.FuncionFila(id);
                if (fila == null) return Results.NotFound();
                if (ServicioMetadatos.arrNavegador.Contains(AccesoBD.FuncionLeerTexto(fila, "extension"))) return FuncionOriginal(fila, servicioFotos, false);
                return await FuncionDerivadoAsync(id, "v", servicioFotos, m, c);
            });
            app.MapGet("/original/{id:int}", (int id, ServicioFotos f) => f.FuncionFila(id) is DataRow fila ? FuncionOriginal(fila, f, false) : Results.NotFound());
            app.MapGet("/descargar/{id:int}", (int id, ServicioFotos f) => f.FuncionFila(id) is DataRow fila ? FuncionOriginal(fila, f, true) : Results.NotFound());
            app.MapGet("/video/{id:int}", (int id, ServicioFotos f, ServicioMiniaturas m, HttpContext c) => FuncionDerivadoAsync(id, "c", f, m, c));

            // Comentario: Descargar varias: primero se deja apuntada la lista y luego el navegador pide el ZIP.
            app.MapPost("/api/descarga", (int[] arrIds) =>
            {
                string strClave = Guid.NewGuid().ToString("N");
                dicDescargas[strClave] = arrIds;
                return new { clave = strClave };
            });
            app.MapGet("/descarga/{strClave}", FuncionDescargarZipAsync);
        }

        // Comentario: Toda la línea de tiempo en una lista ligera: [id, fecha, proporción, vídeo, duración, favorita, movimiento].
        private static IResult FuncionLinea(string strVista, int iAlbum, string strBusqueda)
        {
            string strDonde = strVista switch
            {
                "papelera" => "f.papelera is not null",
                "archivo" => "f.papelera is null and f.archivada = 1",
                "favoritas" => "f.papelera is null and f.favorita = 1",
                "videos" => "f.papelera is null and f.archivada = 0 and f.tipo = 'V'",
                "mapa" => "f.papelera is null and f.archivada = 0 and f.latitud is not null and f.longitud is not null",
                "revisar" => "f.papelera is null and f.fecha_fiable = 0",
                "album" => $"f.papelera is null and f.id in (select foto_id from album_fotos where album_id = {iAlbum})",
                "buscar" => "f.papelera is null and " + FuncionCondicionBusqueda(strBusqueda),
                _ => "f.papelera is null and f.archivada = 0"
            };
            using AccesoBD accesoBD = new();
            DataTable dtbFotos = accesoBD.ObtenerDataTable($@"select f.id, f.fecha, f.ancho, f.alto, f.tipo, f.duracion, f.favorita, f.movimiento_id, f.latitud, f.longitud
                from fotos f where f.es_movimiento = 0 and {strDonde} order by f.fecha desc, f.id desc");
            List<object[]> lstFotos = new(dtbFotos.Rows.Count);
            foreach (DataRow fila in dtbFotos.Rows)
            {
                int iAncho = (int)fila["ancho"], iAlto = (int)fila["alto"];
                double dProporcion = iAncho > 0 && iAlto > 0 ? Math.Round(Math.Clamp((double)iAncho / iAlto, 0.4, 3), 3) : 1;
                bool bVideo = Convert.ToString(fila["tipo"]) == "V";
                object[] arrFoto = [fila["id"], ((DateTime)fila["fecha"]).ToString("yyyy-MM-ddTHH:mm"), dProporcion, bVideo ? 1 : 0, Math.Round((double)fila["duracion"]), Convert.ToInt32(fila["favorita"]), fila["movimiento_id"] == DBNull.Value ? 0 : fila["movimiento_id"]];
                // Comentario: El mapa necesita además el lugar.
                lstFotos.Add(strVista == "mapa" ? [.. arrFoto, Math.Round((double)fila["latitud"], 5), Math.Round((double)fila["longitud"], 5)] : arrFoto);
            }
            return Results.Json(lstFotos);
        }

        // Comentario: Busca por fecha («agosto 2022», «2019», «15/08/2022»), «vídeos», «favoritas», nombre, descripción, cámara o álbum.
        private static string FuncionCondicionBusqueda(string strBusqueda)
        {
            List<string> lstCondiciones = new();
            string strResto = strBusqueda.Trim().ToLowerInvariant();
            Match dia = Regex.Match(strResto, @"\b(\d{1,2})[/-](\d{1,2})[/-](\d{4})\b");
            if (dia.Success && DateTime.TryParseExact($"{dia.Groups[1].Value}/{dia.Groups[2].Value}/{dia.Groups[3].Value}", "d/M/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dtDia))
            {
                lstCondiciones.Add($"f.fecha >= '{dtDia:yyyy-MM-dd}' and f.fecha < '{dtDia.AddDays(1):yyyy-MM-dd}'");
                strResto = strResto.Replace(dia.Value, " ");
            }
            List<string> lstPalabras = new();
            foreach (string strPalabra in strResto.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                int iMes = Array.IndexOf(arrMeses, strPalabra) + 1;
                if (iMes > 0) lstCondiciones.Add($"month(f.fecha) = {iMes}");
                else if (Regex.IsMatch(strPalabra, @"^(19|20)\d{2}$")) lstCondiciones.Add($"(year(f.fecha) = {strPalabra} or f.nombre like '%{strPalabra}%')");
                else if (strPalabra is "vídeos" or "videos" or "vídeo" or "video") lstCondiciones.Add("f.tipo = 'V'");
                else if (strPalabra is "favoritas" or "favoritos") lstCondiciones.Add("f.favorita = 1");
                else if (strPalabra is not ("de" or "del" or "en")) lstPalabras.Add(strPalabra);
            }
            foreach (string strPalabra in lstPalabras)
            {
                string strSegura = AccesoBD.FuncionEscapar(strPalabra).Replace("%", "\\%").Replace("_", "\\_");
                // Comentario: 0900_ai_ci no distingue acentos: «avila» encuentra «Ávila».
                string FuncionParecido(string strCampo) => $"{strCampo} collate utf8mb4_0900_ai_ci like '%{strSegura}%'";
                lstCondiciones.Add($"({FuncionParecido("f.nombre")} or {FuncionParecido("f.descripcion")} or {FuncionParecido("f.camara")} or f.id in (select af.foto_id from album_fotos af join albumes a on a.id = af.album_id where {FuncionParecido("a.nombre")}))");
            }
            return lstCondiciones.Count == 0 ? "1 = 0" : string.Join(" and ", lstCondiciones);
        }

        private static IResult FuncionDetalle(int id, ServicioFotos servicioFotos)
        {
            DataRow? fila = servicioFotos.FuncionFila(id);
            if (fila == null) return Results.NotFound();
            using AccesoBD accesoBD = new();
            return Results.Json(new
            {
                id,
                nombre = AccesoBD.FuncionLeerTexto(fila, "nombre"),
                ruta = servicioFotos.FuncionRutaOriginal(fila),
                fecha = ((DateTime)fila["fecha"]).ToString("yyyy-MM-ddTHH:mm:ss"),
                fiable = AccesoBD.FuncionLeerBool(fila, "fecha_fiable"),
                ancho = fila["ancho"],
                alto = fila["alto"],
                bytes = fila["bytes"],
                camara = AccesoBD.FuncionLeerTexto(fila, "camara"),
                descripcion = AccesoBD.FuncionLeerTexto(fila, "descripcion"),
                latitud = fila["latitud"] == DBNull.Value ? null : fila["latitud"],
                longitud = fila["longitud"] == DBNull.Value ? null : fila["longitud"],
                archivada = AccesoBD.FuncionLeerBool(fila, "archivada"),
                albumes = accesoBD.ObtenerDataTable($"select a.id, a.nombre from albumes a join album_fotos af on af.album_id = a.id where af.foto_id = {id} order by a.nombre")
                    .Rows.Cast<DataRow>().Select(f => new { id = Convert.ToInt32(f["id"]), nombre = (string)f["nombre"] }).ToList()
            });
        }

        // Comentario: Recibe un archivo tal cual en el cuerpo de la petición.
        private static async Task<IResult> FuncionSubirAsync(HttpContext contexto, string nombre, long? modificada, int? pareja, int? album, ServicioFotos servicioFotos)
        {
            if (!ServicioMetadatos.FuncionPuedeSerFoto(nombre)) return Results.BadRequest("No es una foto ni un vídeo.");
            (string strTemporal, string strHash) = await servicioFotos.FuncionCopiarTemporalAsync(contexto.Request.Body, contexto.RequestAborted);
            ResultadoGuardar? resultado = await Task.Run(() => servicioFotos.FuncionGuardar(strTemporal, strHash, new DatosOrigen
            {
                strNombre = Path.GetFileName(nombre),
                dtArchivo = modificada == null ? null : DateTimeOffset.FromUnixTimeMilliseconds(modificada.Value).LocalDateTime,
                iParejaId = pareja ?? 0,
                iAlbum = album ?? 0
            }));
            return resultado == null ? Results.BadRequest("No es una foto ni un vídeo.") : Results.Ok(new { id = resultado.iId, repetida = resultado.bRepetida });
        }

        private static IResult FuncionOriginal(DataRow fila, ServicioFotos servicioFotos, bool bDescargar)
        {
            string strRuta = servicioFotos.FuncionRutaOriginal(fila);
            if (!File.Exists(strRuta)) return Results.NotFound();
            string strMime = AccesoBD.FuncionLeerTexto(fila, "extension") switch
            {
                "jpg" or "jpeg" => "image/jpeg", "png" => "image/png", "gif" => "image/gif", "webp" => "image/webp", "avif" => "image/avif", "bmp" => "image/bmp",
                // Comentario: Los MOV del iPhone se reproducen si se anuncian como MP4.
                "mp4" or "mov" or "m4v" or "mp" => "video/mp4", "webm" => "video/webm", "3gp" => "video/3gpp",
                _ => "application/octet-stream"
            };
            return Results.File(strRuta, strMime, bDescargar ? AccesoBD.FuncionLeerTexto(fila, "nombre") : null, enableRangeProcessing: true);
        }

        private static async Task<IResult> FuncionDerivadoAsync(int id, string strClase, ServicioFotos servicioFotos, ServicioMiniaturas servicioMiniaturas, HttpContext contexto)
        {
            DataRow? fila = servicioFotos.FuncionFila(id);
            if (fila == null) return Results.NotFound();
            string? strRuta = await servicioMiniaturas.FuncionObtenerAsync(fila, strClase);
            if (strRuta == null) return Results.NotFound();
            contexto.Response.Headers.CacheControl = "private, max-age=604800";
            return Results.File(strRuta, strClase == "c" ? "video/mp4" : "image/jpeg", enableRangeProcessing: true);
        }

        private static async Task FuncionDescargarZipAsync(string strClave, HttpContext contexto, ServicioFotos servicioFotos)
        {
            if (!dicDescargas.TryRemove(strClave, out int[]? arrIds)) { contexto.Response.StatusCode = 404; return; }
            contexto.Response.ContentType = "application/zip";
            contexto.Response.Headers.ContentDisposition = $"attachment; filename=\"MisFotos_{DateTime.Now:yyyy-MM-dd_HHmm}.zip\"";
            await using ZipArchive zip = await ZipArchive.CreateAsync(contexto.Response.Body, ZipArchiveMode.Create, true, null);
            HashSet<string> lstNombres = new(StringComparer.OrdinalIgnoreCase);
            foreach (int iId in arrIds)
            {
                DataRow? fila = servicioFotos.FuncionFila(iId);
                if (fila == null) continue;
                string strRuta = servicioFotos.FuncionRutaOriginal(fila);
                if (!File.Exists(strRuta)) continue;
                string strNombre = AccesoBD.FuncionLeerTexto(fila, "nombre");
                if (!lstNombres.Add(strNombre)) { strNombre = $"{iId}_{strNombre}"; lstNombres.Add(strNombre); }
                await using Stream salida = await zip.CreateEntry(strNombre, CompressionLevel.NoCompression).OpenAsync();
                await using FileStream entrada = File.OpenRead(strRuta);
                await entrada.CopyToAsync(salida, contexto.RequestAborted);
            }
        }
    }
}
