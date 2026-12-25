using System.Collections.Concurrent;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using MisFotos.Datos;

namespace MisFotos.Servicios
{
    // Comentario: Importa carpetas y ZIP de Google Takeout sin descomprimirlos ni modificarlos.
    // Primero lee las fichas .json de TODOS los orígenes (la foto y su ficha pueden venir en ZIP distintos)
    // y después copia las fotos. Se puede parar y repetir: lo ya importado se salta.
    public class ServicioImportacion(ServicioFotos servicioFotos, ServicioAjustes servicioAjustes, ILogger<ServicioImportacion> registro)
    {
        // Comentario: Una foto pendiente dentro de un ZIP o de una carpeta.
        private class Entrada
        {
            public string strOrigen = "";       // ZIP o carpeta que se eligió
            public string strRuta = "";         // ruta completa del archivo, o nombre dentro del ZIP
            public string strGrupo = "";        // exportación a la que pertenece (los ZIP -001, -002... son la misma)
            public string strCarpeta = "";      // carpeta de Google Fotos: «Fotos del 2015», «Viaje a Portugal»...
            public string strNombre = "";
            public long lBytes;
            public DateTime dtModificada;
            public bool bGoogle;
            public Entrada? pareja;             // foto en movimiento: la foto a la que acompaña este vídeo
            public string FuncionClave() => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{strOrigen}|{strRuta}|{lBytes}".ToLowerInvariant())));
        }

        private class Ficha
        {
            public string strTitulo = "";
            public DateTime? dtUtc;
            public double? dLatitud;
            public double? dLongitud;
            public string strDescripcion = "";
            public bool bFavorita;
            public bool bArchivada;
            public bool bPapelera;
        }

        // ================= Estado que enseña la pantalla =================
        public bool bEnMarcha { get; private set; }
        public string strFase { get; private set; } = "";
        public string strError { get; private set; } = "";
        public int iTotal { get; private set; }
        public long lBytesTotal { get; private set; }
        public DateTime dtInicio { get; private set; }
        public DateTime? dtFin { get; private set; }
        private int m_iHechas, m_iNuevas, m_iRepetidas, m_iFallos, m_iSaltadas, m_iFichas;
        private long m_lBytes;
        public int iHechas => m_iHechas;
        public int iNuevas => m_iNuevas;
        public int iRepetidas => m_iRepetidas;
        public int iFallos => m_iFallos;
        public int iSaltadas => m_iSaltadas;
        public int iFichas => m_iFichas;
        public long lBytes => Interlocked.Read(ref m_lBytes);
        public ConcurrentQueue<string> colaFallos { get; private set; } = new();

        private CancellationTokenSource? m_cancelacion;
        private readonly object m_cerrojo = new();

        public void FuncionEmpezar(List<string> lstOrigenes)
        {
            lock (m_cerrojo)
            {
                if (bEnMarcha) throw new InvalidOperationException("Ya hay una importación en marcha.");
                bEnMarcha = true;
            }
            strError = ""; strFase = "Preparando"; iTotal = 0; lBytesTotal = 0; dtInicio = DateTime.Now; dtFin = null;
            m_iHechas = m_iNuevas = m_iRepetidas = m_iFallos = m_iSaltadas = m_iFichas = 0; m_lBytes = 0; colaFallos = new();
            m_cancelacion = new CancellationTokenSource();
            CancellationToken cancelacion = m_cancelacion.Token;
            _ = Task.Run(async () =>
            {
                try
                {
                    await FuncionImportarAsync(lstOrigenes, cancelacion);
                    strFase = "Terminada";
                }
                catch (OperationCanceledException) { strFase = "Parada"; }
                catch (Exception ex)
                {
                    registro.LogError(ex, "Importación interrumpida");
                    strFase = "Interrumpida"; strError = ex.Message;
                }
                finally { dtFin = DateTime.Now; bEnMarcha = false; }
            });
        }

        public void FuncionParar() => m_cancelacion?.Cancel();

