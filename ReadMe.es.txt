HS-Backup 2.5.0
===============
HubeSoft – MIT License – https://hubesoft.de

Copia carpetas (con sus subcarpetas) y archivos sueltos en una carpeta de
destino, por ejemplo en un disco duro externo, una memoria USB o una unidad de
red. La copia de seguridad es una copia normal con la misma estructura de
carpetas; puede recuperar sus archivos en cualquier momento con el Explorador de
Windows.

Lo especial es la velocidad: HS-Backup copia varios archivos a la vez y lee cada
carpeta una sola vez. En una prueba (4.040 archivos, 537 MB), HS-Backup copió
más del doble de rápido que Robocopy y unas siete veces más rápido que el
Explorador de Windows; hacia una unidad de red (NAS), un tercio más rápido que
Robocopy. Todas las mediciones están en
https://github.com/Kassi65/HS-Backup/blob/main/README.es.md#velocidad

Instalación
-----------
Requisito: Windows 10 u 11 (64 bits).

Con el instalador (recomendado):
  Ejecute HS-Backup_Setup.exe y siga el asistente. No se necesitan derechos de
  administrador. Después encontrará HS-Backup en el menú Inicio; desinstálelo
  desde Configuración de Windows > Aplicaciones.

Nota sobre Windows SmartScreen:
  El programa y el instalador no están firmados digitalmente. Por eso, en el
  primer inicio Windows puede mostrar "Windows protegió su PC" o "Editor
  desconocido". Inícielo con "Más información" > "Ejecutar de todas formas".

Sin instalación (portátil):
  Descomprima el archivo ZIP y haga doble clic en HS-Backup.exe.

Idioma
------
HS-Backup está disponible en español, inglés, alemán y francés. En el primer
inicio se usa el idioma de Windows (inglés si Windows utiliza otro idioma).
Puede cambiarlo en cualquier momento en el menú "Idioma"; el cambio se aplica de
inmediato. El parámetro /lang:de, /lang:en, /lang:es o /lang:fr fija el idioma
solo para ese inicio.

Uso
---
1. Arrastre carpetas o archivos a la ventana o elíjalos con "Añadir carpeta …" o
   "Añadir archivos …". Las carpetas se copian siempre con sus subcarpetas.
2. Elija la carpeta de destino (p. ej. E:\ o \\Servidor\Recurso) y, si quiere,
   indique una "Subcarpeta en el destino" (p. ej. HSBackup o PC-Oficina): la
   copia se guarda entonces en esa carpeta dentro del destino. Así varios PC o
   trabajos pueden compartir un mismo destino. La línea "Ejemplo" muestra adónde
   se copiará un origen.
3. Haga clic en "Iniciar copia de seguridad".

El trabajo (orígenes, destino, opciones) se guarda automáticamente al iniciar la
copia. En el primer inicio es el trabajo predeterminado
  %APPDATA%\HubeSoft\HS-Backup\default.bu
Con el menú "Archivo" puede crear, abrir y guardar otros trabajos. En el
siguiente inicio se vuelve a cargar el último trabajo abierto o guardado.

Opciones
--------
Copiar:
  solo archivos modificados y nuevos (predeterminado)
    Se copia si el archivo falta en el destino, tiene otro tamaño o el origen es
    más reciente. Por eso las siguientes ejecuciones son rápidas.
  todos los archivos
    Copia todo cada vez.
Letras de unidad como carpetas (Disk_C):
  Crea en el destino una carpeta por unidad (Disk_C, Disk_D …). Útil si se
  copian orígenes de varias unidades. Las rutas de red se guardan siempre en
  UNC_Servidor\Recurso.
Evaluar el bit de archivo y restablecerlo:
  Copia además todos los archivos con el bit de archivo activado y lo desactiva
  después de copiarlos.
Conservar las fechas de las carpetas (creación, modificación) del origen
(predeterminado: activado):
  Las carpetas del destino reciben la misma fecha de creación y modificación que
  las del origen, también las que ya existían de copias anteriores. Si la opción
  está desactivada, las carpetas llevan la fecha de la copia.
  Nota: algunas unidades de red (p. ej. el NAS de una FRITZ!Box) no guardan la
  fecha de creación; allí solo se aplica la fecha de modificación, que el
  Explorador muestra entonces también como fecha de creación.
