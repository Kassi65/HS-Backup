VERSION 5.00
Object = "{F9043C88-F6F2-101A-A3C9-08002B2F49FB}#1.2#0"; "COMDLG32.OCX"
Object = "{6B7E6392-850A-101B-AFC0-4210102A8DA7}#1.3#0"; "COMCTL32.OCX"
Begin VB.Form frmWahl 
   BorderStyle     =   3  'Fester Dialog
   Caption         =   "Auswahl der Dateien"
   ClientHeight    =   6300
   ClientLeft      =   45
   ClientTop       =   210
   ClientWidth     =   7875
   Icon            =   "frmWahl.frx":0000
   LinkTopic       =   "Form2"
   MaxButton       =   0   'False
   MinButton       =   0   'False
   ScaleHeight     =   6300
   ScaleWidth      =   7875
   ShowInTaskbar   =   0   'False
   StartUpPosition =   2  'Bildschirmmitte
   Begin VB.CheckBox Check4 
      Caption         =   "... Archivbit benutzen"
      Height          =   255
      Left            =   4860
      TabIndex        =   10
      ToolTipText     =   "...EINZEL-Dateien, werden entsprechend dem Archivbit kopiert, das Archivbit wird danach zurückgesetzt"
      Top             =   5160
      Width           =   2895
   End
   Begin VB.CheckBox Check3 
      Caption         =   "... FastMode-Copy"
      Height          =   255
      Left            =   4860
      TabIndex        =   9
      ToolTipText     =   "...beschleuigte Kopierfunktion (Prozeß wird mit höherer Priorität ausgeführt, Bildschirmausgaben werden nicht so oft aktualisiert)"
      Top             =   4920
      Width           =   2895
   End
   Begin VB.TextBox TxtErr 
      Alignment       =   1  'Rechts
      Height          =   285
      Left            =   660
      MaxLength       =   5
      TabIndex        =   16
      Text            =   "1000"
      Top             =   5520
      Width           =   555
   End
   Begin VB.CommandButton CmdLoad 
      Caption         =   "&Liste laden"
      Height          =   375
      Left            =   1740
      TabIndex        =   19
      Top             =   5880
      Visible         =   0   'False
      Width           =   1695
   End
   Begin MSComDlg.CommonDialog CommonDialog1 
      Left            =   4080
      Top             =   4200
      _ExtentX        =   847
      _ExtentY        =   847
      _Version        =   393216
      CancelError     =   -1  'True
      DefaultExt      =   "bu"
      DialogTitle     =   "Backup-Liste"
      FileName        =   "default.bu"
      Filter          =   "Backup-Liste|*.bu"
   End
   Begin VB.CheckBox Check1 
      Caption         =   "... Listennamen erfragen (Save as)"
      ForeColor       =   &H00FF0000&
      Height          =   255
      Left            =   4860
      TabIndex        =   8
      ToolTipText     =   "...erfragt beim Speichern jedesmal einen Listennamen. Damit können mehrere Backup-Aufträge abgelegt werden."
      Top             =   5520
      Width           =   2895
   End
   Begin VB.CommandButton cmdAbbruch 
      Caption         =   "&Beenden ohne Speichern"
      Height          =   375
      Left            =   3540
      TabIndex        =   18
      Top             =   5880
      Width           =   2055
   End
   Begin VB.CommandButton cmdBackup 
      BackColor       =   &H000000FF&
      Caption         =   "&Backup starten"
      Height          =   375
      Left            =   60
      Style           =   1  'Grafisch
      TabIndex        =   20
      Top             =   5880
      Width           =   1575
   End
   Begin VB.CommandButton CmdEnde 
      Caption         =   "Speichern und &Beenden"
      Height          =   375
      Left            =   5700
      TabIndex        =   17
      Top             =   5880
      Width           =   2055
   End
   Begin VB.OptionButton Option1 
      Caption         =   "... nur neuere Dateien kopieren"
      Height          =   255
      Index           =   1
      Left            =   4860
      TabIndex        =   7
      ToolTipText     =   "... es werden nur  Dateien mit neuerem Speicherdatum kopiert"
      Top             =   4580
      Value           =   -1  'True
      Width           =   2955
   End
   Begin VB.OptionButton Option1 
      Caption         =   "... immer alles kopieren"
      Height          =   255
      Index           =   0
      Left            =   4860
      TabIndex        =   6
      Tag             =   "1"
      Top             =   4320
      Width           =   2955
   End
   Begin ComctlLib.ListView lstPrg 
      Height          =   3735
      Left            =   4800
      TabIndex        =   5
      Top             =   480
      Width           =   3015
      _ExtentX        =   5318
      _ExtentY        =   6588
      LabelWrap       =   -1  'True
      HideSelection   =   -1  'True
      _Version        =   327682
      ForeColor       =   -2147483640
      BackColor       =   -2147483643
      BorderStyle     =   1
      Appearance      =   1
      NumItems        =   0
   End
   Begin VB.CommandButton cmdDel 
      Caption         =   "&<"
      Height          =   495
      Left            =   4320
      TabIndex        =   4
      ToolTipText     =   "...aus der Kopierliste löschen"
      Top             =   3720
      Width           =   375
   End
   Begin VB.Frame Frame2 
      Caption         =   "Backup - Ziel "
      ForeColor       =   &H000000FF&
      Height          =   1215
      Left            =   120
      TabIndex        =   14
      Top             =   4260
      Width           =   4575
      Begin VB.TextBox TxtBackupPfad 
         Height          =   315
         Left            =   1680
         TabIndex        =   26
         ToolTipText     =   "... Standard ist '\HSBackup\', kann auch leer bleiben"
         Top             =   600
         Width           =   2775
      End
      Begin VB.CheckBox Check5 
         Caption         =   "... autom. Laufwerksbezeichner einfügen (z.B. Disk_C)"
         Height          =   255
         Left            =   120
         TabIndex        =   15
         ToolTipText     =   "...setzen Sie diese Option immer, wenn Sie aus mehreren Laufwerken kopieren!"
         Top             =   900
         Value           =   1  'Aktiviert
         Width           =   4275
      End
      Begin VB.TextBox txtZiel 
         Height          =   315
         Left            =   1680
         TabIndex        =   13
         Top             =   240
         Visible         =   0   'False
         Width           =   2775
      End
      Begin VB.DriveListBox Drive2 
         Height          =   315
         Left            =   1680
         TabIndex        =   21
         Top             =   240
         Width           =   2775
      End
      Begin VB.Label Label5 
         Caption         =   "Backup-LW"
         Height          =   255
         Left            =   120
         TabIndex        =   28
         Top             =   300
         Width           =   1515
      End
      Begin VB.Label Label4 
         Caption         =   "Backup-Pfadname"
         Height          =   255
         Left            =   120
         TabIndex        =   27
         Top             =   660
         Width           =   1515
      End
   End
   Begin VB.CommandButton cmdWahl 
      Caption         =   "&>"
      Height          =   3495
      Left            =   4320
      TabIndex        =   3
      ToolTipText     =   "... der Kopierliste hinzufügen"
      Top             =   120
      Width           =   375
   End
   Begin VB.Frame Frame1 
      Caption         =   "Backup - Quelle "
      ForeColor       =   &H00FF0000&
      Height          =   4215
      Left            =   120
      TabIndex        =   22
      Top             =   0
      Width           =   4095
      Begin VB.TextBox txtKopier 
         BackColor       =   &H80000018&
         Height          =   285
         Left            =   120
         Locked          =   -1  'True
         TabIndex        =   12
         ToolTipText     =   "...aktuelle Auswahl"
         Top             =   480
         Width           =   3855
      End
      Begin VB.FileListBox File1 
         Height          =   1260
         Hidden          =   -1  'True
         Left            =   120
         System          =   -1  'True
         TabIndex        =   2
         Top             =   2880
         Width           =   3855
      End
      Begin VB.DirListBox Dir1 
         Height          =   1440
         Left            =   120
         TabIndex        =   1
         Top             =   1320
         Width           =   3855
      End
      Begin VB.DriveListBox Drive1 
         Height          =   315
         Left            =   120
         TabIndex        =   0
         Top             =   840
         Width           =   3855
      End
      Begin VB.Label Label1 
         Caption         =   "Laufwerk/Pfad/Datei"
         Height          =   255
         Left            =   120
         TabIndex        =   23
         Top             =   240
         Width           =   1935
      End
   End
   Begin VB.Label Label3 
      Caption         =   "nach                 Fehlern abbrechen"
      Height          =   195
      Left            =   180
      TabIndex        =   25
      Top             =   5580
      Width           =   2655
   End
   Begin VB.Label Label2 
      Caption         =   "Kopierliste"
      Height          =   255
      Left            =   4800
      TabIndex        =   24
      Top             =   120
      Width           =   2895
   End
