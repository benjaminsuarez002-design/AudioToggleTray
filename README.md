# Audio Toggle Tray

[Descargar el instalador para Windows](https://github.com/benjaminsuarez002-design/AudioToggleTray/releases/latest/download/AudioToggleTray-Setup.exe)

Requiere Windows y .NET Framework 4.8. Abrí la app desde la bandeja, marcá las salidas que quieras usar y presioná F12 para alternar. Podés cambiar la tecla en la ventana de configuración.

La rotación omite dispositivos desconectados. Si Windows cambia la salida o el micrófono a un dispositivo recién conectado, la app intenta recuperar la selección anterior mientras siga disponible.

## Actualizaciones

Al iniciar y cada seis horas consulta la última versión estable en GitHub. Si hay una más nueva, verifica la firma RSA del manifiesto y el SHA-256 del ejecutable, reemplaza la app y la reinicia. Conserva los ajustes en `%LOCALAPPDATA%\AudioToggleTray`.

## Compilación y publicación

Con el SDK de .NET y las referencias de .NET Framework 4.8, ejecutá `dotnet build -c Release`. Copiá AudioToggleTray.exe a `../../outputs` respecto del proyecto. Compilá setup.iss con Inno Setup 6.

Para cada versión incrementá AssemblyVersion y AssemblyFileVersion antes de compilar. Ejecutá Sign-Release.ps1 en la cuenta de Windows que tiene la clave privada y publicá AudioToggleTray.exe, AudioToggleTray-Setup.exe, version.txt y version.sig en la misma versión estable de GitHub Releases.
