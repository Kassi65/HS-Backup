Attribute VB_Name = "Module1"

Public Declare Function GetWindowsDirectory Lib "kernel32" Alias "GetWindowsDirectoryA" (ByVal lpBuffer As String, ByVal nSize As Long) As Long
Public Declare Function GetTempPath Lib "kernel32" Alias "GetTempPathA" (ByVal nBufferLength As Long, ByVal lpBuffer As String) As Long


Public Declare Function MakePath Lib "imagehlp.dll" Alias _
    "MakeSureDirectoryPathExists" (ByVal lpPath As String) As Long
Public Declare Function ShellExecute Lib "shell32.dll" Alias "ShellExecuteA" (ByVal hwnd As Long, ByVal lpOperation As String, ByVal lpFile As String, ByVal lpParameters As String, ByVal lpDirectory As String, ByVal nShowCmd As Long) As Long
Public Declare Function gethostname Lib "WSOCK32.DLL" _
   (ByVal szHost As String, ByVal dwHostLen As Long) As Long
Public Declare Function WSAGetLastError Lib "WSOCK32.DLL" () As Long
Public Declare Function WSAStartup Lib "WSOCK32.DLL" _
   (ByVal wVersionRequired As Long, lpWSADATA As WSADATA) As Long
   
Public Declare Function WSACleanup Lib "WSOCK32.DLL" () As Long

Public Const MAX_WSADescription = 256
Public Const MAX_WSASYSStatus = 128
Public Const ERROR_SUCCESS       As Long = 0
Public Const WS_VERSION_REQD     As Long = &H101
Public Const WS_VERSION_MAJOR    As Long = WS_VERSION_REQD \ &H100 And &HFF&
Public Const WS_VERSION_MINOR    As Long = WS_VERSION_REQD And &HFF&
Public Const MIN_SOCKETS_REQD    As Long = 1
Public Const SOCKET_ERROR        As Long = -1

Public Type WSADATA
   wVersion      As Integer
   wHighVersion  As Integer
   szDescription(0 To MAX_WSADescription)   As Byte
   szSystemStatus(0 To MAX_WSASYSStatus)    As Byte
   wMaxSockets   As Integer
   wMaxUDPDG     As Integer
   dwVendorInfo  As Long
End Type

Global NosysFlag As Boolean   'keine Systemdaten sichern
Global ErrAbbruch As Long
Global DatCounter  As Long
Global DatGesamt  As Long
Global StartZeit As Double
Global Datei As String  'Dateiname dser Liste
Global OptIdx As Long
Global Meldung As String
Global FlagBackup  As Boolean
Global FehlerFlag As Boolean
Global CSFlag As Boolean
Global ArchivbitFlag As Boolean
Global LWBezFlag As Boolean

Global FastMode As Boolean

Global ErrCount As Long
'##########################################################################################################


Public Function GetWinDir$()
    Temp$ = Space$(144)
    nResult = GetWindowsDirectory(Temp$, Len(Temp$))
    Temp$ = Trim$(Temp$)
    GetWinDir$ = Left$(Temp$, Len(Temp$) - 1)
End Function
Public Sub SocketsCleanup()

    If WSACleanup() <> ERROR_SUCCESS Then
        MsgBox "Socket error occurred in Cleanup."
    End If
    
End Sub

Public Function SocketsInitialize() As Boolean

   Dim WSAD As WSADATA
   Dim sLoByte As String
   Dim sHiByte As String
   
   If WSAStartup(WS_VERSION_REQD, WSAD) <> ERROR_SUCCESS Then
      MsgBox "The 32-bit Windows Socket is not responding."
      SocketsInitialize = False
      Exit Function
   End If
   
   
   If WSAD.wMaxSockets < MIN_SOCKETS_REQD Then
        MsgBox "This application requires a minimum of " & _
                CStr(MIN_SOCKETS_REQD) & " supported sockets."
        
        SocketsInitialize = False
        Exit Function
    End If
   
   
   If LoByte(WSAD.wVersion) < WS_VERSION_MAJOR Or _
     (LoByte(WSAD.wVersion) = WS_VERSION_MAJOR And _
      hiByte(WSAD.wVersion) < WS_VERSION_MINOR) Then
      
      sHiByte = CStr(hiByte(WSAD.wVersion))
      sLoByte = CStr(LoByte(WSAD.wVersion))
      
      MsgBox "Sockets version " & sLoByte & "." & sHiByte & _
             " is not supported by 32-bit Windows Sockets."
      
      SocketsInitialize = False
      Exit Function
      
   End If
    
    
  'must be OK, so lets do it
   SocketsInitialize = True
        
