using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using MisFotos.Datos;

namespace MisFotos.Servicios
{
    // Comentario: Lo que se sabe de una foto por fuera (ficha de Google, álbum...) al guardarla.
    public class DatosOrigen
    {
        public string strNombre = "";
        public DateTime? dtFichaUtc;          // fecha de la ficha de Google
        public DateTime? dtArchivo;           // fecha de modificación, último recurso
        public double? dLatitud;
        public double? dLongitud;
        public string strDescripcion = "";
        public bool bFavorita;
        public bool bArchivada;
        public bool bPapelera;
        public string strAlbum = "";
        public int iAlbum;
        public int iParejaId;                 // foto en movimiento: id de la foto a la que pertenece este vídeo
        public bool bImportacion;             // en una importación no vuelven las borradas para siempre
    }

    public record ResultadoGuardar(int iId, bool bRepetida);

    // Comentario: Guarda las fotos en disco por año y mes, evita repetidas y hace las acciones de la galería.
    public class ServicioFotos(ServicioAjustes servicioAjustes, ServicioMetadatos servicioMetadatos)
    {
        // Comentario: Solo una foto a la vez entra en la base de datos (nombres de archivo y repetidas).
        private readonly object m_cerrojo = new();
        private const double dSegundosFotoMovimiento = 6;

        // ================= Guardar =================

        // Comentario: Copia un flujo a la carpeta temporal de la biblioteca y calcula su huella (SHA-256).
        public async Task<(string strTemporal, string strHash)> FuncionCopiarTemporalAsync(Stream flujo, CancellationToken cancelacion)
        {
            string strCarpeta = Path.Combine(servicioAjustes.strRutaActual, ".temporal");
            Directory.CreateDirectory(strCarpeta);
            string strTemporal = Path.Combine(strCarpeta, Guid.NewGuid().ToString("N"));
            try
            {
                using IncrementalHash huella = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                await using (FileStream salida = new(strTemporal, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 20, true))
                {
                    byte[] arrTrozo = new byte[1 << 20];
                    int iLeidos;
                    while ((iLeidos = await flujo.ReadAsync(arrTrozo, cancelacion)) > 0)
                    {
                        huella.AppendData(arrTrozo, 0, iLeidos);
                        await salida.WriteAsync(arrTrozo.AsMemory(0, iLeidos), cancelacion);
                    }
                }
                return (strTemporal, Convert.ToHexStringLower(huella.GetHashAndReset()));
            }
            catch
            {
                File.Delete(strTemporal);
                throw;
            }
        }

