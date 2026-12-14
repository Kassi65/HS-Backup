VERSION 5.00
Begin VB.Form Form1 
   BorderStyle     =   3  'Fester Dialog
   Caption         =   "HS Backup"
   ClientHeight    =   3090
   ClientLeft      =   6000
   ClientTop       =   4305
   ClientWidth     =   4620
   Icon            =   "copy.frx":0000
   LinkTopic       =   "Form1"
   MaxButton       =   0   'False
   MinButton       =   0   'False
   ScaleHeight     =   3090
   ScaleWidth      =   4620
   StartUpPosition =   2  'Bildschirmmitte
   Begin VB.TextBox lblQuelle 
      BackColor       =   &H8000000F&
      BorderStyle     =   0  'Kein
      Height          =   735
      Left            =   60
      Locked          =   -1  'True
      MultiLine       =   -1  'True
      TabIndex        =   4
      Text            =   "copy.frx":030A
      Top             =   840
      Width           =   4455
   End
   Begin VB.CommandButton Command1 
      Cancel          =   -1  'True
      Caption         =   "&Abbruch"
      Height          =   360
      Left            =   3480
      TabIndex        =   3
      Top             =   2640
      Width           =   1095
   End
   Begin VB.Label Label3 
      Alignment       =   2  'Zentriert
      BackStyle       =   0  'Transparent
      Caption         =   "Dateien bearbeitet"
      ForeColor       =   &H000000FF&
      Height          =   195
      Left            =   3180
      TabIndex        =   8
      Top             =   2160
      Width           =   1395
   End
   Begin VB.Label lblGesamt 
      Alignment       =   1  'Rechts
      BackStyle       =   0  'Transparent
      Caption         =   "0"
      ForeColor       =   &H000000FF&
      Height          =   195
      Left            =   2340
      TabIndex        =   7
      Top             =   2160
      Width           =   795
   End
   Begin VB.Label Label1 
      Alignment       =   2  'Zentriert
      BackStyle       =   0  'Transparent
      Caption         =   "Kopien erstellt"
      ForeColor       =   &H00FF0000&
      Height          =   195
      Left            =   900
      TabIndex        =   6
      Top             =   2160
      Width           =   1095
   End
   Begin VB.Label lblCount 
      Alignment       =   1  'Rechts
      BackStyle       =   0  'Transparent
      Caption         =   "0"
      ForeColor       =   &H00FF0000&
      Height          =   195
      Left            =   60
      TabIndex        =   5
      Top             =   2160
      Width           =   795
   End
   Begin VB.Label lblCR 
      Alignment       =   2  'Zentriert
      Caption         =   "© HubeSoft 1999-2003 – MIT-Lizenz"
      Height          =   600
      Left            =   60
      TabIndex        =   2
      Top             =   2520
      Width           =   3180
   End
   Begin VB.Label lblZiel 
      Alignment       =   1  'Rechts
      BackStyle       =   0  'Transparent
      Caption         =   "Zieldatei"
      BeginProperty Font 
         Name            =   "Arial"
         Size            =   8.25
         Charset         =   0
         Weight          =   400
         Underline       =   0   'False
         Italic          =   0   'False
         Strikethrough   =   0   'False
      EndProperty
      Height          =   195
      Left            =   255
      TabIndex        =   1
      Top             =   1860
      Width           =   3915
   End
   Begin VB.Shape Shape1 
      FillColor       =   &H000000FF&
      FillStyle       =   0  'Ausgefüllt
      Height          =   255
      Left            =   240
      Top             =   1560
      Width           =   435
   End
   Begin VB.Line Line1 
      X1              =   540
      X2              =   3840
      Y1              =   1680
      Y2              =   1680
   End
   Begin VB.Label lblErklärung 
      BeginProperty Font 
         Name            =   "Arial"
         Size            =   8.25
         Charset         =   0
         Weight          =   400
         Underline       =   0   'False
         Italic          =   0   'False
         Strikethrough   =   0   'False
      EndProperty
      ForeColor       =   &H000000FF&
      Height          =   675
      Left            =   60
      TabIndex        =   0
      Top             =   120
      Width           =   4455
   End
