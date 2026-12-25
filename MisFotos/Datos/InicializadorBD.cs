namespace MisFotos.Datos
{
    // Comentario: Al arrancar crea las tablas que falten ejecutando Datos/esquema.sql.
    public static class InicializadorBD
    {
        public static void FuncionCrearTablas(string strRutaContenido)
        {
            string strEsquema = File.ReadAllText(Path.Combine(strRutaContenido, "Datos", "esquema.sql"));
            // Comentario: Se quitan los comentarios y se separa por ';'.
            strEsquema = string.Join("\n", strEsquema.Split('\n').Where(l => !l.TrimStart().StartsWith("--")));
            using AccesoBD accesoBD = new();
            foreach (string strSentencia in strEsquema.Split(';'))
            {
                if (strSentencia.Trim().Length > 0) accesoBD.EjecutarSQL(strSentencia);
            }
        }
    }
}