        // Comentario: Mete el temporal en la biblioteca. Devuelve null si no es foto ni vídeo o si se borró para siempre.
        public ResultadoGuardar? FuncionGuardar(string strTemporal, string strHash, DatosOrigen origen)
        {
            try
            {
                using AccesoBD accesoBD = new();
                lock (m_cerrojo)
                {
                    ResultadoGuardar? repetida = FuncionTratarRepetida(accesoBD, strHash, origen);
                    if (repetida != null) return repetida;
                    if (origen.bImportacion && accesoBD.ObtenerValor($"select 1 from borradas where hash = '{strHash}'") != null) return null;
                }

                // Comentario: El antivirus o Windows pueden tener el archivo cogido un instante: se espera a que lo suelten.
                FuncionReintentar(() => { using FileStream prueba = new(strTemporal, FileMode.Open, FileAccess.Read, FileShare.None); });
                DatosArchivo? datos = servicioMetadatos.FuncionLeer(strTemporal, origen.strNombre);
                if (datos == null) return null;
                (DateTime dtFecha, bool bFiable) = FuncionElegirFecha(datos, origen);

                lock (m_cerrojo)
                {
                    // Comentario: Mientras se leía puede haber entrado la misma foto por otro lado.
                    ResultadoGuardar? repetida = FuncionTratarRepetida(accesoBD, strHash, origen);
                    if (repetida != null) return repetida;

                    string strNombre = FuncionNombreSeguro(origen.strNombre, datos.strExtension);
                    string strRuta = servicioAjustes.strRutaActual;
                    string strArchivo = FuncionNombreLibre(strRuta, dtFecha, strNombre);
                    string strCompleta = Path.Combine(strRuta, strArchivo);
                    long lBytes = new FileInfo(strTemporal).Length;
                    Directory.CreateDirectory(Path.GetDirectoryName(strCompleta)!);
                    FuncionReintentar(() => File.Move(strTemporal, strCompleta));

                    bool bMovimiento = origen.iParejaId > 0 && datos.bVideo && datos.dDuracion <= dSegundosFotoMovimiento;
                    double? dLatitud = origen.dLatitud ?? datos.dLatitud;
                    double? dLongitud = origen.dLongitud ?? datos.dLongitud;
                    int iId;
                    try
                    {
                        iId = accesoBD.EjecutarInsertar($@"insert into fotos (ruta_id, archivo, nombre, extension, hash, bytes, tipo, fecha, fecha_fiable, ancho, alto, duracion,
                            latitud, longitud, camara, descripcion, favorita, archivada, papelera, es_movimiento) values (
                            {servicioAjustes.iRutaActual}, '{AccesoBD.FuncionEscapar(strArchivo)}', '{AccesoBD.FuncionEscapar(strNombre)}', '{datos.strExtension}', '{strHash}', {lBytes},
                            '{(datos.bVideo ? "V" : "F")}', {AccesoBD.FuncionFecha(dtFecha)}, {(bFiable ? 1 : 0)}, {datos.iAncho}, {datos.iAlto}, {FuncionNumero(datos.dDuracion)},
                            {FuncionNumero(dLatitud)}, {FuncionNumero(dLongitud)}, {AccesoBD.FuncionTextoONulo(datos.strCamara)}, {AccesoBD.FuncionTextoONulo(origen.strDescripcion)},
                            {(origen.bFavorita ? 1 : 0)}, {(origen.bArchivada ? 1 : 0)}, {(origen.bPapelera ? "now()" : "NULL")}, {(bMovimiento ? 1 : 0)})");
                    }
                    catch
                    {
                        // Comentario: Sin fila en la base de datos, el archivo quedaría perdido en el disco.
                        File.Delete(strCompleta);
                        throw;
                    }
                    if (bMovimiento) accesoBD.EjecutarSQL($"update fotos set movimiento_id = {iId} where id = {origen.iParejaId} and movimiento_id is null");
                    else FuncionAlbumDeOrigen(accesoBD, iId, origen);
                    return new ResultadoGuardar(iId, false);
                }
            }
            finally
            {
                try { FuncionReintentar(() => File.Delete(strTemporal)); }
                catch (IOException) { /* Comentario: se limpia al empezar la próxima importación */ }
            }
        }

        // Comentario: Repite una operación de disco hasta unos 10 segundos si el archivo está cogido por otro programa.
        private static void FuncionReintentar(Action accion)
        {
            for (int i = 1; ; i++)
            {
                try { accion(); return; }
                catch (Exception ex) when (i < 14 && (ex is IOException && (ex.HResult & 0xFFFF) is 32 or 33 || ex is UnauthorizedAccessException))
                {
                    // Comentario: Por si el que lo tiene cogido es un lector nuestro que aún no se ha soltado.
                    if (i == 5) GC.Collect();
                    Thread.Sleep(Math.Min(100 * i, 1000));
                }
            }
        }

        // Comentario: Quita copias a medias de una importación cortada. Solo toca la carpeta .temporal de la app.
        public void FuncionLimpiarTemporales()
        {
            string strCarpeta = Path.Combine(servicioAjustes.strRutaActual, ".temporal");
            if (!Directory.Exists(strCarpeta)) return;
            foreach (FileInfo archivo in new DirectoryInfo(strCarpeta).EnumerateFiles().Where(a => a.LastWriteTime < DateTime.Now.AddHours(-1)))
                try { archivo.Delete(); } catch (IOException) { }
        }