End
Attribute VB_Name = "Form1"
Attribute VB_GlobalNameSpace = False
Attribute VB_Creatable = False
Attribute VB_PredeclaredId = True
Attribute VB_Exposed = False
Private Declare Function PathFileExists Lib "shlwapi.dll" Alias "PathFileExistsA" (ByVal pszPath As String) As Long
Dim QuellPfad




Private Sub Command1_Click()
Screen.MousePointer = 0
antw = MsgBox("Wollen Sie den Vorgang wirklich abbrechen", vbQuestion + vbYesNo, "Sie haben Abbruch gewählt")
If antw = vbYes Then End
End Sub

Private Sub Form_Load()
Dim F, Links As Long  'Integer   '09.12.2003
Dim Zeile, Liste As String
Dim strSrcPath As String
Dim strDestPath As String
Dim LWBez As String

StartZeit = Timer


Close
DatCounter = 0
DatGesamt = 0
ErrCount = 0
ErrAbbruch = Val(GetSetting("HS-Backup", "Einstellungen", "ErrAbbruch", "1000"))

If ErrAbbruch = 0 Then SaveSetting "HS-Backup", "Einstellungen", "ErrAbbruch", ErrAbbruch


On Error GoTo Fehler

Me.Caption = "HS-Backup   vers. " & App.Major & "." & App.Minor & "." & App.Revision
lblCR = "© HubeSoft 1999-2003" & vbCrLf & "MIT-Lizenz"

'Microsoft ScriptingRuntime (scrrun.dll)
Dim objFSO As New Scripting.FileSystemObject
Set objFSO = CreateObject("Scripting.FileSystemObject")

Me.Height = 3465
Me.Width = 4710
Screen.MousePointer = 11
Links = Shape1.Left

If Animat = 0 Then Hide Else Show
PfadFlag = False
TmpPfad = GetTempPfad()

PfadFlag = False
'ZielPfad = "E:\HS_Back.up\"
Liste = Dir(Datei)
If Liste <> "" Then
    F = FreeFile
    Open Datei For Input As #F
    KonfigFlag = False
    If Not EOF(F) Then Line Input #F, Zeile
    Do While Left(Zeile, 1) = "#"
    'Konfiguration laden
            Gstelle = InStr(Zeile, " =")
            If Gstelle > 0 Then
            Select Case Trim(Mid(Zeile, 2, Gstelle - 1))
                Case "Ziel"
                    ZielPfad = Trim(Mid(Zeile, 8))
                    FFlag = True
                Case "BackupPfadName"
                    BackupPfad = Trim(Mid(Zeile, 18))
                    If Left(BackupPfad, 1) <> "\" Then BackupPfad = "\" & BackupPfad
                    If Right(BackupPfad, 1) <> "\" Then BackupPfad = BackupPfad & "\"
                Case "Option"
                    OptIdx = Val(Mid(Zeile, 10)): FFlag = True
                Case "LW-Bezeichner"
                    LWBezFlag = CBool(Trim(Mid(Zeile, 18)))
                Case "ArchivBit"
                    ArchivbitFlag = CBool(Trim(Mid(Zeile, 14)))
                Case Else
                    s = 1
            End Select
            End If
            If Not EOF(F) Then Line Input #F, Zeile
            KonfigFlag = True
    Loop
    