Límite de errores:
  Los archivos que no se pueden leer (p. ej. porque están abiertos) se omiten y
  se anotan en el registro. Si se producen más errores que los indicados, la
  copia se cancela (predeterminado: 1000).
Reintentos si hay errores:
  Si un archivo no se puede copiar (p. ej. bloqueado un momento o red
  interrumpida), se vuelve a intentar al cabo de un segundo, tantas veces como
  se indique (de 0 a 100, predeterminado 1). Solo cuenta como error si fallan
  todos los intentos.
Copias simultáneas:
  Número de archivos que HS-Backup copia a la vez (de 1 a 32, predeterminado 4).
  Un valor mayor acelera las unidades SSD y de red; en los discos duros clásicos
  (con platos giratorios), 1 suele ser lo más rápido.

Notas
-----
- En el destino no se elimina ningún archivo: lo que se haya borrado en el
  origen se conserva en la copia.
- No quedan archivos a medio copiar: si se cancela una ejecución, HS-Backup
  elimina el archivo que estaba copiando. Un archivo ya existente en el destino
  solo se sustituye cuando la nueva versión se ha copiado por completo (archivo
  temporal *.hsbu-part).
- Se conservan las fechas de modificación y creación de los archivos; los
  archivos de solo lectura del destino se sobrescriben.
- Se omiten la papelera, "System Volume Information", los enlaces a otras
  carpetas (junctions) y la propia carpeta de destino si está dentro de un
  origen.
- Se admiten rutas de más de 260 caracteres.
- Después de cada ejecución, la lista muestra el resultado de cada origen. "Ver
  registro" abre el registro detallado con todos los errores; se conservan los
  30 últimos registros de cada trabajo en
  %LOCALAPPDATA%\HubeSoft\HS-Backup\Protokolle
- "Archivo > Crear acceso directo en el escritorio …" crea un acceso directo que
  ejecuta el trabajo inmediatamente con doble clic.
- Menú "Apariencia": "Sistema" (predeterminado) sigue el ajuste de Windows para
  el modo claro u oscuro; también puede elegir siempre "Claro" u "Oscuro". La
  apariencia y el idioma se guardan en
  %APPDATA%\HubeSoft\HS-Backup\einstellungen.ini
- Teclado: Alt muestra las teclas de acceso; Tab cambia entre los campos y Supr
  quita los orígenes seleccionados.
- Accesibilidad: la letra sigue el ajuste "Tamaño del texto" de Windows (como
  mínimo 10 pt), todos los textos cumplen el contraste mínimo de WCAG 2.1 AA y
  los mensajes de estado se anuncian a los lectores de pantalla. Un tema de
  contraste de Windows se aplica automáticamente.

Línea de comandos y Programador de tareas
-----------------------------------------
  HS-Backup.exe                      abre el último trabajo utilizado
  HS-Backup.exe trabajo.bu           abre el trabajo y lo inicia de inmediato
  HS-Backup.exe trabajo.bu /auto     lo inicia y después cierra sin preguntar
  HS-Backup.exe /?                   muestra la ayuda

Un trabajo indicado sin ruta se busca en %APPDATA%\HubeSoft\HS-Backup y junto a
HS-Backup.exe.

Códigos de salida: 0 = sin errores, 1 = con errores, 2 = cancelado,
                   3 = trabajo no encontrado o no válido,
                   4 = el trabajo ya está en ejecución.

Copia periódica con el Programador de tareas de Windows:
  Crear tarea > acción "Iniciar un programa" > programa: HS-Backup.exe,
  argumentos: "C:\Ruta\al\trabajo.bu" /auto

