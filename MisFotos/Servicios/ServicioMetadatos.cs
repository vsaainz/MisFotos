using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ImageMagick;
using MetadataExtractor;
using MetadataExtractor.Formats.Exif;

namespace MisFotos.Servicios
{
    // Comentario: Lo que se saca de dentro de una foto o un vídeo.
    public class DatosArchivo
    {
        public string strExtension = "";
        public bool bVideo;
        public int iAncho;
        public int iAlto;
        public double dDuracion;
        public DateTime? dtFecha;        // hora local de donde se hizo
        public double? dLatitud;
        public double? dLongitud;
        public string strCamara = "";
    }

    // Comentario: Lee el tipo real, el tamaño, la fecha, el lugar y la cámara de cada archivo.
    public class ServicioMetadatos
    {
        public static readonly string[] arrImagenes = { "jpg", "jpeg", "png", "gif", "webp", "heic", "heif", "avif", "bmp", "tif", "tiff", "arw", "dng", "cr2", "cr3", "nef", "rw2", "orf", "raf" };
        public static readonly string[] arrVideos = { "mp4", "mov", "m4v", "3gp", "3g2", "avi", "mkv", "webm", "mpg", "mpeg", "mts", "m2ts", "wmv", "mp" };
        // Comentario: Lo que cualquier navegador enseña tal cual. El resto se convierte a JPG para verlo.
        public static readonly string[] arrNavegador = { "jpg", "jpeg", "png", "gif", "webp", "avif", "bmp" };

        private readonly string m_strFfmpeg;
        private readonly string m_strFfprobe;

        public ServicioMetadatos(IConfiguration configuracion)
        {
            string strCarpeta = configuracion["Fotos:strCarpetaFfmpeg"] ?? "";
            m_strFfmpeg = Path.Combine(strCarpeta, "ffmpeg");
            m_strFfprobe = Path.Combine(strCarpeta, "ffprobe");
        }

        public static string FuncionExtension(string strNombre) => Path.GetExtension(strNombre).TrimStart('.').ToLowerInvariant();

        // Comentario: ¿Interesa este archivo por su nombre? Los que no llevan extensión se miran por dentro después.
        public static bool FuncionPuedeSerFoto(string strNombre)
        {
            string strExt = FuncionExtension(strNombre);
            return strExt.Length == 0 || arrImagenes.Contains(strExt) || arrVideos.Contains(strExt);
        }

        // Comentario: Tipo real por los primeros bytes (en Takeout hay fotos sin extensión y HEIC que son JPG).
        public static string FuncionTipoReal(string strRuta, string strExtNombre)
        {
            byte[] arrCabecera = new byte[32];
            using (FileStream flujo = File.OpenRead(strRuta)) flujo.ReadAtLeast(arrCabecera, 32, throwOnEndOfStream: false);
            string strTexto = Encoding.Latin1.GetString(arrCabecera);
            if (arrCabecera[0] == 0xFF && arrCabecera[1] == 0xD8) return "jpg";
            if (strTexto.StartsWith("\u0089PNG")) return "png";
            if (strTexto.StartsWith("GIF8")) return "gif";
            if (strTexto.StartsWith("RIFF") && strTexto.Substring(8, 4) == "WEBP") return "webp";
            if (strTexto.Substring(4, 4) == "ftyp")
            {
                string strMarca = strTexto.Substring(8, 4);
                if (strMarca is "heic" or "heix" or "hevc" or "mif1" or "msf1" or "heim" or "heis") return "heic";
                if (strMarca is "avif" or "avis") return "avif";
                if (strMarca.StartsWith("crx")) return "cr3";
                if (strMarca.StartsWith("qt")) return "mov";
                if (strMarca.StartsWith("3g")) return "3gp";
                return "mp4";
            }
            // Comentario: Los RAW (ARW, DNG...) y otros se reconocen por su extensión.
            if (arrImagenes.Contains(strExtNombre) || arrVideos.Contains(strExtNombre)) return strExtNombre;
            return "";
        }

