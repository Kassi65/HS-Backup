VERSION 5.00
Begin VB.Form frmMsgbox 
   BorderStyle     =   1  'Fest Einfach
   Caption         =   "Form2"
   ClientHeight    =   6600
   ClientLeft      =   210
   ClientTop       =   165
   ClientWidth     =   8775
   Icon            =   "frmMsgbox.frx":0000
   LinkTopic       =   "Form2"
   MaxButton       =   0   'False
   MinButton       =   0   'False
   ScaleHeight     =   6600
   ScaleWidth      =   8775
   StartUpPosition =   2  'Bildschirmmitte
   Begin VB.CommandButton Command1 
      Caption         =   "&OK"
      Height          =   375
      Left            =   6840
      TabIndex        =   0
      Top             =   6120
      Width           =   1815
   End
   Begin VB.Image Image1 
      Height          =   480
      Left            =   120
      Picture         =   "frmMsgbox.frx":0442
      Top             =   120
      Width           =   480
   End
   Begin VB.Label lblCopyright 
      ForeColor       =   &H00FF0000&
      Height          =   255
      Left            =   240
      TabIndex        =   2
      Top             =   6120
      Width           =   6375
   End
   Begin VB.Label Label1 
      Caption         =   "Label1"
      Height          =   5775
      Left            =   840
      TabIndex        =   1
      Top             =   120
      Width           =   7695
   End
End
Attribute VB_Name = "frmMsgbox"
Attribute VB_GlobalNameSpace = False
Attribute VB_Creatable = False
Attribute VB_PredeclaredId = True
Attribute VB_Exposed = False
Private Sub Command1_Click()
Unload Me
End Sub