End
Attribute VB_Name = "frmWahl"
Attribute VB_GlobalNameSpace = False
Attribute VB_Creatable = False
Attribute VB_PredeclaredId = True
Attribute VB_Exposed = False
Dim Kopier As String
Dim AendernFlag As Boolean
Dim itmX As ListItem
Dim CancleFlag As Boolean

Private Sub Check1_Click()
If Check1.Value = 1 Then
    CmdLoad.Visible = True
    AendernFlag = True
Else
    CmdLoad.Visible = False
End If
End Sub



Private Sub cmdAbbruch_Click()
Unload Me
End Sub

Private Sub cmdBackup_Click()
If AendernFlag = True Then Call SaveList
FlagBackup = True
Unload Me
End Sub

Private Sub cmdDel_Click()
If lstPrg.SelectedItem > "" Then
    antw = MsgBox("Sind Sie sicher, daß sie den ausgewählten Eintrag löschen wollen?", vbQuestion + vbYesNo, "Löschen?")
    If antw = vbYes Then
        AendernFlag = True
        idx = lstPrg.SelectedItem
        lstPrg.ListItems.Remove idx
        txtKopier = ""
    End If
End If
End Sub

Private Sub CmdEnde_Click()
Call SaveList
Unload Me
End Sub

Private Sub CmdLoad_Click()
On Error GoTo Fehler
CommonDialog1.ShowOpen
If CommonDialog1.FileName > "" Then
    Datei = CommonDialog1.FileName
    Me.Caption = "Auswahl der Dateien (..." & Right(Datei, 15) & ")"
