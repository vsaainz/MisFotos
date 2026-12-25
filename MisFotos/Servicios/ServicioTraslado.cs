using System.Data;
using System.Security.Cryptography;
using MisFotos.Datos;

namespace MisFotos.Servicios
{
    // Comentario: Lleva las fotos que están en otras carpetas a la carpeta elegida en Ajustes.
    // Si es otro disco: copia, comprueba la huella y solo entonces quita la de antes.
    public class ServicioTraslado(ServicioFotos servicioFotos, ServicioAjustes servicioAjustes, ILogger<ServicioTraslado> registro)
    {
        public bool bEnMarcha { get; private set; }
        public int iTotal { get; private set; }
        public int iHechas { get; private set; }
        public int iFallos { get; private set; }
        public string strError { get; private set; } = "";
        private volatile bool m_bParar;
        private readonly object m_cerrojo = new();

        public int FuncionPendientes()
        {
            using AccesoBD accesoBD = new();
            return Convert.ToInt32(accesoBD.ObtenerValor($"select count(*) from fotos where ruta_id <> {servicioAjustes.iRutaActual}"));
        }

        public void FuncionParar() => m_bParar = true;

        public void FuncionEmpezar()
        {
            lock (m_cerrojo)
            {
                if (bEnMarcha) return;
                bEnMarcha = true;
            }
            m_bParar = false; iHechas = 0; iFallos = 0; strError = "";
            _ = Task.Run(() =>
            {
                try { FuncionTrasladar(); }
                catch (Exception ex) { registro.LogError(ex, "Traslado interrumpido"); strError = ex.Message; }
                finally { bEnMarcha = false; }
            });
        }

        private void FuncionTrasladar()
        {
            int iDestino = servicioAjustes.iRutaActual;
            string strDestino = servicioAjustes.strRutaActual;
            using AccesoBD accesoBD = new();
            DataTable dtbFotos = accesoBD.ObtenerDataTable($"select id, bytes from fotos where ruta_id <> {iDestino} order by id");
            iTotal = dtbFotos.Rows.Count;
            foreach (DataRow fila in dtbFotos.Rows)
            {
                if (m_bParar) return;
                if (new DriveInfo(Path.GetPathRoot(strDestino)!).AvailableFreeSpace < Convert.ToInt64(fila["bytes"]) + (1L << 30)) throw new IOException($"No queda sitio en {strDestino}.");
                try { servicioFotos.FuncionTrasladarFoto(AccesoBD.FuncionLeerEntero(fila, "id"), iDestino, strDestino); }
                catch (IOException ex) { iFallos++; strError = ex.Message; }
                iHechas++;
            }
        }
    }
}