        // Comentario: Busca Takeouts: ZIP «takeout-*.zip» y carpetas de Google Fotos en los sitios habituales de cada disco.
        public static List<string> FuncionBuscarTakeouts()
        {
            List<string> lstEncontrados = new();
            EnumerationOptions opciones = new() { IgnoreInaccessible = true };
            List<string> lstLugares = new() { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads") };
            foreach (DriveInfo disco in DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType is DriveType.Fixed or DriveType.Removable))
            {
                if (!disco.IsReady) continue;
                lstLugares.Add(disco.RootDirectory.FullName);
                lstLugares.AddRange(Directory.EnumerateDirectories(disco.RootDirectory.FullName, "*", opciones));
            }
            foreach (string strLugar in lstLugares.Where(Directory.Exists))
            {
                lstEncontrados.AddRange(Directory.EnumerateFiles(strLugar, "takeout-*.zip", opciones));
                // Comentario: La raíz del disco no cuenta: la propia biblioteca puede llamarse «Google Fotos».
                if (Path.GetPathRoot(strLugar) != strLugar && FuncionEsCarpetaGoogle(strLugar)) lstEncontrados.Add(strLugar);
            }
            return lstEncontrados.Distinct(StringComparer.OrdinalIgnoreCase).Order().ToList();
        }

        private static bool FuncionEsCarpetaGoogle(string strCarpeta) =>
            new[] { "Google Fotos", "Google Photos", @"Takeout\Google Fotos", @"Takeout\Google Photos" }.Any(s => Directory.Exists(Path.Combine(strCarpeta, s)));

        // ================= Importación =================

        private async Task FuncionImportarAsync(List<string> lstOrigenes, CancellationToken cancelacion)
        {
            servicioFotos.FuncionLimpiarTemporales();
            List<Entrada> lstEntradas = new();
            Dictionary<string, Ficha> dicFichas = new();
            Dictionary<string, string> dicAlbumes = new();

            foreach (string strOrigen in lstOrigenes)
            {
                strFase = $"Leyendo fichas de {Path.GetFileName(strOrigen.TrimEnd('\\'))}";
                if (File.Exists(strOrigen)) FuncionLeerZip(strOrigen, lstEntradas, dicFichas, dicAlbumes, cancelacion);
                else if (Directory.Exists(strOrigen)) FuncionLeerCarpeta(strOrigen, lstEntradas, dicFichas, dicAlbumes, cancelacion);
                else throw new FileNotFoundException($"No existe {strOrigen}");
            }

            strFase = "Comprobando lo que ya está importado";
            Dictionary<string, int> dicImportados = FuncionLeerImportados();
            ConcurrentDictionary<Entrada, int> dicIds = new();
            List<Entrada> lstPendientes = new();
            foreach (Entrada entrada in lstEntradas)
            {
                if (dicImportados.TryGetValue(entrada.FuncionClave(), out int iFoto)) { dicIds[entrada] = iFoto; m_iSaltadas++; }
                else lstPendientes.Add(entrada);
            }
            FuncionEmparejarMovimiento(lstEntradas, dicFichas);
            iTotal = lstPendientes.Count;
            lBytesTotal = lstPendientes.Sum(e => e.lBytes);

            // Comentario: Se deja un margen de 5 GB. Con fotos repetidas se ocupará menos de lo calculado.
            long lLibre = new DriveInfo(Path.GetPathRoot(servicioAjustes.strRutaActual)!).AvailableFreeSpace;
            if (lBytesTotal > lLibre - 5L * 1024 * 1024 * 1024)
                throw new IOException($"No cabe en {servicioAjustes.strRutaActual}: harían falta {lBytesTotal / 1e9:0} GB y hay {lLibre / 1e9:0} GB libres. Cambia la carpeta en Ajustes.");

            // Comentario: Primero las fotos y después sus vídeos en movimiento, que necesitan saber a qué foto van.
            strFase = "Importando fotos y vídeos";
            await FuncionTandaAsync(lstPendientes.Where(e => e.pareja == null), dicFichas, dicAlbumes, dicIds, cancelacion);
            strFase = "Importando fotos en movimiento";
            await FuncionTandaAsync(lstPendientes.Where(e => e.pareja != null), dicFichas, dicAlbumes, dicIds, cancelacion);
        }