'    If InStr(Zeile, "Ziel = ") > 0 Then ZielPfad = Trim(Mid(Zeile, 7)): FFlag = True
''    If InStr(Zeile, "Ziel = ") > 0 Then ZielPfad = Trim(Mid(Zeile, 7)) & "\HSBackup\": FFlag = True
'
'    If Not EOF(F) Then Line Input #F, Zeile
'    If InStr(Zeile, "BackupPfadName = ") > 0 Then BackupPfad = Trim(Mid(Zeile, 17))
'    If Left(BackupPfad, 1) <> "\" Then BackupPfad = "\" & BackupPfad
'    If Right(BackupPfad, 1) <> "\" Then BackupPfad = BackupPfad & "\"
    ZielPfad = ZielPfad & BackupPfad
 '   If Not EOF(F) Then Line Input #F, Zeile
 '   If InStr(Zeile, "Option = ") > 0 Then OptIdx = Val(Mid(Zeile, 9)): FFlag = True
    lblErklärung = "Dieses Programm fertigt ein Backup von ausgewählten Verzeichnissen in das Zielverzeichnis:" & vbCrLf & ZielPfad
    Show

    
    
    If FFlag = False Then
        Quell = Zeile
        stelle = InStr(Quell, "*.*")
        Show
        If stelle > 0 Then   'rekursiv kopieren!
                strSrcPath = Left(Quell, stelle - 1)
                stelle = InStr(strSrcPath, ":")
                strDestPath = ZielPfad & Left(strSrcPath, stelle - 1) & Mid(strSrcPath, stelle + 1)
                If Mid(strDestPath, 3, 2) = "\\" Then
                    strDestPath = Left(strDestPath, 2) & Mid(strDestPath, 4)
                End If
                Ret = Copy_Structure(strSrcPath, strDestPath)
       End If
    End If
        Do
            If Animat = 1 Then
                Shape1.Left = Shape1.Left + 50
                If Shape1.Left > Line1.x2 Then Shape1.Left = Links   'zurück
            End If
            Do
                  If KonfigFlag = False Then Line Input #F, Quell Else Quell = Zeile
                  KonfigFlag = False
            Loop While Quell = ""
            stelle = InStr(Quell, "*.*")
            Show
            If stelle > 0 Then   'rekursiv kopieren!
                strSrcPath = Left(Quell, stelle - 1)
                stelle = InStr(strSrcPath, ":")
                If LWBezFlag Then LWBez = "Disk_" & UCase(Left(strSrcPath, stelle - 1)) Else LWBez = "" 'neu 22.02.02
                'strDestPath = ZielPfad & "Disk_" & UCase(Left(strSrcPath, stelle - 1)) & Mid(strSrcPath, stelle + 1)
                strDestPath = ZielPfad & LWBez & Mid(strSrcPath, stelle + 1)
                If Mid(strDestPath, 3, 2) = "\\" Then
                    strDestPath = Left(strDestPath, 2) & Mid(strDestPath, 4)
                End If
                stelleBS = InStr(2, strDestPath, "\\")
                If stelleBS > 0 Then
                    strDestPath = Left(strDestPath, stelleBS) & Mid(strDestPath, stelleBS + 2)
                End If
                Ret = Copy_Structure(strSrcPath, strDestPath)
            Else
                strSrcPath = Quell
                stelle = InStr(strSrcPath, ":")
                If LWBezFlag Then LWBez = "Disk_" & UCase(Left(strSrcPath, stelle - 1)) Else LWBez = "" 'neu 22.02.02
                'strDestPath = ZielPfad & "Disk_" & UCase(Left(strSrcPath, stelle - 1)) & Mid(strSrcPath, stelle + 1)
                strDestPath = ZielPfad & LWBez & Mid(strSrcPath, stelle + 1)
                If Len(Quell) Then
                    'Animation
                    Form1.lblQuelle = strSrcPath
                    Form1.lblZiel = strDestPath
                    strTemp = Dir(strDestPath, vbDirectory)
                    If Len(strTemp) = 0 Then
                       'Zielverzeichnis anlegen, wenn nicht vorhanden...
                       MakePath strDestPath
                    End If
                    Form1.Shape1.Left = Form1.Shape1.Left + 50
                    If Form1.Shape1.Left > Form1.Line1.x2 Then Form1.Shape1.Left = Links   'zurück
                    'Kopieren
                    Select Case OptIdx
                       Case 0
                            objFSO.CopyFile strSrcPath, strDestPath, True