        // Comentario: Si la foto ya está, solo se le suma lo nuevo que traiga (álbum, favorita, una fecha mejor).
        private ResultadoGuardar? FuncionTratarRepetida(AccesoBD accesoBD, string strHash, DatosOrigen origen)
        {
            DataTable dtbFoto = accesoBD.ObtenerDataTable($"select id, fecha_fiable, es_movimiento from fotos where hash = '{strHash}'");
            if (dtbFoto.Rows.Count == 0) return null;
            int iId = AccesoBD.FuncionLeerEntero(dtbFoto.Rows[0], "id");
            if (!AccesoBD.FuncionLeerBool(dtbFoto.Rows[0], "es_movimiento"))
            {
                FuncionAlbumDeOrigen(accesoBD, iId, origen);
                if (origen.bFavorita) accesoBD.EjecutarSQL($"update fotos set favorita = 1 where id = {iId}");
                if (!AccesoBD.FuncionLeerBool(dtbFoto.Rows[0], "fecha_fiable") && origen.dtFichaUtc != null)
                    FuncionCambiarFecha(accesoBD, iId, origen.dtFichaUtc.Value.ToLocalTime());
                // Comentario: Subida a mano de algo que estaba en la papelera: se recupera.
                if (!origen.bImportacion) accesoBD.EjecutarSQL($"update fotos set papelera = null where id = {iId}");
            }
            return new ResultadoGuardar(iId, true);
        }

        // Comentario: Orden: ficha de Google, datos de la foto, nombre. Si no hay nada, fecha del archivo y a «Revisar fechas».
        private static (DateTime, bool) FuncionElegirFecha(DatosArchivo datos, DatosOrigen origen)
        {
            if (origen.dtFichaUtc != null && ServicioMetadatos.FuncionFechaCreible(origen.dtFichaUtc.Value))
            {
                // Comentario: La ficha va en UTC. Si la foto trae la misma fecha con su hora local (viajes), esa es más exacta.
                if (datos.dtFecha != null && Math.Abs((datos.dtFecha.Value - origen.dtFichaUtc.Value).TotalHours) <= 14) return (datos.dtFecha.Value, true);
                return (origen.dtFichaUtc.Value.ToLocalTime(), true);
            }
            if (datos.dtFecha != null) return (datos.dtFecha.Value, true);
            DateTime? dtNombre = ServicioMetadatos.FuncionFechaDelNombre(origen.strNombre);
            if (dtNombre != null) return (dtNombre.Value, true);
            return (origen.dtArchivo ?? DateTime.Now, false);
        }

        private void FuncionAlbumDeOrigen(AccesoBD accesoBD, int iFoto, DatosOrigen origen)
        {
            int iAlbum = origen.iAlbum;
            if (iAlbum == 0 && origen.strAlbum.Length > 0) iAlbum = FuncionCrearAlbum(origen.strAlbum);
            if (iAlbum > 0) accesoBD.EjecutarSQL($"insert ignore into album_fotos (album_id, foto_id) values ({iAlbum}, {iFoto})");
        }

        private static string FuncionNombreSeguro(string strNombre, string strExtension)
        {
            foreach (char cMalo in Path.GetInvalidFileNameChars()) strNombre = strNombre.Replace(cMalo, '_');
            string strExtNombre = Path.GetExtension(strNombre);
            string strBase = Path.GetFileNameWithoutExtension(strNombre).Trim(' ', '.');
            if (strBase.Length == 0) strBase = "foto";
            if (strBase.Length > 120) strBase = strBase[..120];
            if (!ServicioMetadatos.FuncionPuedeSerFoto(strNombre) || strExtNombre.Length < 2) strExtNombre = "." + strExtension;
            return strBase + strExtNombre;
        }

        // Comentario: AAAA\MM\nombre.jpg y, si ya existe otra foto con ese nombre, nombre_2.jpg.
        private static string FuncionNombreLibre(string strRuta, DateTime dtFecha, string strNombre)
        {
            string strCarpeta = Path.Combine(dtFecha.ToString("yyyy"), dtFecha.ToString("MM"));
            string strArchivo = Path.Combine(strCarpeta, strNombre);
            for (int i = 2; File.Exists(Path.Combine(strRuta, strArchivo)); i++)
                strArchivo = Path.Combine(strCarpeta, $"{Path.GetFileNameWithoutExtension(strNombre)}_{i}{Path.GetExtension(strNombre)}");
            return strArchivo;
        }

        private static string FuncionNumero(double? dValor) => dValor == null || !double.IsFinite(dValor.Value) ? "NULL" : dValor.Value.ToString("0.#######", CultureInfo.InvariantCulture);