End If
Call Form_Load
raus:
Exit Sub
Fehler:
Resume raus
End Sub

Private Sub cmdWahl_Click()
On Error GoTo Fehler
If txtKopier > "" Then
  lstPrg.ListItems.Add 1, txtKopier, txtKopier
  AendernFlag = True
  txtKopier = ""
End If
raus:
Exit Sub
Fehler:
If Err = 35602 Then Resume raus  'Eintrag schon vorhanden!!
    
End Sub

Private Sub Dir1_Change()
txtKopier = Dir1.List(Dir1.ListIndex) & "\*.*"
stelle = InStr(txtKopier, "\\")
If stelle > 0 Then txtKopier = Left(txtKopier, stelle) & Mid(txtKopier, stelle + 2)
File1.Path = Dir1.Path  ' Dateipfad setzen.
End Sub

Private Sub Dir1_Click()
txtKopier = Dir1.List(Dir1.ListIndex) & "\*.*"
stelle = InStr(txtKopier, "\\")
If stelle > 0 Then txtKopier = Left(txtKopier, stelle) & Mid(txtKopier, stelle + 2)
End Sub

Private Sub Dir1_KeyUp(KeyCode As Integer, Shift As Integer)
txtKopier = Dir1.List(Dir1.ListIndex) & "\*.*"
stelle = InStr(txtKopier, "\\")
If stelle > 0 Then txtKopier = Left(txtKopier, stelle) & Mid(txtKopier, stelle + 2)
End Sub

Private Sub Dir1_MouseUp(Button As Integer, Shift As Integer, x As Single, Y As Single)
txtKopier = Dir1.List(Dir1.ListIndex) & "\*.*"
stelle = InStr(txtKopier, "\\")
If stelle > 0 Then txtKopier = Left(txtKopier, stelle) & Mid(txtKopier, stelle + 2)
End Sub

Private Sub Drive1_Change()
txtKopier = Left(Drive1.Drive, InStr(Drive1.Drive, ":")) & "\*.*"
Dir1.Path = Drive1.Drive    ' Verzeichnispfad setzen.
End Sub

Private Sub Drive1_GotFocus()
txtKopier = Left(Drive1.Drive, InStr(Drive1.Drive, ":")) & "\*.*"
End Sub