        private async Task FuncionTandaAsync(IEnumerable<Entrada> lstTanda, Dictionary<string, Ficha> dicFichas, Dictionary<string, string> dicAlbumes, ConcurrentDictionary<Entrada, int> dicIds, CancellationToken cancelacion)
        {
            // Comentario: Uno lee del disco (un disco duro rinde más leyendo seguido) y varios analizan y guardan.
            using CancellationTokenSource enlazada = CancellationTokenSource.CreateLinkedTokenSource(cancelacion);
            CancellationToken interna = enlazada.Token;
            Channel<(Entrada, string, string)> canal = Channel.CreateBounded<(Entrada, string, string)>(8);

            Task tareaLeer = Task.Run(async () =>
            {
                try
                {
                    foreach (IGrouping<string, Entrada> grupo in lstTanda.GroupBy(e => e.strOrigen))
                    {
                        using ZipArchive? zip = File.Exists(grupo.Key) ? ZipFile.OpenRead(grupo.Key) : null;
                        Dictionary<string, ZipArchiveEntry>? dicZip = null;
                        if (zip != null)
                        {
                            dicZip = new();
                            foreach (ZipArchiveEntry pieza in zip.Entries) dicZip[pieza.FullName] = pieza;
                        }
                        foreach (Entrada entrada in grupo)
                        {
                            interna.ThrowIfCancellationRequested();
                            try
                            {
                                await using Stream flujo = dicZip != null ? dicZip[entrada.strRuta].Open()
                                    : new FileStream(entrada.strRuta, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.SequentialScan | FileOptions.Asynchronous);
                                (string strTemporal, string strHash) = await servicioFotos.FuncionCopiarTemporalAsync(flujo, interna);
                                await canal.Writer.WriteAsync((entrada, strTemporal, strHash), interna);
                            }
                            catch (Exception ex) when (ex is not OperationCanceledException)
                            {
                                // Comentario: Un disco lleno no es fallo de una foto: se para todo.
                                if (new DriveInfo(Path.GetPathRoot(servicioAjustes.strRutaActual)!).AvailableFreeSpace < 1L << 30) throw;
                                FuncionApuntarFallo(entrada, ex.Message);
                            }
                        }
                    }
                }
                finally { canal.Writer.Complete(); }
            });

            Task[] arrGuardar = Enumerable.Range(0, 4).Select(_ => Task.Run(async () =>
            {
                try
                {
                    await foreach ((Entrada entrada, string strTemporal, string strHash) in canal.Reader.ReadAllAsync())
                    {
                        // Comentario: Al parar se vacía la cola borrando sus temporales.
                        if (interna.IsCancellationRequested) { File.Delete(strTemporal); continue; }
                        try { FuncionGuardarEntrada(entrada, strTemporal, strHash, dicFichas, dicAlbumes, dicIds); }
                        catch (Exception ex) when (ex is not MySqlConnector.MySqlException) { FuncionApuntarFallo(entrada, ex.Message); }
                    }
                }
                catch { enlazada.Cancel(); throw; }
            })).ToArray();

            try { await Task.WhenAll(arrGuardar); }
            catch
            {
                try { await tareaLeer; } catch (OperationCanceledException) { }
                throw;
            }
            await tareaLeer;
        }