'                            FileCopy strSrcPath, strDestPath    'alles kopieren
                       
                       Case 1
                            CopyFlag = False
                            If FileDateTime(strSrcPath) > FileDateTime(strDestPath) Then CopyFlag = True Else CopyFlag = False
                            If ArchivbitFlag And CopyFlag = False Then
                               If GetAttr(strSrcPath) = vbArchive Then CopyFlag = True      'neu 22.02.02  Archivbit
                            End If
                            
                               If CopyFlag = True Then    'es muss kopiert werden!!!!
                               If PfadFlag = True Then
                                    PfadFlag = False
                                    stelle = 0
                                    stelle = InStr(strDestPath, ":\")
                                    stelle = stelle + InStr(strDestPath, "\\")
                                    Do While stelle > 0
                                         stelle = InStr(stelle + 2, strDestPath, "\")
                                         If stelle > 0 Then
                                             dummyPfad = Left(strDestPath, stelle - 1)
                                             objFSO.CreateFolder dummyPfad
                                         End If
                                    Loop
                                End If
                                objFSO.CopyFile strSrcPath, strDestPath, True
                               If ArchivbitFlag Then
                                    SetAttr strSrcPath, vbNormal 'neu 22.02.02  Archivbit
                               End If

'                                FileCopy strSrcPath, strDestPath
                            End If
                     End Select
                 End If
             End If
       Loop While Not EOF(F)
Else
    Screen.MousePointer = 0
    Close
    frmMsgbox.lblCopyright = "© HubeSoft 1999-2003 – MIT-Lizenz"
    Meldung = "Konfiguration wird jetzt gestartet." & vbCrLf & vbCrLf & Meldung
    frmMsgbox.Label1 = Meldung
    frmMsgbox.Caption = "   Kopierliste ""*.bu"" nicht im Programmpfad gefunden."
    frmMsgbox.Show vbModal
    Me.Hide
    frmWahl.Show vbModal
End If
raus:
On Error GoTo 0
Close
Screen.MousePointer = 0
'Unload Me
Exit Sub
Fehler:
Select Case Err
Case 53
'    strSrcPath = Left(strSrcPath, Len(strSrcPath) - 1)
'    strDestPath = Left(strDestPath, Len(strDestPath) - 1)
'    objFSO.CopyFolder strSrcPath, strDestPath, True
    'objFSO.CopyFile strSrcPath, strDestPath, True
    'FileCopy strSrcPath, strDestPath 'alles kopieren
    'nicht kopieren
    'fnr = FreeFile
'    Open App.Path & "\error.log" For Append As #fnr
'        Print #fnr, "Fehler " & Err, Error$, strSrcPath, strDestPath
'    Close #fnr
    Resume Next
Case 58
    Resume Next
Case 62
    fnr = FreeFile
    Open App.Path & "\error.log" For Append As #fnr
        Print #fnr, "Fehler " & Err, Error$, strSrcPath, strDestPath
    Close #fnr
    Resume raus:
Case 70   'kann nicht kopiert werden
    If GetAttr(strDestPath) > 0 Then SetAttr strDestPath, vbNormal
    Resume
Case 76  'Pfad nicht gefunden
    PfadFlag = True
    Resume Next
Case -2147024784
    PfadFlag = True
    Resume Next
Case Else
    FehlerFlag = True
    'MsgBox Error$, vbCritical, "Fehler aufgereten (" & Err & ")"
    fnr = FreeFile
    Open App.Path & "\error.log" For Append As #fnr
        Print #fnr, "Fehler " & Err, Error$, strSrcPath, strDestPath
    Close #fnr
    Resume Next 'raus:
End Select
End Sub




Private Sub Form_Unload(Cancel As Integer)

If FehlerFlag = True Then
    msg = "Es sind beim Kopieren Fehler aufgetreten" & vbCrLf
    msg = msg & "Bitte kontrollieren Sie diese Fehlermeldungen in der Datei" & vbrclf
    msg = msg & "'" & App.Path & "\error.log' !"
    MsgBox msg, vbCritical, "Fehler aufgereten"
End If
End Sub

