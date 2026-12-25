# Arranca Mis Fotos entera: su MySQL (puerto 3310) y la web (http://localhost:5170).
# Es lo que lanza la tarjeta «Mis Fotos» de MisApps.
& (Join-Path $PSScriptRoot "arrancar_mysql.ps1")
Set-Location (Join-Path $PSScriptRoot "MisFotos")
dotnet run --no-launch-browser --launch-profile MisFotos