        private void FuncionGuardarEntrada(Entrada entrada, string strTemporal, string strHash, Dictionary<string, Ficha> dicFichas, Dictionary<string, string> dicAlbumes, ConcurrentDictionary<Entrada, int> dicIds)
        {
            Ficha? ficha = FuncionBuscarFicha(entrada, dicFichas);
            string strClaveCarpeta = $"{entrada.strGrupo}|{entrada.strCarpeta}".ToLowerInvariant();
            bool bAnual = Regex.IsMatch(entrada.strCarpeta, @"^(Fotos de[l]?|Photos from) (\d{4})$");
            bool bPapelera = entrada.strCarpeta is "Papelera" or "Trash" or "Bin";
            bool bArchivo = entrada.strCarpeta is "Archivo" or "Archive" or "Carpeta privada" or "Locked Folder";
            string strAlbum = "";
            if (entrada.bGoogle && entrada.strCarpeta.Length > 0 && !bAnual && !bPapelera && !bArchivo)
                strAlbum = dicAlbumes.TryGetValue(strClaveCarpeta, out string? strTitulo) && strTitulo.Trim().Length > 0 ? strTitulo : entrada.strCarpeta;

            // Comentario: Sin ficha, el año de la carpeta orienta mejor que la fecha del ZIP (que es la de la exportación).
            DateTime dtArchivo = entrada.dtModificada;
            if (bAnual && int.TryParse(entrada.strCarpeta[^4..], out int iAnio) && iAnio > 1980 && dtArchivo.Year != iAnio) dtArchivo = new DateTime(iAnio, 1, 1, 12, 0, 0);

            int iPareja = 0;
            if (entrada.pareja != null) dicIds.TryGetValue(entrada.pareja, out iPareja);
            ResultadoGuardar? resultado = servicioFotos.FuncionGuardar(strTemporal, strHash, new DatosOrigen
            {
                strNombre = entrada.strNombre,
                dtFichaUtc = ficha?.dtUtc,
                dtArchivo = dtArchivo,
                dLatitud = ficha?.dLatitud,
                dLongitud = ficha?.dLongitud,
                strDescripcion = ficha?.strDescripcion ?? "",
                bFavorita = ficha?.bFavorita ?? false,
                bArchivada = bArchivo || (ficha?.bArchivada ?? false),
                bPapelera = bPapelera || (ficha?.bPapelera ?? false),
                strAlbum = strAlbum,
                iParejaId = iPareja,
                bImportacion = true
            });

            int iId = resultado?.iId ?? 0;
            dicIds[entrada] = iId;
            using (AccesoBD accesoBD = new()) accesoBD.EjecutarSQL($"insert ignore into importados (clave, foto_id) values ('{entrada.FuncionClave()}', {iId})");
            if (resultado == null) Interlocked.Increment(ref m_iSaltadas);
            else if (resultado.bRepetida) Interlocked.Increment(ref m_iRepetidas);
            else Interlocked.Increment(ref m_iNuevas);
            Interlocked.Increment(ref m_iHechas);
            Interlocked.Add(ref m_lBytes, entrada.lBytes);
        }

        private void FuncionApuntarFallo(Entrada entrada, string strMotivo)
        {
            Interlocked.Increment(ref m_iFallos);
            Interlocked.Increment(ref m_iHechas);
            Interlocked.Add(ref m_lBytes, entrada.lBytes);
            if (colaFallos.Count < 500) colaFallos.Enqueue($"{entrada.strCarpeta}\\{entrada.strNombre}: {strMotivo}");
        }

        private static Dictionary<string, int> FuncionLeerImportados()
        {
            using AccesoBD accesoBD = new();
            Dictionary<string, int> dicImportados = new();
            foreach (System.Data.DataRow fila in accesoBD.ObtenerDataTable("select clave, foto_id from importados").Rows)
                dicImportados[(string)fila["clave"]] = Convert.ToInt32(fila["foto_id"]);
            return dicImportados;
        }

        // ================= Lectura de los orígenes =================

        private void FuncionLeerZip(string strZip, List<Entrada> lstEntradas, Dictionary<string, Ficha> dicFichas, Dictionary<string, string> dicAlbumes, CancellationToken cancelacion)
        {
            // Comentario: takeout-20261028T233035Z-1-001.zip y ...-2-001.zip son trozos de la misma exportación.
            string strNombreZip = Path.GetFileNameWithoutExtension(strZip);
            Match trozo = Regex.Match(strNombreZip, @"^(takeout-\d{8}T\d{6}Z)", RegexOptions.IgnoreCase);
            string strGrupo = trozo.Success ? trozo.Value : strZip;
            using ZipArchive zip = ZipFile.OpenRead(strZip);
            foreach (ZipArchiveEntry pieza in zip.Entries)
            {
                cancelacion.ThrowIfCancellationRequested();
                if (pieza.Name.Length == 0) continue;
                FuncionClasificar(new Entrada { strOrigen = strZip, strRuta = pieza.FullName, strGrupo = strGrupo, strNombre = pieza.Name, lBytes = pieza.Length, dtModificada = pieza.LastWriteTime.DateTime },
                    pieza.FullName.Replace('/', '\\'), trozo.Success, pieza.Open, lstEntradas, dicFichas, dicAlbumes);
            }
        }