Private Sub Drive2_Change()
AendernFlag = True
txtZiel = Left(Drive2, 2)
End Sub

Private Sub Drive2_KeyUp(KeyCode As Integer, Shift As Integer)
AendernFlag = True
End Sub

Private Sub File1_Click()
txtKopier = Dir1 & "\" & File1.List(File1.ListIndex)
stelle = InStr(txtKopier, "\\")
If stelle > 0 Then txtKopier = Left(txtKopier, stelle) & Mid(txtKopier, stelle + 2)
End Sub

Private Sub Form_Load()

Me.Caption = "Konfig HS-Backup (..." & Right(Datei, 20) & ") vers. " & App.Major & "." & App.Minor & "." & App.Revision
Kopier = ""
TxtBackupPfad = ""
ErrAbbruch = Val(GetSetting("HS-Backup", "Einstellungen", "ErrAbbruch", "1000"))
TxtErr = ErrAbbruch




If FastMode Then
    Check3.Value = 1
Else
    Check3.Value = 0
End If

AendernFlag = False
' Listenansicht-Steuerelement muß sich in Berichtsansicht befinden.
lstPrg.ListItems.Clear
lstPrg.ColumnHeaders.Clear
lstPrg.View = lvwReport
lstPrg.ColumnHeaders.Add , "Datei", "Dateipfad", 10000
Call ListFill

End Sub

Public Sub ListFill()
On Error GoTo Fehler
    F1 = FreeFile

'    Drive2 = "e:"  'Voreinstellung
    
    Open Datei For Input As #F1
    