        // Comentario: Devuelve null si el archivo no es una foto ni un vídeo.
        public DatosArchivo? FuncionLeer(string strRuta, string strNombreOriginal)
        {
            string strTipo = FuncionTipoReal(strRuta, FuncionExtension(strNombreOriginal));
            if (strTipo.Length == 0) return null;
            DatosArchivo datos = new() { strExtension = strTipo, bVideo = arrVideos.Contains(strTipo) };
            if (datos.bVideo) FuncionLeerVideo(strRuta, datos); else FuncionLeerImagen(strRuta, datos);
            if (datos.dtFecha != null && !FuncionFechaCreible(datos.dtFecha.Value)) datos.dtFecha = null;
            return datos;
        }

        private static void FuncionLeerImagen(string strRuta, DatosArchivo datos)
        {
            try
            {
                using MagickImage imagen = new();
                imagen.Ping(strRuta, FuncionAjustesLectura(datos.strExtension));
                bool bGirada = (int)imagen.Orientation >= 5;
                datos.iAncho = (int)(bGirada ? imagen.Height : imagen.Width);
                datos.iAlto = (int)(bGirada ? imagen.Width : imagen.Height);
            }
            catch (MagickException) { /* Comentario: imagen dañada: se guarda igual, sin medidas */ }

            try
            {
                IReadOnlyList<MetadataExtractor.Directory> lstDirectorios = ImageMetadataReader.ReadMetadata(strRuta);
                foreach (ExifSubIfdDirectory exif in lstDirectorios.OfType<ExifSubIfdDirectory>())
                {
                    if (exif.TryGetDateTime(ExifDirectoryBase.TagDateTimeOriginal, out DateTime dtOriginal)) { datos.dtFecha = dtOriginal; break; }
                }
                ExifIfd0Directory? cabecera = lstDirectorios.OfType<ExifIfd0Directory>().FirstOrDefault();
                if (cabecera != null)
                {
                    string strMarca = cabecera.GetString(ExifDirectoryBase.TagMake)?.Trim('\0', ' ') ?? "";
                    string strModelo = cabecera.GetString(ExifDirectoryBase.TagModel)?.Trim('\0', ' ') ?? "";
                    datos.strCamara = strModelo.StartsWith(strMarca, StringComparison.OrdinalIgnoreCase) ? strModelo : $"{strMarca} {strModelo}".Trim();
                }
                GpsDirectory? gps = lstDirectorios.OfType<GpsDirectory>().FirstOrDefault();
                if (gps != null && gps.TryGetGeoLocation(out GeoLocation lugar) && !lugar.IsZero)
                {
                    datos.dLatitud = lugar.Latitude;
                    datos.dLongitud = lugar.Longitude;
                }
            }
            catch (Exception) { /* Comentario: sin datos EXIF legibles; la fecha saldrá de la ficha o del nombre */ }
        }