End Function
'--end block--'

Public Function LoByte(ByVal wParam As Integer) As Byte

  'note: VB4-32 users should declare this function As Integer
   LoByte = wParam And &HFF&

End Function

Public Function hiByte(ByVal wParam As Integer) As Byte
  
  'note: VB4-32 users should declare this function As Integer
   hiByte = (wParam And &HFF00&) \ (&H100)
 
End Function


Public Function GetIPHostName() As String

    Dim sHostName As String * 256
    
    If Not SocketsInitialize() Then
        GetIPHostName = ""
        Exit Function
    End If
    
    If gethostname(sHostName, 256) = SOCKET_ERROR Then
        GetIPHostName = ""
        MsgBox "Windows Sockets error " & Str$(WSAGetLastError()) & _
                " has occurred.  Unable to successfully get Host Name."
        SocketsCleanup
        Exit Function
    End If
    
    GetIPHostName = Left$(sHostName, InStr(sHostName, Chr(0)) - 1)
    SocketsCleanup

End Function


'-----------------------------------------------------------

Public Function Copy_Structure(strSrcPath As String, strDestPath As String) As Boolean
Dim FehlerCode
Dim strTemp As String, strRepeat As String
'Microsoft ScriptingRuntime (scrrun.dll)
Dim objFSO As New Scripting.FileSystemObject
Set objFSO = CreateObject("Scripting.FileSystemObject")