        // ================= Archivos en disco =================

        public DataRow? FuncionFila(int iId)
        {
            using AccesoBD accesoBD = new();
            DataTable dtbFoto = accesoBD.ObtenerDataTable($"select * from fotos where id = {iId}");
            return dtbFoto.Rows.Count == 0 ? null : dtbFoto.Rows[0];
        }

        public string FuncionRutaOriginal(DataRow fila) => Path.Combine(servicioAjustes.FuncionRuta(AccesoBD.FuncionLeerEntero(fila, "ruta_id")), AccesoBD.FuncionLeerTexto(fila, "archivo"));

        // Comentario: Archivos derivados: miniatura («m»), foto para ver («v») y vídeo convertido («c»). Se pueden rehacer siempre.
        public string FuncionRutaDerivado(DataRow fila, string strClase)
        {
            int iId = AccesoBD.FuncionLeerEntero(fila, "id");
            string strRuta = servicioAjustes.FuncionRuta(AccesoBD.FuncionLeerEntero(fila, "ruta_id"));
            return Path.Combine(strRuta, ".miniaturas", strClase, (iId / 1000).ToString(), $"{iId}.{(strClase == "c" ? "mp4" : "jpg")}");
        }

        // Comentario: Lleva una foto a otra carpeta de la biblioteca. Si algo falla, la de antes sigue en su sitio.
        public void FuncionTrasladarFoto(int iId, int iRutaDestino, string strRutaDestino)
        {
            lock (m_cerrojo)
            {
                DataRow? fila = FuncionFila(iId);
                if (fila == null || AccesoBD.FuncionLeerEntero(fila, "ruta_id") == iRutaDestino) return;
                string strAntes = FuncionRutaOriginal(fila);
                string strMiniatura = FuncionRutaDerivado(fila, "m");
                string strArchivo = FuncionNombreLibre(strRutaDestino, AccesoBD.FuncionLeerFecha(fila, "fecha")!.Value, AccesoBD.FuncionLeerTexto(fila, "nombre"));
                string strDespues = Path.Combine(strRutaDestino, strArchivo);
                Directory.CreateDirectory(Path.GetDirectoryName(strDespues)!);
                File.Copy(strAntes, strDespues);
                string strHash;
                using (FileStream flujo = File.OpenRead(strDespues)) strHash = Convert.ToHexStringLower(SHA256.HashData(flujo));
                if (strHash != AccesoBD.FuncionLeerTexto(fila, "hash"))
                {
                    File.Delete(strDespues);
                    throw new IOException($"La copia de {strAntes} no ha salido igual; se deja donde estaba.");
                }
                using AccesoBD accesoBD = new();
                accesoBD.EjecutarSQL($"update fotos set ruta_id = {iRutaDestino}, archivo = '{AccesoBD.FuncionEscapar(strArchivo)}', miniatura = 0 where id = {iId}");
                File.Delete(strAntes);
                if (File.Exists(strMiniatura)) File.Delete(strMiniatura);
            }
        }

        // ================= Acciones =================

        public int FuncionCrearAlbum(string strNombre)
        {
            strNombre = strNombre.Trim();
            if (strNombre.Length > 300) strNombre = strNombre[..300];
            if (strNombre.Length == 0) throw new ArgumentException("El álbum necesita un nombre.");
            using AccesoBD accesoBD = new();
            string strSeguro = AccesoBD.FuncionEscapar(strNombre);
            accesoBD.EjecutarSQL($"insert ignore into albumes (nombre) values ('{strSeguro}')");
            return Convert.ToInt32(accesoBD.ObtenerValor($"select id from albumes where nombre = '{strSeguro}'"));
        }