'    If Not EOF(F1) Then Line Input #F1, Zeile$
'    If InStr(Zeile$, "Ziel = ") > 0 Then
'        Drive2 = Trim(Mid(Zeile$, 7, 3)): FFlag = True
'        txtZiel = Trim(Mid(Zeile$, 7))
'        If Len(txtZiel) > 2 Then txtZiel.Visible = True
'    End If
'
'    If Not EOF(F1) Then Line Input #F1, Zeile$
'    If InStr(Zeile, "BackupPfadName = ") > 0 Then
'        BackupPfad = Trim(Mid(Zeile, 17))
'        If Left(BackupPfad, 1) <> "\" Then BackupPfad = "\" & BackupPfad
'        If Right(BackupPfad, 1) <> "\" Then BackupPfad = BackupPfad & "\"
'    End If
'
'    If Not EOF(F1) Then Line Input #F1, Zeile$
'    If InStr(Zeile$, "Option = ") > 0 Then idx = Val(Mid(Zeile$, 9)): FFlag = True
'    Option1(idx).Value = True
'    If FFlag = False Then
'        Dat = Zeile$
'        If Dat > "" Then lstPrg.ListItems.Add 1, Dat, Dat
'    End If
    
    
    While Not EOF(F1)
        Line Input #F1, Zeile$
        If Left(Zeile$, 1) = "#" Then
            'Konfiguration
            Gstelle = InStr(Zeile$, " =")
            If Gstelle > 0 Then
            Select Case Trim(Mid(Zeile$, 2, Gstelle - 1))
                Case "Ziel"
                    Drive2 = Trim(Mid(Zeile$, 8, 3))
                    txtZiel = Trim(Mid(Zeile$, 8))
                    If Len(txtZiel) > 2 Then txtZiel.Visible = True
                Case "BackupPfadName"
                    BackupPfad = Trim(Mid(Zeile, 18))
                    If Left(BackupPfad, 1) <> "\" Then BackupPfad = "\" & BackupPfad
                    If Right(BackupPfad, 1) <> "\" Then BackupPfad = BackupPfad & "\"
                Case "Option"
                    idx = Val(Mid(Zeile$, 10))
                    Option1(idx).Value = True
                Case "LW-Bezeichner"
                    LWBezFlag = CBool(Trim(Mid(Zeile, 18)))
                Case "ArchivBit"
                    ArchivbitFlag = CBool(Trim(Mid(Zeile, 14)))
                Case Else
                    s = 1
            End Select
            End If
        Else
            Dat = Zeile$
            If InStr(Left(Dat, 3), "\") = 0 Then Dat = ""
            If Dat > "" Then lstPrg.ListItems.Add 1, Dat, Dat
        End If
    Wend
    If Len(BackupPfad) > 2 Then TxtBackupPfad = BackupPfad
Close
If LWBezFlag Then
    Check5.Value = 1
Else
    Check5.Value = 0
End If

If ArchivbitFlag Then
    Check4.Value = 1
Else
    Check4.Value = 0
End If


raus:
Exit Sub
Fehler:
MsgBox Error$
Resume raus:
End Sub

Private Sub Form_Unload(Cancel As Integer)
If CancleFlag = True Then Cancel = True
CancleFlag = False
End Sub

Private Sub Frame2_DblClick()
txtZiel.Visible = Not txtZiel.Visible
End Sub


Private Sub lstPrg_ColumnClick(ByVal ColumnHeader As ComctlLib.ColumnHeader)
If lstPrg.SortOrder = lvwAscending Then
    lstPrg.SortOrder = lvwDescending
Else
    lstPrg.SortOrder = lvwAscending
End If
lstPrg.Sorted = True
End Sub

Private Sub lstPrg_DblClick()
Call cmdDel_Click
End Sub

Private Sub Option1_Click(Index As Integer)
Option1(0).Tag = Index
End Sub

Public Sub SaveList()
On Error GoTo Fehler

SaveSetting "HS-Backup", "Einstellungen", "ErrAbbruch", TxtErr
SaveSetting "HS-Backup", "Einstellungen", "Fastmode", Check3.Value
'SaveSetting "HS-Backup", "Einstellungen", "ArchivBit", Check4.Value
'SaveSetting "HS-Backup", "Einstellungen", "LW-Bezeichner", Check5.Value



Close
If Check1.Value = 1 Then
    CommonDialog1.FileName = Datei
    CommonDialog1.ShowSave
    Datei = CommonDialog1.FileName
End If
F1 = FreeFile
Anzahl = lstPrg.ListItems.Count
Ziel = Left(Drive2, 2)
If txtZiel <> "" Then Ziel = txtZiel
If Right(Ziel, 1) = "\" Then Ziel = Left(txtZiel, Len(Ziel) - 1)
txtZiel = Ziel
BackupPfad = TxtBackupPfad
    If Len(BackupPfad) > 2 Then
        If Left(BackupPfad, 1) <> "\" Then BackupPfad = "\" & BackupPfad
        If Right(BackupPfad, 1) <> "\" Then BackupPfad = BackupPfad & "\"
    End If
    
test = Dir(Ziel, vbDirectory)
CancleFlag = False
If test = "" Then
'geändert 11.04.02
'    MsgBox "Der angegebene Zielpfad kann nicht gefunden werden!", vbCritical, "Daten werden nicht gespeichert"
'    CancleFlag = True
Else
    Open Datei For Output As #F1
    Print #F1, "#Ziel = "; Ziel
    Print #F1, "#BackupPfadName = "; BackupPfad
    Print #F1, "#Option = "; Option1(0).Tag
    Print #F1, "#LW-Bezeichner = "; Check5.Value
    Print #F1, "#ArchivBit = "; Check4.Value

    If Anzahl > 0 Then
        For i = 1 To Anzahl
          If lstPrg.ListItems(i) > "" Then Print #F1, lstPrg.ListItems(i)
        Next
    End If
    stelle = InStr(1, Datei, "\")
    Do While stelle > 0
        start = stelle
        stelle = InStr(start + 1, Datei, "\")
    Loop
    Dim LnkName As String
    LnkName = Mid(Datei, start + 1)
    LnkName = "HS-Backup " & Left(LnkName, Len(LnkName) - 3)
    a = CreateShellLink(LnkName, App.Path & "\" & App.EXEName & ".exe", App.Path, Datei, App.Path & "\" & App.EXEName & ".exe", 0, SHOWNORMAL)
    If a = True Then MsgBox "Eine Verknüpfung mit dem Namen '" & LnkName & "' wurde unter " & App.Path & " erstellt!", vbInformation
End If
raus:
Close
Exit Sub
Fehler:
Resume raus
End Sub

Private Sub TxtBackupPfad_DblClick()
TxtBackupPfad = "\HSBackup\"
End Sub