        private void FuncionLeerVideo(string strRuta, DatosArchivo datos)
        {
            try
            {
                (int iSalida, string strJson) = FuncionEjecutar(m_strFfprobe, 60, "-v", "error", "-print_format", "json", "-show_format", "-show_streams", strRuta);
                if (iSalida != 0) return;
                using JsonDocument documento = JsonDocument.Parse(strJson);
                JsonElement formato = documento.RootElement.GetProperty("format");
                if (formato.TryGetProperty("duration", out JsonElement duracion))
                    datos.dDuracion = double.Parse(duracion.GetString() ?? "0", CultureInfo.InvariantCulture);

                foreach (JsonElement pista in documento.RootElement.GetProperty("streams").EnumerateArray())
                {
                    if (pista.GetProperty("codec_type").GetString() != "video" || !pista.TryGetProperty("width", out JsonElement ancho)) continue;
                    datos.iAncho = ancho.GetInt32();
                    datos.iAlto = pista.GetProperty("height").GetInt32();
                    // Comentario: Los móviles graban en horizontal y apuntan el giro aparte.
                    if (pista.TryGetProperty("side_data_list", out JsonElement lados))
                        foreach (JsonElement lado in lados.EnumerateArray())
                            if (lado.TryGetProperty("rotation", out JsonElement giro) && Math.Abs((int)giro.GetDouble()) % 180 == 90)
                                (datos.iAncho, datos.iAlto) = (datos.iAlto, datos.iAncho);
                    break;
                }

                if (!formato.TryGetProperty("tags", out JsonElement etiquetas)) return;
                string FuncionEtiqueta(string strClave) => etiquetas.TryGetProperty(strClave, out JsonElement e) ? e.GetString() ?? "" : "";
                // Comentario: El iPhone guarda la hora local con su zona; el resto guarda la hora UTC.
                string strApple = FuncionEtiqueta("com.apple.quicktime.creationdate");
                if (DateTimeOffset.TryParse(strApple, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset dtApple)) datos.dtFecha = dtApple.DateTime;
                else if (DateTimeOffset.TryParse(FuncionEtiqueta("creation_time"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset dtUtc)) datos.dtFecha = dtUtc.LocalDateTime;
                datos.strCamara = $"{FuncionEtiqueta("com.apple.quicktime.make")} {FuncionEtiqueta("com.apple.quicktime.model")}".Trim();
                string strLugar = FuncionEtiqueta("com.apple.quicktime.location.ISO6709");
                if (strLugar.Length == 0) strLugar = FuncionEtiqueta("location");
                Match coincidencia = Regex.Match(strLugar, @"^([+-]\d+\.?\d*)([+-]\d+\.?\d*)");
                if (coincidencia.Success)
                {
                    datos.dLatitud = double.Parse(coincidencia.Groups[1].Value, CultureInfo.InvariantCulture);
                    datos.dLongitud = double.Parse(coincidencia.Groups[2].Value, CultureInfo.InvariantCulture);
                }
            }
            catch (Exception ex) when (ex is JsonException or FormatException or KeyNotFoundException or InvalidOperationException) { }
        }

        // Comentario: Fecha escrita en el nombre: IMG_20190304_120000, IMG-20190304-WA0001, 2019-03-04 12.00.00...
        public static DateTime? FuncionFechaDelNombre(string strNombre)
        {
            Match c = Regex.Match(strNombre, @"(?<![0-9a-fA-F])((?:19|20)\d{2})[-_.]?(0[1-9]|1[0-2])[-_.]?([0-2]\d|3[01])(?:[-_ T]*(?:at )?([01]\d|2[0-3])[-_.:h]?([0-5]\d)[-_.:m]?([0-5]\d))?(?![a-fA-F])");
            if (!c.Success) return null;
            string strHora = c.Groups[4].Success ? $"{c.Groups[4].Value}:{c.Groups[5].Value}:{c.Groups[6].Value}" : "12:00:00";
            bool bValida = DateTime.TryParseExact($"{c.Groups[1].Value}-{c.Groups[2].Value}-{c.Groups[3].Value} {strHora}", "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dtFecha);
            return bValida && FuncionFechaCreible(dtFecha) ? dtFecha : null;
        }

        // Comentario: Descarta relojes sin poner en hora (1904, 1970, 1980...) y fechas futuras.
        public static bool FuncionFechaCreible(DateTime dtFecha) => dtFecha > new DateTime(1980, 1, 2) && dtFecha < DateTime.Now.AddDays(2);

        private static MagickReadSettings FuncionAjustesLectura(string strExtension)
        {
            MagickReadSettings ajustes = new() { FrameIndex = 0, FrameCount = 1 };
            // Comentario: Sin nombre de archivo fiable, se le dice a Magick qué formato es.
            ajustes.Format = strExtension switch
            {
                "jpg" or "jpeg" => MagickFormat.Jpeg,
                "heic" or "heif" => MagickFormat.Heic,
                "png" => MagickFormat.Png,
                "gif" => MagickFormat.Gif,
                "webp" => MagickFormat.WebP,
                "arw" => MagickFormat.Arw,
                "dng" => MagickFormat.Dng,
                _ => MagickFormat.Unknown
            };
            return ajustes;
        }

        // Comentario: Crea un JPG que cabe en las medidas dadas (sirve para la miniatura y para ver HEIC y RAW).
        public void FuncionCrearJpg(string strOrigen, string strExtension, string strDestino, int iAnchoMax, int iAltoMax)
        {
            System.IO.Directory.CreateDirectory(Path.GetDirectoryName(strDestino)!);
            string strTemporal = $"{strDestino}.{Guid.NewGuid():N}.jpg";
            try
            {
                if (arrVideos.Contains(strExtension))
                {
                    string strFiltro = $"scale={iAnchoMax}:{iAltoMax}:force_original_aspect_ratio=decrease";
                    // Comentario: Se prueba en el segundo 1 y, si el vídeo es más corto, desde el principio.
                    foreach (string strSegundo in new[] { "1", "0" })
                    {
                        FuncionEjecutar(m_strFfmpeg, 120, "-v", "error", "-y", "-ss", strSegundo, "-i", strOrigen, "-frames:v", "1", "-vf", strFiltro, "-pix_fmt", "yuvj420p", "-q:v", "4", strTemporal);
                        if (File.Exists(strTemporal) && new FileInfo(strTemporal).Length > 0) break;
                    }
                    if (!File.Exists(strTemporal)) throw new InvalidOperationException("ffmpeg no ha podido sacar una imagen del vídeo.");
                }
                else
                {
                    MagickReadSettings ajustes = FuncionAjustesLectura(strExtension);
                    if (strExtension is "jpg" or "jpeg") ajustes.SetDefine(MagickFormat.Jpeg, "size", $"{iAnchoMax * 2}x{iAltoMax * 2}");
                    using MagickImage imagen = new(strOrigen, ajustes);
                    imagen.AutoOrient();
                    imagen.BackgroundColor = MagickColors.White;
                    imagen.Alpha(AlphaAction.Remove);
                    imagen.Resize(new MagickGeometry((uint)iAnchoMax, (uint)iAltoMax) { Greater = true });
                    imagen.ColorSpace = ColorSpace.sRGB;
                    imagen.Quality = 82;
                    imagen.Write(strTemporal, MagickFormat.Jpeg);
                }
                File.Move(strTemporal, strDestino, true);
            }
            finally
            {
                if (File.Exists(strTemporal)) File.Delete(strTemporal);
            }
        }

        // Comentario: Versión MP4 (H.264) de un vídeo que el navegador no sabe reproducir.
        public void FuncionConvertirVideo(string strOrigen, string strDestino)
        {
            System.IO.Directory.CreateDirectory(Path.GetDirectoryName(strDestino)!);
            string strTemporal = $"{strDestino}.{Guid.NewGuid():N}.mp4";
            try
            {
                (int iSalida, _) = FuncionEjecutar(m_strFfmpeg, 3600, "-v", "error", "-y", "-i", strOrigen, "-map", "0:v:0", "-map", "0:a:0?", "-c:v", "libx264", "-preset", "veryfast", "-crf", "22",
                    "-pix_fmt", "yuv420p", "-vf", "scale='min(1920,iw)':-2", "-c:a", "aac", "-movflags", "+faststart", strTemporal);
                if (iSalida != 0) throw new InvalidOperationException("ffmpeg no ha podido convertir el vídeo.");
                File.Move(strTemporal, strDestino, true);
            }
            finally
            {
                if (File.Exists(strTemporal)) File.Delete(strTemporal);
            }
        }

        // Comentario: Lanza ffmpeg o ffprobe sin ventana y devuelve el código de salida y el texto.
        private static (int, string) FuncionEjecutar(string strPrograma, int iSegundosMaximo, params string[] arrArgumentos)
        {
            ProcessStartInfo inicio = new(strPrograma) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = Encoding.UTF8 };
            foreach (string strArgumento in arrArgumentos) inicio.ArgumentList.Add(strArgumento);
            using Process proceso = Process.Start(inicio) ?? throw new InvalidOperationException($"No arranca {strPrograma}");
            Task<string> tareaSalida = proceso.StandardOutput.ReadToEndAsync();
            Task<string> tareaErrores = proceso.StandardError.ReadToEndAsync();
            if (!proceso.WaitForExit(iSegundosMaximo * 1000)) { proceso.Kill(true); proceso.WaitForExit(); }
            Task.WaitAll(tareaSalida, tareaErrores);
            return (proceso.ExitCode, tareaSalida.Result);
        }
    }
}
