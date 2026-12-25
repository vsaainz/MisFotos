using System.Globalization;
using MisFotos.Components;
using MisFotos.Datos;
using MisFotos.Servicios;

var builder = WebApplication.CreateBuilder(args);

// Comentario: Todo en español de España.
CultureInfo culturaEspana = new("es-ES");
CultureInfo.DefaultThreadCurrentCulture = culturaEspana;
CultureInfo.DefaultThreadCurrentUICulture = culturaEspana;

// Comentario: Conexión a la MySQL de Mis Fotos (3310) y creación de las tablas que falten.
AccesoBD.strCadenaConexion = builder.Configuration["BaseDatos:strCadenaConexion"] ?? "";
InicializadorBD.FuncionCrearTablas(builder.Environment.ContentRootPath);

// Comentario: Sin límite de tamaño al subir (vídeos de varios GB).
builder.WebHost.ConfigureKestrel(opciones => opciones.Limits.MaxRequestBodySize = null);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSingleton<ServicioAjustes>();
builder.Services.AddSingleton<ServicioMetadatos>();
builder.Services.AddSingleton<ServicioFotos>();
builder.Services.AddSingleton<ServicioImportacion>();
builder.Services.AddSingleton<ServicioTraslado>();
builder.Services.AddSingleton<ServicioMiniaturas>();
builder.Services.AddHostedService(s => s.GetRequiredService<ServicioMiniaturas>());

var app = builder.Build();

// Comentario: La app no tiene contraseña: otra web abierta en el navegador no puede pedirle fotos ni darle órdenes.
app.Use(async (contexto, siguiente) =>
{
    string strSitio = contexto.Request.Headers["Sec-Fetch-Site"].ToString();
    bool bAbrirPagina = contexto.Request.Method == "GET" && contexto.Request.Headers["Sec-Fetch-Mode"] == "navigate" && contexto.Request.Headers["Sec-Fetch-Dest"] == "document";
    if (strSitio is "cross-site" or "same-site" && !bAbrirPagina)
    {
        contexto.Response.StatusCode = 403;
        return;
    }
    await siguiente();
});

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();
app.MapStaticAssets();
ApiFotos.FuncionMapear(app);
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