Programa de línea de comandos HS-Backup-cli.exe (sin ventana)
-------------------------------------------------------------
HS-Backup-cli.exe está junto a HS-Backup.exe y hace la copia sin ventana; el
progreso y el resultado aparecen en la consola. Los orígenes y el destino se
pueden indicar directamente, sin necesidad de un archivo .bu:

  HS-Backup-cli.exe trabajo.bu [opciones]
  HS-Backup-cli.exe /source <ruta> [/source <ruta> ...] /target <carpeta> [opciones]

  /source <ruta>       carpeta (con subcarpetas) o archivo; se puede repetir
  /target <carpeta>    carpeta de destino (unidad, carpeta o \\Servidor\Recurso)
  /folder <nombre>     subcarpeta en el destino
  /all                 copiar todos los archivos (predeterminado: solo los
                       modificados y nuevos)
  /changed             copiar solo los archivos modificados y nuevos
  /drivefolders        una carpeta por unidad en el destino (Disk_C ...)
  /archivebit          evaluar el bit de archivo y restablecerlo
  /foldertime          conservar las fechas de las carpetas del origen
                       (predeterminado)
  /nofoldertime        no conservar las fechas de las carpetas
  /errorlimit <n>      cancelar tras más de n errores (predeterminado 1000)
  /retries <n>         reintentos por archivo tras un error, 0-100
                       (predeterminado 1)
  /parallel <n>        archivos copiados a la vez, 1-32 (predeterminado 4)
  /save <archivo.bu>   guardar el trabajo como archivo .bu sin hacer la copia
  /silent              sin indicador de progreso, solo el resultado
  /lang:de|en|es|fr    idioma para esta llamada
  /?                   ayuda

Con un archivo .bu, las opciones completan o sustituyen sus ajustes. Ctrl+C
cancela la ejecución de forma limpia. Los códigos de salida son los mismos que
arriba y el registro se guarda igual que con HS-Backup.exe. Los parámetros en
alemán de versiones anteriores (/quelle, /ziel, /ordner, /alle, /ruhig ...)
siguen funcionando.

Ejemplos:
  HS-Backup-cli.exe /source "C:\Mis archivos" /source C:\Mail\post.pst /target E:\ /folder PC1
  HS-Backup-cli.exe trabajo.bu /all /retries 3
  HS-Backup-cli.exe /source C:\Datos /target \\nas\backup /save C:\Trabajos\nas.bu

Los trabajos de HS-Backup 1.x (*.bu) se pueden abrir sin cambios.

Licencia
--------
HS-Backup: MIT License, Copyright (c) 1999-2026 HubeSoft (véase LICENSE.txt).

Sitio web: https://hubesoft.de
Código fuente y descargas: https://github.com/Kassi65/HS-Backup

Versiones
---------
2.5.0  Los archivos de trabajo (.bu) usan ahora claves en inglés (Target,
       Retries ...). Los trabajos con claves alemanas se siguen abriendo; las
       versiones anteriores a la 2.5 no leen las claves nuevas.
2.4.0  Además de alemán, ahora en inglés, español y francés: ventana,
       instalación, ayuda, registros y línea de comandos. El idioma sigue a
       Windows y se puede cambiar en el menú "Idioma". La línea de comandos
       tiene ahora parámetros en inglés (/source, /target ...); los alemanes
       siguen funcionando.
2.3.2  Corregido un cierre inesperado al quitar de la lista los orígenes
       seleccionados.
2.3.1  Las fechas de las carpetas se aplican mucho más rápido al final de la
       copia: solo donde difieren, en varias carpetas a la vez y con un único
       acceso por carpeta. En unidades de red sin fecha de creación (p. ej. el
       NAS de una FRITZ!Box) ya no se vuelven a escribir en cada ejecución.
2.3.0  Copia mucho más rápida: varios archivos a la vez (nueva opción "Copias
       simultáneas", de 1 a 32, predeterminado 4; línea de comandos /parallel),
       cada carpeta se lee una sola vez y los archivos grandes se copian sin
       pasar por la caché de Windows.
2.2.1  Las carpetas del destino reciben ahora también la fecha de modificación
       del origen (la que muestra el Explorador).
2.2.0  Nueva opción para conservar la fecha de creación de las carpetas del
       origen (predeterminado: activado).
2.1.0  Programa de línea de comandos HS-Backup-cli.exe: copia sin ventana,
       orígenes y destino como parámetros. Nueva opción "Reintentos si hay
       errores" (de 0 a 100, predeterminado 1). Al iniciar se carga el último
       trabajo utilizado.
2.0.1  Referencias al sitio web https://hubesoft.de (menú "Ayuda", cuadro
       "Acerca de", lista de aplicaciones de Windows).
2.0.0  Reescrito en C# como programa de 64 bits: nuevo diseño (claro, oscuro,
       contraste), arrastrar y soltar, resultado por origen, registros, modo
       automático con códigos de salida, rutas largas, accesible. Ya no se
       necesita archivo de licencia: HS-Backup es de código abierto (MIT).
1.3    Última versión para Visual Basic 6 (1999–2003).
