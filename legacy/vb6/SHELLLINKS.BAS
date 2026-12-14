Attribute VB_Name = "Module2"
Public Enum SHOWCMDFLAGS
    SHOWNORMAL = 1
    'SHOWNORMAL = 5
    SHOWMAXIMIZE = 3
    SHOWMINIMIZE = 7
End Enum


'Das IShellLinkA Interface MUSS ins Projekt eingebunden sein
'Die Datei heiﬂt Shelllnk.tlb und befindet sich auf der VB-CD
'=> auf der VB-CD diese Datei suchen und nach C:\Windows\System kopieren
'Dann Men¸ 'Projekt'->'Verweise'->'Durchsuchen' und die Datei Shelllnk.tlb w‰hlen
'Dialoge mit Ok schlieﬂen.
'
'Aufruf z.B.:
'a = CreateShellLink("C:\Testlink", "C:\Programme\Application.exe", "C:\", "", "C:\Programme\Application.exe", 0, SHOWNORMAL)
'
Public Function CreateShellLink(LinkName$, ExeFile$, WorkDir$, CmdArgs$, Icon$, IID&, Showflag As SHOWCMDFLAGS) As Long
    Dim LinkDatei$                       ' LinkName mit extension
    Dim AppPath$
    Dim ShellLink As ShellLinkA          ' IShellLinkA instance
    Dim PersistFile As IPersistFile      ' IPersistFile instance
    Const lnk$ = ".lnk"
    
    If LinkName = "" Or ExeFile = "" Then Exit Function
    AppPath = App.Path: If Right$(AppPath, 1) <> "\" Then AppPath = AppPath & "\"
    LinkDatei = IIf(InStr(LinkName, "\"), LinkName & lnk, AppPath & LinkName & lnk)
    
    CreateShellLink = False
    On Error GoTo Fehler
    
    Set ShellLink = New ShellLinkA
    Set PersistFile = ShellLink
    
     
      ShellLink.SetPath ExeFile
      If (WorkDir <> "") Then ShellLink.SetWorkingDirectory WorkDir
      If (CmdArgs <> "") Then ShellLink.SetArguments CmdArgs
      If (Icon <> "") Then ShellLink.SetIconLocation Icon, IID
      ShellLink.SetShowCmd IIf(Showflag = 0, SHOWNORMAL, Showflag)
   
    
    ShellLink.Resolve 0, SLR_UPDATE
    PersistFile.Save StrConv(LinkDatei, vbUnicode), 0
    CreateShellLink = True
    
Fehler:
    Set PersistFile = Nothing                       ' Aufr‰umen
    Set ShellLink = Nothing
End Function



