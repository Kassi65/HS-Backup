# HS-Backup

[English](README.md) · [Deutsch](README.de.md) · **Español** · [Français](README.fr.md)

**La copia de seguridad rápida para Windows.** HS-Backup copia carpetas y archivos **más del doble de rápido que Robocopy** y **unas siete veces más rápido que el Explorador de Windows**: en un disco externo, una memoria USB o una unidad de red ([mediciones](#velocidad)). Para ello copia varios archivos a la vez, lee cada carpeta una sola vez y copia los archivos grandes sin pasar por la caché de Windows.

La copia de seguridad es una copia normal con la misma estructura de carpetas y puede recuperarse en cualquier momento con el Explorador. Las siguientes ejecuciones solo copian lo nuevo o modificado.

<p>
  <img src="docs/screenshot-es-hell.png" alt="HS-Backup en apariencia clara después de una copia" width="49%">
  <img src="docs/screenshot-es-dunkel.png" alt="HS-Backup en apariencia oscura después de una copia" width="49%">
</p>

## Funciones

- Orígenes mediante arrastrar y soltar o cuadro de selección: carpetas completas con subcarpetas o archivos sueltos
- Copiar solo los archivos modificados y nuevos (predeterminado) o siempre todos
- Opcionalmente una carpeta por unidad (`Disk_C` …) y evaluación del bit de archivo
- Las fechas de las carpetas (creación y modificación) se toman del origen (se puede desactivar)
- Copia varios archivos a la vez (4 de forma predeterminada, de 1 a 32) con la función rápida de Windows `CopyFile2`
- Reintentos configurables si hay errores (p. ej. archivos bloqueados un momento o cortes de red)
- No quedan archivos a medio copiar al cancelar; se conservan las fechas; rutas largas (> 260 caracteres)
- Resultado por origen en la lista y un registro detallado de cada ejecución
- Varios trabajos de copia (`*.bu`), un acceso directo en el escritorio por trabajo
- Modo automático con códigos de salida para el Programador de tareas de Windows
- Programa de línea de comandos `HS-Backup-cli.exe`: copia sin ventana, orígenes y destino como parámetros, progreso en la consola
- Español, inglés, alemán y francés: sigue el idioma de Windows y se puede cambiar en cualquier momento (ventana, instalación, registros, línea de comandos)
- Apariencia clara y oscura (sigue a Windows de forma predeterminada), temas de contraste de Windows
- Accesible: contraste mínimo según WCAG 2.1 AA, la letra sigue el tamaño de texto de Windows, manejo completo con el teclado, mensajes de estado para lectores de pantalla
- Programa de 64 bits, sin necesidad de instalar entornos de ejecución

## Velocidad

Se midió la copia de **4.040 archivos con un total de 537 MB** (4.000 archivos pequeños de 1 a 64 KB en 220 carpetas y 40 archivos de 10 MB cada uno): primero en un destino vacío (*copiar*) y después una segunda vez sin cambios (*comprobar*: solo comparar, sin copiar). Tras cada ejecución se comprobó que todos los archivos estuvieran completos en el destino.

| Programa | Copiar local | Comprobar local | Copiar NAS | Comprobar NAS |
|---|---:|---:|---:|---:|
| **HS-Backup** (predeterminado: 4 a la vez) | **4,2 s** | 0,31 s | **109 s** | 2,0 s |
| **HS-Backup** (8 a la vez) | **4,1 s** | 0,30 s | **96 s** | 3,7 s |
| Robocopy | 9,0 s | 0,18 s | 144 s | 1,3 s |
| Robocopy `/MT:8` (8 hilos) | 4,7 s | 0,08 s | 82 s ⚠️ incompleto | – |
| Explorador de Windows | 31,0 s | 30,0 s¹ | interrumpido² | – |

- **Local:** de un SSD NVMe a un segundo SSD (SATA) en el mismo PC con Windows 11, mediana de tres ejecuciones. **NAS:** por la red doméstica a un NAS FRITZ!Box (Samba), una ejecución cada uno.
- Robocopy se ejecutó con las opciones que corresponden al comportamiento de HS-Backup: `/E /COPY:DAT /DCOPY:DAT /R:1 /W:1 /XJ /FFT`.
- ⚠️ Robocopy `/MT:8` informó de errores (código de salida 9) con el NAS en dos mediciones y **no había copiado todos los archivos**; solo otra ejecución los recuperó. HS-Backup copió todo en cada ejecución.
- ¹ El Explorador no puede copiar «solo los cambios» y sustituye todos los archivos en la segunda ejecución.
- ² La copia del Explorador (shell) al NAS se interrumpió con «Error de red inesperado».

**Resultado:** al copiar, HS-Backup es en local más del doble de rápido que Robocopy con la configuración predeterminada, algo más rápido que Robocopy con 8 hilos y unas siete veces más rápido que el Explorador. Hacia el NAS, HS-Backup es un tercio más rápido que Robocopy y, a diferencia de Robocopy `/MT:8`, completo. Al comprobar datos sin cambios, todos los programas excepto el Explorador terminan en una fracción de segundo o en pocos segundos.

**Consejo:** el ajuste *Copias simultáneas* (4 de forma predeterminada) se puede aumentar para unidades SSD y de red; en discos duros clásicos con platos giratorios, 1 suele ser lo más rápido.

## Descarga e instalación

Requisito: Windows 10 u 11 (64 bits). El .NET Framework 4.8 necesario viene incluido en Windows.

En [**Releases**](https://github.com/Kassi65/HS-Backup/releases/latest) encontrará:

| Archivo | Descripción |
|---|---|
| `HS-Backup_Setup.exe` | Instalador (recomendado) en español, inglés, alemán y francés. Instala sin derechos de administrador para el usuario actual u opcionalmente (con derechos de administrador) para todos; entrada en el menú Inicio, desinstalación desde *Configuración › Aplicaciones*. |
| `HS-Backup.zip` | Versión portátil: descomprimir y ejecutar `HS-Backup.exe`. |

> **Nota sobre SmartScreen:** el programa y el instalador no están firmados digitalmente. Por eso Windows puede mostrar en el primer inicio «Windows protegió su PC». Inícielo con *Más información › Ejecutar de todas formas*.

## Uso

1. Arrastre carpetas o archivos a la ventana (o haga clic en la zona de arrastre).
2. Elija la carpeta de destino y, si quiere, una *Subcarpeta en el destino* (p. ej. `HSBackup` o `PC-Oficina`) donde se guardará la copia; la línea *Ejemplo* muestra adónde irá.
3. Haga clic en **Iniciar copia de seguridad**.

El trabajo se guarda al iniciar (la primera vez: `%APPDATA%\HubeSoft\HS-Backup\default.bu`); en el siguiente inicio se vuelve a cargar el último trabajo utilizado. Los registros se guardan en `%LOCALAPPDATA%\HubeSoft\HS-Backup\Protokolle`.

### Idioma

El programa usa el idioma de Windows (inglés si no es uno de los cuatro). Cámbielo en el menú *Idioma*, o para un solo inicio con `/lang:de`, `/lang:en`, `/lang:es` o `/lang:fr`.

### Línea de comandos y Programador de tareas

```text
HS-Backup.exe                     abre el último trabajo utilizado
HS-Backup.exe trabajo.bu          abre el trabajo y lo inicia de inmediato
HS-Backup.exe trabajo.bu /auto    lo inicia y después cierra sin preguntar
HS-Backup.exe /?                  muestra la ayuda
```

Códigos de salida: `0` sin errores, `1` con errores, `2` cancelado, `3` trabajo no encontrado o no válido, `4` el trabajo ya está en ejecución.

### Programa de línea de comandos sin ventana

`HS-Backup-cli.exe` está junto a `HS-Backup.exe`, hace la copia sin ventana y muestra el progreso y el resultado en la consola. Los orígenes y el destino se pueden indicar directamente, sin necesidad de un archivo `.bu`. Con un archivo `.bu`, las opciones completan o sustituyen sus ajustes.

```text
HS-Backup-cli.exe trabajo.bu [opciones]
HS-Backup-cli.exe /source <ruta> [/source <ruta> …] /target <carpeta> [opciones]

/source <ruta>        carpeta (con subcarpetas) o archivo; se puede repetir
/target <carpeta>     carpeta de destino (unidad, carpeta o \\Servidor\Recurso)
/folder <nombre>      subcarpeta en el destino
/all                  copiar todos los archivos (predeterminado: solo modificados y nuevos)
/changed              copiar solo los archivos modificados y nuevos
/drivefolders         una carpeta por unidad en el destino (Disk_C …)
/archivebit           evaluar el bit de archivo y restablecerlo
/foldertime           conservar las fechas de las carpetas del origen (predeterminado)
/nofoldertime         no conservar las fechas de las carpetas
/errorlimit <n>       cancelar tras más de n errores (predeterminado 1000)
/retries <n>          reintentos por archivo tras un error, 0–100 (predeterminado 1)
/parallel <n>         archivos copiados a la vez, 1–32 (predeterminado 4)
/save <archivo.bu>    guardar el trabajo como archivo .bu sin hacer la copia
/silent               sin indicador de progreso, solo el resultado
/lang:de|en|es|fr     idioma para esta llamada
/?                    ayuda
```

Ejemplos:

```bat
HS-Backup-cli.exe /source "C:\Mis archivos" /source C:\Mail\post.pst /target E:\ /folder PC1
HS-Backup-cli.exe trabajo.bu /all /retries 3
HS-Backup-cli.exe /source C:\Datos /target \\nas\backup /save C:\Trabajos\nas.bu
```

Ctrl+C cancela de forma limpia (código de salida `2`); los códigos de salida y los registros son los mismos que con `HS-Backup.exe`. Los parámetros en alemán de versiones anteriores (`/quelle`, `/ziel`, `/alle`, `/ruhig` …) siguen funcionando.

### Formato del archivo de trabajo

Las claves del archivo de trabajo están en inglés y son iguales en todos los idiomas:

```text
#Target = E:\              carpeta de destino
#Folder = \HSBackup\       subcarpeta en el destino
#ChangedOnly = 1           0 = todos los archivos, 1 = solo modificados
#DriveFolders = 0          1 = carpetas Disk_C, etc. en el destino
#ArchiveBit = 0            1 = evaluar y restablecer el bit de archivo
#ErrorLimit = 1000         límite de errores
#Retries = 1               reintentos por archivo tras un error (0–100)
#Parallel = 4              archivos copiados a la vez (1–32)
#FolderTime = 1            1 = conservar las fechas de las carpetas del origen
C:\Users\Name\Documents\*.*
C:\Users\Name\Desktop\Importante.txt
```

Las explicaciones de la derecha no forman parte del archivo. Los trabajos con las claves alemanas de versiones anteriores (también de HS-Backup 1.x) se abren sin cambios; al guardar se escriben las claves en inglés, que las versiones anteriores a la 2.5 no entienden.

Más indicaciones en [ReadMe.es.txt](ReadMe.es.txt), que también se incluye con el programa.

## Compilar el código

Necesario: un [.NET SDK](https://dotnet.microsoft.com/download) actual (probado con .NET 10) y, para el instalador, [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`winget install JRSoftware.InnoSetup --scope user`).

```powershell
.\build.ps1                               # pruebas, programa, ZIP e instalador → dist\
dotnet test tests\HSBackup.Tests          # solo las pruebas
```

La versión se mantiene solo en `src\Directory.Build.props`. La carpeta `legacy\vb6` contiene el código fuente de la versión 1.x en Visual Basic 6 como referencia.

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

- Committers and reviewers: [Kassi65](https://github.com/Kassi65)
- Approvers: [Kassi65](https://github.com/Kassi65)

Los archivos del programa y la instalación se compilan desde este repositorio con GitHub Actions ([release.yml](.github/workflows/release.yml)) y se firman a través de SignPath; cada firma se aprueba manualmente.

Privacidad: el programa no transmite ninguna información a otros sistemas de la red, salvo que lo solicite expresamente el usuario o la persona que lo instala o maneja. (Original: «This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.»)

## Licencia

HS-Backup se publica bajo la [MIT License](LICENSE.txt) – © 1999–2026 [HubeSoft](https://hubesoft.de).

Página del programa: [hubesoft.de/projekte/hs-backup](https://hubesoft.de/projekte/hs-backup/)

Más programas e información: **[hubesoft.de](https://hubesoft.de)**
