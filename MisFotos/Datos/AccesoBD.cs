using System.Data;
using System.Globalization;
using MySqlConnector;

namespace MisFotos.Datos
{
    // Comentario: Acceso a la base de datos MySQL con SQL escrita directamente.
    // Uso:
    //     using AccesoBD accesoBD = new();
    //     DataTable dtbDatos = accesoBD.ObtenerDataTable($"select * from clientes where id = {iId}");
    //     accesoBD.EjecutarSQL($"update clientes set nombre = '{AccesoBD.FuncionEscapar(strNombre)}' where id = {iId}");
    public class AccesoBD : IDisposable
    {
        // Comentario: La cadena se rellena al arrancar (Program.cs) desde appsettings.json.
        public static string strCadenaConexion = "";

        private readonly MySqlConnection m_conexion;

        public AccesoBD() : this(strCadenaConexion) { }

        // Comentario: Constructor con cadena propia (lo usa el inicializador para conectar sin base de datos).
        public AccesoBD(string strCadena)
        {
            m_conexion = new MySqlConnection(strCadena);
            m_conexion.Open();
        }

        // Comentario: Devuelve el resultado de una SELECT en un DataTable.
        public DataTable ObtenerDataTable(string strSql)
        {
            DataTable dtbDatos = new();
            using MySqlCommand comando = new(strSql, m_conexion);
            using MySqlDataReader lector = comando.ExecuteReader();
            dtbDatos.Load(lector);
            return dtbDatos;
        }

        // Comentario: Ejecuta INSERT / UPDATE / DELETE / CREATE. Devuelve las filas afectadas.
        public int EjecutarSQL(string strSql)
        {
            using MySqlCommand comando = new(strSql, m_conexion);
            return comando.ExecuteNonQuery();
        }

        // Comentario: Ejecuta un INSERT y devuelve el id autonumérico que se ha creado.
        public int EjecutarInsertar(string strSql)
        {
            using MySqlCommand comando = new(strSql, m_conexion);
            comando.ExecuteNonQuery();
            return (int)comando.LastInsertedId;
        }

        // Comentario: Devuelve el primer valor de la primera fila (o null).
        public object? ObtenerValor(string strSql)
        {
            using MySqlCommand comando = new(strSql, m_conexion);
            object? oValor = comando.ExecuteScalar();
            return oValor == DBNull.Value ? null : oValor;
        }

        public void Dispose()
        {
            m_conexion.Dispose();
        }

        // ================= Ayudas para escribir la SQL a mano =================

        // Comentario: Escapa comillas y barras para que un texto con apóstrofo (O'Donnell) no rompa la SQL.
        public static string FuncionEscapar(string? strTexto)
        {
            if (strTexto == null) return "";
            return strTexto.Replace("\\", "\\\\").Replace("'", "''");
        }

        // Comentario: Texto entre comillas o NULL si viene vacío.
        public static string FuncionTextoONulo(string? strTexto)
        {
            return string.IsNullOrWhiteSpace(strTexto) ? "NULL" : $"'{FuncionEscapar(strTexto.Trim())}'";
        }

        // Comentario: Número decimal con punto (MySQL no entiende la coma española).
        public static string FuncionDecimal(decimal decValor)
        {
            return decValor.ToString(CultureInfo.InvariantCulture);
        }

        // Comentario: Fecha entre comillas en formato MySQL, o NULL.
        public static string FuncionFecha(DateTime? dtFecha)
        {
            return dtFecha == null ? "NULL" : $"'{dtFecha.Value:yyyy-MM-dd HH:mm:ss}'";
        }

        // Comentario: Entero o NULL.
        public static string FuncionEnteroONulo(int? iValor)
        {
            return iValor == null || iValor == 0 ? "NULL" : iValor.Value.ToString();
        }

        // ================= Lectura cómoda de un DataRow =================

        public static string FuncionLeerTexto(DataRow fila, string strColumna)
        {
            return fila[strColumna] == DBNull.Value ? "" : Convert.ToString(fila[strColumna]) ?? "";
        }

        public static int FuncionLeerEntero(DataRow fila, string strColumna)
        {
            return fila[strColumna] == DBNull.Value ? 0 : Convert.ToInt32(fila[strColumna]);
        }

        public static int? FuncionLeerEnteroONulo(DataRow fila, string strColumna)
        {
            return fila[strColumna] == DBNull.Value ? null : Convert.ToInt32(fila[strColumna]);
        }

        public static decimal FuncionLeerDecimal(DataRow fila, string strColumna)
        {
            return fila[strColumna] == DBNull.Value ? 0 : Convert.ToDecimal(fila[strColumna]);
        }

        public static bool FuncionLeerBool(DataRow fila, string strColumna)
        {
            return fila[strColumna] != DBNull.Value && Convert.ToInt32(fila[strColumna]) == 1;
        }

        public static DateTime? FuncionLeerFecha(DataRow fila, string strColumna)
        {
            return fila[strColumna] == DBNull.Value ? null : Convert.ToDateTime(fila[strColumna]);
        }
    }
}