        private void FuncionLeerCarpeta(string strCarpeta, List<Entrada> lstEntradas, Dictionary<string, Ficha> dicFichas, Dictionary<string, string> dicAlbumes, CancellationToken cancelacion)
        {
            // Comentario: Nunca importar la propia biblioteca sobre sí misma.
            string strBiblioteca = servicioAjustes.strRutaActual.TrimEnd('\\') + "\\";
            string strCompleta = Path.GetFullPath(strCarpeta).TrimEnd('\\') + "\\";
            if (strCompleta.StartsWith(strBiblioteca, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Esa carpeta es la de Mis Fotos: ya está dentro.");
            EnumerationOptions opciones = new() { RecurseSubdirectories = true, IgnoreInaccessible = true };
            foreach (FileInfo archivo in new DirectoryInfo(strCompleta).EnumerateFiles("*", opciones))
            {
                cancelacion.ThrowIfCancellationRequested();
                if (archivo.FullName.StartsWith(strBiblioteca, StringComparison.OrdinalIgnoreCase)) continue;
                FuncionClasificar(new Entrada { strOrigen = strCarpeta, strRuta = archivo.FullName, strGrupo = strCarpeta, strNombre = archivo.Name, lBytes = archivo.Length, dtModificada = archivo.LastWriteTime },
                    archivo.FullName, false, archivo.OpenRead, lstEntradas, dicFichas, dicAlbumes);
            }
        }

        // Comentario: Decide si es ficha, foto o algo que no interesa, y en qué carpeta de Google Fotos está.
        private void FuncionClasificar(Entrada entrada, string strRutaCompleta, bool bZipTakeout, Func<Stream> funAbrir, List<Entrada> lstEntradas, Dictionary<string, Ficha> dicFichas, Dictionary<string, string> dicAlbumes)
        {
            Match google = Regex.Match(strRutaCompleta, @"(?:^|\\)Google (?:Fotos|Photos)\\(.*)$", RegexOptions.IgnoreCase);
            entrada.bGoogle = google.Success;
            // Comentario: Un Takeout puede traer también Drive, correo...: aquí solo interesa Google Fotos.
            if (bZipTakeout && !google.Success) return;
            entrada.strCarpeta = Path.GetDirectoryName(google.Success ? google.Groups[1].Value : strRutaCompleta) ?? "";

            if (entrada.strNombre.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                if (entrada.lBytes > 5_000_000) return;
                try
                {
                    using Stream flujo = funAbrir();
                    using JsonDocument documento = JsonDocument.Parse(flujo);
                    FuncionLeerFicha(entrada, documento.RootElement, dicFichas, dicAlbumes);
                }
                catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException or ArgumentOutOfRangeException) { registro.LogWarning("Ficha ilegible: {Nombre}", entrada.strNombre); }
                return;
            }
            if (entrada.lBytes > 0 && ServicioMetadatos.FuncionPuedeSerFoto(entrada.strNombre)) lstEntradas.Add(entrada);
        }

        private void FuncionLeerFicha(Entrada entrada, JsonElement raiz, Dictionary<string, Ficha> dicFichas, Dictionary<string, string> dicAlbumes)
        {
            if (raiz.ValueKind != JsonValueKind.Object || !raiz.TryGetProperty("title", out JsonElement titulo) || titulo.ValueKind != JsonValueKind.String) return;
            string strTitulo = titulo.GetString() ?? "";
            if (!raiz.TryGetProperty("photoTakenTime", out JsonElement hecha))
            {
                // Comentario: metadatos.json de un álbum.
                dicAlbumes[$"{entrada.strGrupo}|{entrada.strCarpeta}".ToLowerInvariant()] = strTitulo;
                return;
            }
            Ficha ficha = new() { strTitulo = strTitulo };
            if (hecha.TryGetProperty("timestamp", out JsonElement marca) && long.TryParse(marca.GetString(), out long lSegundos))
                ficha.dtUtc = DateTimeOffset.FromUnixTimeSeconds(lSegundos).UtcDateTime;
            if (raiz.TryGetProperty("geoData", out JsonElement lugar) && lugar.TryGetProperty("latitude", out JsonElement latitud) && lugar.TryGetProperty("longitude", out JsonElement longitud)
                && (latitud.GetDouble() != 0 || longitud.GetDouble() != 0))
            {
                ficha.dLatitud = latitud.GetDouble();
                ficha.dLongitud = longitud.GetDouble();
            }
            ficha.strDescripcion = raiz.TryGetProperty("description", out JsonElement descripcion) ? descripcion.GetString() ?? "" : "";
            bool FuncionMarcada(string strClave) => raiz.TryGetProperty(strClave, out JsonElement e) && e.ValueKind == JsonValueKind.True;
            ficha.bFavorita = FuncionMarcada("favorited");
            ficha.bArchivada = FuncionMarcada("archived");
            ficha.bPapelera = FuncionMarcada("trashed");

            // Comentario: «IMG_1.jpg.supplemental-metadata(1).json» es la ficha de «IMG_1(1).jpg».
            Match nombre = Regex.Match(entrada.strNombre[..^5], @"^(.*?)(?:\((\d+)\))?$");
            dicFichas[FuncionClaveFicha(entrada, nombre.Groups[1].Value, nombre.Groups[2].Value)] = ficha;
            m_iFichas++;
        }

        private static string FuncionClaveFicha(Entrada entrada, string strBase, string strNumero) => $"{entrada.strGrupo}|{entrada.strCarpeta}|{strBase}|{strNumero}".ToLowerInvariant();

        private static Ficha? FuncionBuscarFicha(Entrada entrada, Dictionary<string, Ficha> dicFichas)
        {
            // Comentario: El vídeo de una foto en movimiento usa la ficha de su foto.
            if (entrada.pareja != null) return FuncionBuscarFicha(entrada.pareja, dicFichas);
            Ficha? ficha = FuncionBuscarPorNombre(entrada, entrada.strNombre, dicFichas);
            if (ficha != null) return ficha;
            // Comentario: Las editadas («IMG_1-editado.jpg») usan la ficha de la original.
            string strSinEditar = Regex.Replace(entrada.strNombre, @"-(editado|editada|edited)(?=(\(\d+\))?(\.|$))", "", RegexOptions.IgnoreCase);
            return strSinEditar == entrada.strNombre ? null : FuncionBuscarPorNombre(entrada, strSinEditar, dicFichas);
        }

        private static Ficha? FuncionBuscarPorNombre(Entrada entrada, string strNombre, Dictionary<string, Ficha> dicFichas)
        {
            Ficha? ficha = FuncionBuscarRecortada(entrada, strNombre, "", dicFichas);
            if (ficha != null) return ficha;
            Match numerada = Regex.Match(strNombre, @"^(.*)\((\d+)\)(\.[^.]*)?$");
            return numerada.Success ? FuncionBuscarRecortada(entrada, numerada.Groups[1].Value + numerada.Groups[3].Value, numerada.Groups[2].Value, dicFichas) : null;
        }

        // Comentario: Google recorta los nombres largos de las fichas: se prueba desde el nombre entero hacia atrás.
        private static Ficha? FuncionBuscarRecortada(Entrada entrada, string strNombre, string strNumero, Dictionary<string, Ficha> dicFichas)
        {
            string strEntero = strNombre + ".supplemental-metadata";
            int iMinimo = Math.Min(strNombre.Length, 45);
            for (int iLargo = strEntero.Length; iLargo >= iMinimo; iLargo--)
                if (dicFichas.TryGetValue(FuncionClaveFicha(entrada, strEntero[..iLargo], strNumero), out Ficha? ficha)) return ficha;
            return null;
        }

        // Comentario: Fotos en movimiento del iPhone: IMG_1.HEIC trae al lado un IMG_1.MP4 sin ficha propia.
        // Al guardarlo se comprueba además que dura pocos segundos.
        private static void FuncionEmparejarMovimiento(List<Entrada> lstEntradas, Dictionary<string, Ficha> dicFichas)
        {
            static string FuncionClaveBase(Entrada e) => $"{e.strGrupo}|{e.strCarpeta}|{Path.GetFileNameWithoutExtension(e.strNombre)}".ToLowerInvariant();
            Dictionary<string, Entrada> dicFotos = new();
            foreach (Entrada foto in lstEntradas.Where(e => ServicioMetadatos.arrImagenes.Contains(ServicioMetadatos.FuncionExtension(e.strNombre))))
                dicFotos.TryAdd(FuncionClaveBase(foto), foto);
            foreach (Entrada video in lstEntradas.Where(e => ServicioMetadatos.arrVideos.Contains(ServicioMetadatos.FuncionExtension(e.strNombre))))
                if (dicFotos.TryGetValue(FuncionClaveBase(video), out Entrada? foto) && FuncionBuscarPorNombre(video, video.strNombre, dicFichas) == null) video.pareja = foto;
        }
    }
}
