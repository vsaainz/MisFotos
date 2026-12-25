using MisFotos.Datos;

namespace MisFotos.Servicios
{
    // Comentario: Ajustes de la app: en qué carpeta se guardan las fotos nuevas.
    public class ServicioAjustes
    {
        private readonly object m_cerrojo = new();
        private readonly Dictionary<int, string> m_rutas = new();

        // Comentario: Carpeta elegida ahora mismo y su id en la tabla rutas.
        public string strRutaActual { get; private set; } = "";
        public int iRutaActual { get; private set; }

        public ServicioAjustes(IConfiguration configuracion)
        {
            using AccesoBD accesoBD = new();
            string strRuta = Convert.ToString(accesoBD.ObtenerValor("select valor from ajustes where clave = 'ruta'")) ?? "";
            if (strRuta.Length == 0) strRuta = configuracion["Fotos:strRutaInicial"] ?? @"G:\MisFotos";
            FuncionCambiarRuta(strRuta);
        }

        // Comentario: Cambia la carpeta de las fotos nuevas. Comprueba antes que se puede escribir en ella.
        public void FuncionCambiarRuta(string strRuta)
        {
            strRuta = Path.GetFullPath(strRuta.Trim());
            Directory.CreateDirectory(strRuta);
            string strPrueba = Path.Combine(strRuta, $".prueba_{Guid.NewGuid():N}");
            File.WriteAllText(strPrueba, "");
            File.Delete(strPrueba);

            using AccesoBD accesoBD = new();
            string strSegura = AccesoBD.FuncionEscapar(strRuta);
            accesoBD.EjecutarSQL($"insert ignore into rutas (ruta) values ('{strSegura}')");
            int iRuta = Convert.ToInt32(accesoBD.ObtenerValor($"select id from rutas where ruta = '{strSegura}'"));
            accesoBD.EjecutarSQL($"replace into ajustes (clave, valor) values ('ruta', '{strSegura}')");
            lock (m_cerrojo)
            {
                m_rutas[iRuta] = strRuta;
                strRutaActual = strRuta;
                iRutaActual = iRuta;
            }
        }

        // Comentario: Carpeta que corresponde a un id de la tabla rutas.
        public string FuncionRuta(int iRuta)
        {
            lock (m_cerrojo)
            {
                if (m_rutas.TryGetValue(iRuta, out string? strRuta)) return strRuta;
                using AccesoBD accesoBD = new();
                strRuta = Convert.ToString(accesoBD.ObtenerValor($"select ruta from rutas where id = {iRuta}")) ?? "";
                m_rutas[iRuta] = strRuta;
                return strRuta;
            }
        }
    }
}