On Error GoTo Fehler1:
    
    'Den Quell-und Zielverzeichnissen wird ggf. wieder ein Backslash angefügt...
    strSrcPath = AddSlash(strSrcPath)
    strDestPath = AddSlash(strDestPath)
    
    'Prüfen, ob das jeweilige Zielverzeichnis vorhanden ist
    strTemp = Dir(strDestPath, vbDirectory + vbArchive + vbHidden + vbReadOnly + vbSystem)
    
    If Len(strTemp) = 0 Then
       'Zielverzeichnis anlegen, wenn nicht vorhanden...
        
        'X = MakePath(strDestPath)
       'Pfad nacheinander erstellen
       stelle = 0
       stelle = InStr(strDestPath, ":\")
       stelle = stelle + InStr(strDestPath, "\\")
       Do While stelle > 0
            stelle = InStr(stelle + 2, strDestPath, "\")
            If stelle > 0 Then
                CSFlag = True 'besondere Fehlerbehandlung
                dummyPfad = Left(strDestPath, stelle - 1)
                objFSO.CreateFolder dummyPfad
            End If
       Loop
       CSFlag = False
'       If Right(strDestPath, 1) = "\" Then
'            objFSO.CreateFolder Left(strDestPath, Len(strDestPath) - 1)
'        Else
'            objFSO.CreateFolder strDestPath
'        End If
        'Alles OK?
        strTemp = Dir(strDestPath, vbDirectory + vbArchive + vbHidden + vbReadOnly + vbSystem)
        If strTemp > "" Then x = 1 Else x = 0
       
       If x = 0 Then
          'Ein Fehler ist aufgetreten, Routine wird verlassen (Rückgabewert: FALSE)
          MsgBox "Kann Verzeichnis nicht anlegen. Platte voll??" & vbCrLf & "System-Meldung: " & _
                         Err.Description, vbOKOnly + vbExclamation, "Fehler aufgetreten"
          
          Exit Function
       End If
    End If
    
    'Zunächst einmal kopieren wir alle Dateien im aktuelle Verzeichnis in das Ziel-Verzeichnis...
    strTemp = Dir(strSrcPath & "*.*", vbArchive + vbHidden + vbNormal + vbReadOnly + vbSystem)
    Links = 240
    Do While Len(strTemp)
        FehlerCode = 0
       If Len(strTemp) Then
            'Animation
            Form1.lblQuelle = strSrcPath
            Form1.lblZiel = strTemp
            Form1.Shape1.Left = Form1.Shape1.Left + 50
            If Form1.Shape1.Left > Form1.Line1.x2 Then Form1.Shape1.Left = Links   'zurück
            If Not FastMode Then Form1.lblCount = DatCounter
            If Not FastMode Then Form1.lblGesamt = DatGesamt
        'Kopieren
        DatGesamt = DatGesamt + 1
       Select Case OptIdx
       Case 0
            objFSO.CopyFile strSrcPath & strTemp, strDestPath & strTemp, True
            DatCounter = DatCounter + 1
            'FileCopy strSrcPath & strTemp, strDestPath & strTemp  'alles kopieren
            strTemp = Dir(, vbHidden + vbArchive + vbSystem + vbReadOnly + vbNormal)
       Case 1
            'If Dir(strDestPath & strTemp, vbDirectory + vbSystem + vbHidden + vbReadOnly) > "" Then
                If FileDateTime(strSrcPath & strTemp) > FileDateTime(strDestPath & strTemp) Then objFSO.CopyFile strSrcPath & strTemp, strDestPath & strTemp, True: DatCounter = DatCounter + 1   'FileCopy strSrcPath & strTemp, strDestPath & strTemp
                If ZurückFlag = True Then    'nochmal kopieren!
                        ZurückFlag = False
            '            FileCopy strSrcPath & strTemp, strDestPath & strTemp  'alles kopieren
                        objFSO.CopyFile strSrcPath & strTemp, strDestPath & strTemp, True
                       ' DatCounter = DatCounter + 1
                End If
            'Else
             '   FileCopy strSrcPath & strTemp, strDestPath & strTemp
            'End If
            strTemp = Dir(, vbHidden + vbArchive + vbSystem + vbReadOnly + vbNormal)
       End Select
       End If
      If Not FastMode Then DoEvents
    Loop
    'DoEvents
    
    'Jetzt beginnt wieder die rekursive Methode...
    strTemp = Dir(strSrcPath, vbDirectory + vbHidden + vbSystem)
'    strTemp = Dir(strSrcPath, vbDirectory + vbHidden + vbReadOnly)

    Do While Len(strTemp)
       If (strTemp <> ".") And (strTemp <> "..") Then
          'Wenn es sich nicht um das Verzeichnis oder sein Parent handelt, prüfen wir,
          'noch schnell, ob es wirklich ein Verzeichnis ist...
          If (GetAttr(strSrcPath & strTemp) And vbDirectory) = vbDirectory Then
             'Die Routine ruft wieder sich selbst auf mit dem gefundenen Unterverzeichnis...
             If Copy_Structure(strSrcPath & strTemp, strDestPath & strTemp) Then
                'Erfolgreiche Rückkehr aus der Rekursion - jetzt kommt's:
                'Wir "spulen" vorwärts, bis das aktuelle Verzeichnis dieser Instanz
                'wieder mit Dir übereinstimmt, um das Hängenbleiben in bereits abgearbeiteten
                'Verzeichnissen zu verhindern...
                strRepeat = Dir(strSrcPath, vbDirectory + vbSystem + vbHidden + vbReadOnly)
                
                Do While strRepeat <> strTemp
                     If InStr(UCase(strTemp), "RECYCLED") Then Exit Do
                    strRepeat = Dir()
                Loop
             Else
                'Die Rekursion wurde mit einem Fehler beendet, also diese Instanz ebenfalls
                'mit dem Rückgabewert FALSE beenden...
                Exit Function
             End If
          End If
       End If
        
       'Nächsten Eintrag suchen...
       strTemp = Dir()
    Loop
    
    'Diese Instanz wurde fehlerfrei durchlaufen, wir setzen den Rückgabewert auf TRUE
    Copy_Structure = True
    
    Form1.lblCount = DatCounter
    Form1.lblGesamt = DatGesamt
    
    DoEvents
'    On Error GoTo 0
Exit Function
Fehler1:
FehlerCode = Err

Select Case Err
Case 0
    fnr = FreeFile
    FehlerFlag = True
    If FehlerCode > 0 Then
        Open App.Path & "\error.log" For Append As #fnr
            Print #fnr, "Fehler " & FehlerCode, Error$, strSrcPath & strTemp, strDestPath & strTemp
        Close #fnr
    End If
    Resume Next
    
Case 53 ', 75
    FehlerCode = Err
    ZurückFlag = True
    Resume Next
Case 58   'Pfad existiert bereits
    Resume Next
Case 70   'kann nicht kopiert werden
    If CSFlag = True Then Resume Next
    If GetAttr(strDestPath) > 0 Then
        SetAttr strDestPath & strTemp, vbNormal
        Resume
    Else
        If ErrCount > ErrAbbruch Then Exit Function
        ErrCount = ErrCount + 1
        fnr = FreeFile
        Open App.Path & "\error.log" For Append As #fnr
                Print #fnr, "Fehler " & FehlerCode, Error$, strSrcPath & strTemp, strDestPath & strTemp
        Close #fnr
        FehlerCode = Err
        FehlerFlag = True
        Resume Next
    End If
Case 52
        Resume Next
Case Else
    fnr = FreeFile
    FehlerCode = Err
    If ErrCount > ErrAbbruch Then Exit Function
    ErrCount = ErrCount + 1
    Open App.Path & "\error.log" For Append As #fnr
            Print #fnr, "Fehler " & FehlerCode, Error$, strSrcPath & strTemp, strDestPath & strTemp
    Close #fnr
   
    FehlerFlag = True
    'Exit Function
    Resume Next
End Select
End Function
Public Sub Main()

'ArchivbitFlag neu 22.02.02 = alle Einzeldateien können auch auf gesetztes Archivbit geprüft werden (Archivbit wird danach zurückgesetzt)
'LWBezFlag neu 22.02.02 = Wähloption, ob alle LW-Bezeichner mitgeschrieben werden sollen
Datei = App.Path & "\default.bu"
ChDir App.Path
If Dir(App.Path & "\error.log") > "" Then Kill App.Path & "\error.log"

NosysFlag = True



FastMode = CBool(GetSetting("HS-Backup", "Einstellungen", "Fastmode", "-1"))
'LWBezFlag = CBool(GetSetting("HS-Backup", "Einstellungen", "LW-Bezeichner", "-1"))
'ArchivbitFlag = CBool(GetSetting("HS-Backup", "Einstellungen", "ArchivBit", "-1"))



Parameter = Command
FlagBackup = False
If App.PrevInstance = True Then End
a = CreateShellLink("HS-Backup Konfiguration", App.Path & "\" & App.EXEName & ".exe", App.Path, "cfg", App.Path & "\" & App.EXEName & ".exe", 0, SHOWNORMAL)

    Meldung = Meldung & vbCrLf & "Aufruf des Programmes mit 'hsbu [Parameter]'" & vbCrLf
    Meldung = Meldung & vbCrLf & "Folgende Parameter sind zulässig:" & vbCrLf
    Meldung = Meldung & "'cfg'            zeigt das Konfigurationsfenster zum Einstellen der Quell- und des Zielverzeichnisses." & vbCrLf
    Meldung = Meldung & "'[Filename]' sichert die Dateien aus den Quellverzeichnissen in das Zielverzeichniss mit der Anweisungsdatei." & vbCrLf
    Meldung = Meldung & "                    Ohne Parameter wird immer die Anweisungsdatei 'default.bu' benutzt." & vbCrLf & vbCrLf
    Meldung = Meldung & "Die Anweisungsdatei erstellen Sie nun mit dem Aufruf der Konfiguration." & vbCrLf & vbCrLf
    Meldung = Meldung & "Vorgehen:" & vbCrLf & vbCrLf & "Erstellen Sie sich zunächst mit dem Kommando 'hsbu ' eine Kopierliste," & vbCrLf
    Meldung = Meldung & "Sie können auch die fertige Verknüpfung HS-Backup Konfiguration dazu benutzen." & vbCrLf
    Meldung = Meldung & "die die zu sichernden Dateien enthält. Sie können ganze Laufwerke (Partitionen)," & vbCrLf
    Meldung = Meldung & "Verzeichnisse mit deren Unterverzeichnissen oder nur einzelne Dateien sichern." & vbCrLf
    Meldung = Meldung & "Im Ziellaufwerk wird dann ein Verzeichnis '\HS_Back.up' mit dem jeweiligen vollständigen" & vbCrLf
    Meldung = Meldung & "Unterverzeichnis-Baum angelegt. Laufwerksbezeichnungen werden mit abgebildet." & vbCrLf & vbCrLf
    Meldung = Meldung & "Das Backup wird mittels Kommando hsbu [Filename] ausgeführt." & vbCrLf
    Meldung = Meldung & "Bitte beachten Sie, dass das Kopieren recht lange dauern kann!" & vbCrLf & vbCrLf
    Meldung = Meldung & "Sie können mittels Explorer o.a. Dateimanager die gesicherten Daten" & vbCrLf
    Meldung = Meldung & "problemlos bei Bedarf wieder zurückschreiben." & vbCrLf & vbCrLf & vbCrLf

Select Case Trim(LCase(Command))
Case "cfg"
    frmWahl.Show vbModal
Case ""
    Form1.Show
Case "?", "help"
    frmMsgbox.Show vbModal
    frmMsgbox.lblCopyright = "© HubeSoft 1999-2003 – MIT-Lizenz"
    frmMsgbox.Label1 = Meldung
    frmMsgbox.Caption = "   Falsche Parameterangabe!"
Case "nosys"
    NosysFlag = True
    Form1.Show
Case Else
    'dateiname angegeben
    Datei = Trim(LCase(Command))
    If Dir(Datei) > "" Then
        If Right(Datei, 3) = ".bu" Then
            Form1.Show
        End If
    End If
End Select
If FlagBackup = True Then Form1.Show
'If FehlerFlag = True Then
'    msg = "Es sind beim Kopieren Fehler aufgetreten." & vbCrLf & vbCrLf
'    msg = msg & "Bitte kontrollieren Sie diese Fehlermeldungen in der Datei " & vbCrLf & vbCrLf
'    msg = msg & "'" & App.Path & "\error.log' !"
'    MsgBox msg, vbCritical, "Fehler aufgereten"
'End If
If Trim(LCase(Command)) <> "cfg" Then

fnr = FreeFile
    Open App.Path & "\HSbu.log" For Output As #fnr
            Print #fnr, "Statistik des Backup-Laufes vom ", Now
            Print #fnr,
            Print #fnr, DatCounter & " Dateien wurden kopiert"
            Print #fnr, DatGesamt & " Dateien wurden überprüft"
            Print #fnr, "Es wurden " & ErrCount & " Fehler registriert!"
            Print #fnr,
            Print #fnr, "Der Vorgang wurde in " & Format(Timer - StartZeit, "#.0") & " Sekunden durchlaufen!"
            
            
    Close #fnr

    msg = "Statisktik" & vbCrLf & vbCrLf
    msg = msg & DatCounter & " Dateien wurden kopiert" & vbCrLf
    msg = msg & DatGesamt & " Dateien wurden überprüft" & vbCrLf & vbCrLf
    msg = msg & "Der Vorgang wurde in " & Format(Timer - StartZeit, "#.0") & " Sekunden durchlaufen!" & vbCrLf & vbCrLf
    
    
    If FehlerFlag = True Then
            msg = msg & "Es wurden " & ErrCount & " Fehler registriert!" & vbCrLf
            msg = msg & "Bitte kontrollieren Sie diese Fehlermeldungen in der Datei " & vbCrLf & vbCrLf
            msg = msg & "'" & App.Path & "\error.log' !"
            antw = MsgBox(msg, vbExclamation + vbYesNo, "Backuplauf beendet")
            If antw = vbYes Then
                x = Shell(GetWinDir & "\notepad.exe " & App.Path & "\error.log")
            End If
        Else
            MsgBox msg, vbInformation, "Backuplauf beendet"
    End If
End If


End
End Sub

Public Function AddSlash(Pfad)
If Right(Pfad, 1) <> "\" Then
    AddSlash = Pfad & "\"
Else
    AddSlash = Pfad
End If
End Function

Public Function GetTempPfad() As String
    Temp$ = Space$(144)
    nResult = GetTempPath(Len(Temp$), Temp$)
    Temp$ = Trim$(Temp$)
    GetTempPfad$ = Left$(Temp$, Len(Temp$) - 1)
End Function

Public Function Crypt(Text As String) As String

Dim strTempChar As String

For i = 1 To Len(Text)

    If Asc(Mid$(Text, i, 1)) < 128 Then
      strTempChar = Asc(Mid$(Text, i, 1)) + 128
    ElseIf Asc(Mid$(Text, i, 1)) > 128 Then
      strTempChar = Asc(Mid$(Text, i, 1)) - 128
    End If

    Mid$(Text, i, 1) = Chr(strTempChar)

Next i

Crypt = Text

End Function