        public void FuncionAccion(int[] arrIds, string strAccion, string strValor)
        {
            if (arrIds.Length == 0) return;
            string strIds = string.Join(",", arrIds);
            using AccesoBD accesoBD = new();
            switch (strAccion)
            {
                case "favorita": accesoBD.EjecutarSQL($"update fotos set favorita = {(strValor == "1" ? 1 : 0)} where id in ({strIds})"); break;
                case "archivar": accesoBD.EjecutarSQL($"update fotos set archivada = {(strValor == "1" ? 1 : 0)} where id in ({strIds})"); break;
                case "papelera": accesoBD.EjecutarSQL($"update fotos set papelera = now() where id in ({strIds})"); break;
                case "restaurar": accesoBD.EjecutarSQL($"update fotos set papelera = null where id in ({strIds})"); break;
                case "album_anadir": accesoBD.EjecutarSQL($"insert ignore into album_fotos (album_id, foto_id) select {int.Parse(strValor)}, id from fotos where id in ({strIds})"); break;
                case "album_quitar": accesoBD.EjecutarSQL($"delete from album_fotos where album_id = {int.Parse(strValor)} and foto_id in ({strIds})"); break;
                case "fecha":
                    DateTime dtFecha = DateTime.Parse(strValor, CultureInfo.InvariantCulture);
                    lock (m_cerrojo) foreach (int iId in arrIds) FuncionCambiarFecha(accesoBD, iId, dtFecha);
                    break;
                case "borrar": FuncionBorrar(accesoBD, strIds); break;
                default: throw new ArgumentException($"Acción desconocida: {strAccion}");
            }
        }

        // Comentario: Cambia la fecha y lleva el archivo a la carpeta de su nuevo mes.
        private void FuncionCambiarFecha(AccesoBD accesoBD, int iId, DateTime dtFecha)
        {
            DataTable dtbFoto = accesoBD.ObtenerDataTable($"select * from fotos where id = {iId}");
            if (dtbFoto.Rows.Count == 0) return;
            DataRow fila = dtbFoto.Rows[0];
            string strRuta = servicioAjustes.FuncionRuta(AccesoBD.FuncionLeerEntero(fila, "ruta_id"));
            string strArchivo = AccesoBD.FuncionLeerTexto(fila, "archivo");
            string strAntes = Path.Combine(strRuta, strArchivo);
            string strMes = Path.Combine(dtFecha.ToString("yyyy"), dtFecha.ToString("MM"));
            if (Path.GetDirectoryName(strArchivo) != strMes && File.Exists(strAntes))
            {
                strArchivo = FuncionNombreLibre(strRuta, dtFecha, AccesoBD.FuncionLeerTexto(fila, "nombre"));
                Directory.CreateDirectory(Path.Combine(strRuta, strMes));
                File.Move(strAntes, Path.Combine(strRuta, strArchivo));
            }
            accesoBD.EjecutarSQL($"update fotos set fecha = {AccesoBD.FuncionFecha(dtFecha)}, fecha_fiable = 1, archivo = '{AccesoBD.FuncionEscapar(strArchivo)}' where id = {iId}");
        }

        // Comentario: Borrado definitivo. Solo se acepta lo que ya está en la papelera.
        private void FuncionBorrar(AccesoBD accesoBD, string strIds)
        {
            DataTable dtbFotos = accesoBD.ObtenerDataTable($@"select * from fotos where (id in ({strIds}) and papelera is not null)
                or id in (select movimiento_id from (select movimiento_id from fotos where id in ({strIds}) and papelera is not null and movimiento_id is not null) x)");
            foreach (DataRow fila in dtbFotos.Rows)
            {
                int iId = AccesoBD.FuncionLeerEntero(fila, "id");
                // Comentario: Si el archivo está abierto o el disco no está, salta el error y la foto sigue en la papelera.
                string strOriginal = FuncionRutaOriginal(fila);
                if (Directory.Exists(Path.GetDirectoryName(strOriginal))) File.Delete(strOriginal);
                else throw new IOException($"No se encuentra la carpeta de {strOriginal}. ¿Está conectado el disco?");
                foreach (string strClase in new[] { "m", "v", "c" })
                {
                    string strDerivado = FuncionRutaDerivado(fila, strClase);
                    if (File.Exists(strDerivado)) File.Delete(strDerivado);
                }
                accesoBD.EjecutarSQL($"insert ignore into borradas (hash) values ('{AccesoBD.FuncionLeerTexto(fila, "hash")}')");
                accesoBD.EjecutarSQL($"delete from album_fotos where foto_id = {iId}");
                accesoBD.EjecutarSQL($"delete from fotos where id = {iId}");
            }
        }
    }
}
