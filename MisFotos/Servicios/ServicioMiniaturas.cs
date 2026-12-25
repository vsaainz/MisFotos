using System.Collections.Concurrent;
using System.Data;
using MisFotos.Datos;

namespace MisFotos.Servicios
{
    // Comentario: Va creando en segundo plano las miniaturas que faltan. Si la galería pide una antes, se hace al momento.
    public class ServicioMiniaturas(ServicioFotos servicioFotos, ServicioMetadatos servicioMetadatos, ILogger<ServicioMiniaturas> registro) : BackgroundService
    {
        private readonly SemaphoreSlim m_turnos = new(Math.Max(2, Environment.ProcessorCount / 2));
        private readonly ConcurrentDictionary<string, Lazy<Task>> m_enCurso = new();

        protected override async Task ExecuteAsync(CancellationToken cancelacion)
        {
            while (!cancelacion.IsCancellationRequested)
            {
                int iHechas = 0;
                try
                {
                    DataTable dtbPendientes;
                    using (AccesoBD accesoBD = new()) dtbPendientes = accesoBD.ObtenerDataTable("select * from fotos where miniatura = 0 order by id limit 40");
                    iHechas = dtbPendientes.Rows.Count;
                    await Task.WhenAll(dtbPendientes.Rows.Cast<DataRow>().Select(f => FuncionObtenerAsync(f, "m")));
                }
                catch (Exception ex) { registro.LogWarning(ex, "Fallo al crear miniaturas; se reintenta."); iHechas = 0; }
                if (iHechas == 0) await Task.Delay(3000, cancelacion);
            }
        }

        // Comentario: Devuelve la ruta del derivado («m» miniatura, «v» para ver, «c» vídeo convertido) creándolo si hace falta. Null si no se puede.
        public async Task<string?> FuncionObtenerAsync(DataRow fila, string strClase)
        {
            string strDestino = servicioFotos.FuncionRutaDerivado(fila, strClase);
            int iId = AccesoBD.FuncionLeerEntero(fila, "id");
            try
            {
                if (!File.Exists(strDestino))
                {
                    // Comentario: Si dos sitios piden la misma a la vez, se hace una sola vez.
                    Lazy<Task> tarea = m_enCurso.GetOrAdd(strDestino, _ => new Lazy<Task>(() => FuncionCrearAsync(fila, strClase, strDestino)));
                    try { await tarea.Value; }
                    finally { m_enCurso.TryRemove(strDestino, out _); }
                }
                if (strClase == "m" && AccesoBD.FuncionLeerEntero(fila, "miniatura") != 1) FuncionMarcar(iId, 1);
                return strDestino;
            }
            catch (Exception ex)
            {
                registro.LogWarning("No se puede crear «{Clase}» de la foto {Id}: {Error}", strClase, iId, ex.Message);
                if (strClase == "m") FuncionMarcar(iId, 2);
                return null;
            }
        }

        private async Task FuncionCrearAsync(DataRow fila, string strClase, string strDestino)
        {
            await m_turnos.WaitAsync();
            try
            {
                string strOriginal = servicioFotos.FuncionRutaOriginal(fila);
                string strExtension = AccesoBD.FuncionLeerTexto(fila, "extension");
                await Task.Run(() =>
                {
                    if (strClase == "c") servicioMetadatos.FuncionConvertirVideo(strOriginal, strDestino);
                    else if (strClase == "v") servicioMetadatos.FuncionCrearJpg(strOriginal, strExtension, strDestino, 3200, 3200);
                    else servicioMetadatos.FuncionCrearJpg(strOriginal, strExtension, strDestino, 900, 400);
                });
            }
            finally { m_turnos.Release(); }
        }

        private static void FuncionMarcar(int iId, int iEstado)
        {
            using AccesoBD accesoBD = new();
            accesoBD.EjecutarSQL($"update fotos set miniatura = {iEstado} where id = {iId}");
        }
    }
}
