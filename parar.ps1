# Apaga bien la MySQL de Mis Fotos (3310). La web la para MisApps justo después.
$strMysqlBin = "C:\Program Files\MySQL\MySQL Server 8.4\bin"
$strAjustes = Get-Content (Join-Path $PSScriptRoot "MisFotos\appsettings.json") -Raw
# La clave va por variable de entorno para que no se vea en la lista de procesos.
$env:MYSQL_PWD = [regex]::Match($strAjustes, 'Password=([^;]+);').Groups[1].Value
& "$strMysqlBin\mysqladmin.exe" --host=127.0.0.1 --port=3310 -uroot shutdown
# Espera a que termine de cerrar los datos
for ($i = 0; $i -lt 12; $i++) {
    if (-not (Get-CimInstance Win32_Process -Filter "Name='mysqld.exe'" | Where-Object { $_.CommandLine -match 'mysql3310' })) { break }
    Start-Sleep -Seconds 1
}
