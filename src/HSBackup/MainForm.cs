using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.Automation;
using Microsoft.Win32;
using HubeSoft.Design;
using static HubeSoft.Backup.Texte;

namespace HubeSoft.Backup
{
    /// <summary>
    /// Hauptfenster. Aufbau von oben nach unten:
    /// Menüzeile · Kopfbereich · Karte „Quellen“ (Werkzeugleiste + Liste bzw. Ablagefläche) ·
    /// Karte „Ziel und Optionen“ (Raster: Bezeichnung | Eingabe) · Aktionsleiste (Status, Fortschritt, Knöpfe).
    /// Alle Zeilen liegen in TableLayoutPanels: Elemente mit Anchor = Left werden darin vertikal mittig ausgerichtet.
    /// </summary>
    internal sealed class MainForm : Form
    {
        /// <summary>Ein Listeneintrag: Quelle und Ergebnis des letzten Laufs.</summary>
        private sealed class Entry
        {
            public Entry(BackupSource source) { Source = source; }
            public BackupSource Source { get; }
            public StatusKind Kind { get; set; } = StatusKind.Ready;
            /// <summary>Text der Spalte „Ergebnis“ – als Funktion, damit er der Sprache folgt.</summary>
            public Func<string> Result { get; set; } = () => "";
            public string Art => T(Source.IsFolder ? "Art_Ordner" : "Art_Datei");
        }

        // Alle sichtbaren Texte setzt ApplyTexts() – nur so wirkt ein Sprachwechsel sofort.
        // „&“ in den Texten markiert das Tastenkürzel (Alt + Buchstabe); je Sprache jedes nur einmal.

        private readonly string startJobPath;
        private readonly bool startNow;
        private readonly bool auto;

        // Menü
        private readonly MenuStrip menu = new MenuStrip();
        private readonly ToolStripMenuItem mnuFile = new ToolStripMenuItem();
        private readonly ToolStripMenuItem mnuNew = new ToolStripMenuItem { ShortcutKeys = Keys.Control | Keys.N };
        private readonly ToolStripMenuItem mnuOpen = new ToolStripMenuItem { ShortcutKeys = Keys.Control | Keys.O };
        private readonly ToolStripMenuItem mnuSave = new ToolStripMenuItem { ShortcutKeys = Keys.Control | Keys.S };
        private readonly ToolStripMenuItem mnuSaveAs = new ToolStripMenuItem();
        private readonly ToolStripMenuItem mnuShortcut = new ToolStripMenuItem();
        private readonly ToolStripMenuItem mnuLogFolder = new ToolStripMenuItem();
        private readonly ToolStripMenuItem mnuExit = new ToolStripMenuItem();
        private readonly ToolStripMenuItem mnuTheme = new ToolStripMenuItem();
        private readonly ToolStripMenuItem mnuSystem = new ToolStripMenuItem { Tag = ThemeMode.System };
        private readonly ToolStripMenuItem mnuLight = new ToolStripMenuItem { Tag = ThemeMode.Hell };
        private readonly ToolStripMenuItem mnuDark = new ToolStripMenuItem { Tag = ThemeMode.Dunkel };
        private readonly SprachMenu mnuLanguage = new SprachMenu();
        private readonly ToolStripMenuItem mnuHelp = new ToolStripMenuItem();
        private readonly ToolStripMenuItem mnuCmdLine = new ToolStripMenuItem();
        private readonly ToolStripMenuItem mnuWebsite = new ToolStripMenuItem();
        private readonly ToolStripMenuItem mnuAbout = new ToolStripMenuItem();

        // Kopf und Layout
        private readonly HeaderBanner header = new HeaderBanner();
        private readonly TableLayoutPanel root = new TableLayoutPanel();
        private readonly CardPanel listCard = new CardPanel();
        private readonly CardTable settingsCard = new CardTable();

        // Karte „Quellen“
        private readonly Label lblListTitle = new Label { AutoSize = true, UseMnemonic = false };
        private readonly Label lblCount = new Label { AutoSize = true, UseMnemonic = false };
        private readonly Button btnAddFolder = new Button();
        private readonly Button btnAddFiles = new Button();
        private readonly Button btnRemove = new Button();
        private readonly SmoothListView list = new SmoothListView();
        private readonly DropZone dropZone = new DropZone();

        // Karte „Ziel und Optionen“
        private readonly Label lblTarget = new Label { AutoSize = true };
        private readonly TextBox txtTarget = new TextBox { BorderStyle = BorderStyle.FixedSingle };
        private readonly Button btnTarget = new Button();
        private readonly Label lblSub = new Label { AutoSize = true };
        private readonly TextBox txtSub = new TextBox { BorderStyle = BorderStyle.FixedSingle };
        private readonly Label lblSubHint = new Label { AutoSize = true, UseMnemonic = false };
        private readonly Label lblMode = new Label { AutoSize = true };
        private readonly RadioButton rbChanged = new RadioButton { AutoSize = true, Checked = true };
        private readonly RadioButton rbAll = new RadioButton { AutoSize = true };
        private readonly Label lblOptions = new Label { AutoSize = true };
        private readonly CheckBox chkDrive = new CheckBox { AutoSize = true };
        private readonly CheckBox chkArchive = new CheckBox { AutoSize = true };
        private readonly CheckBox chkFolderTime = new CheckBox { AutoSize = true, Checked = true };
        private readonly Label lblLimit = new Label { AutoSize = true };
        private readonly NumericUpDown numLimit = new NumericUpDown { Minimum = 1, Maximum = 1000000, Value = BackupJob.DefaultErrorLimit, ThousandsSeparator = true };
        private readonly Label lblLimitHint = new Label { AutoSize = true, UseMnemonic = false };
        private readonly Label lblRetries = new Label { AutoSize = true };
        private readonly NumericUpDown numRetries = new NumericUpDown { Minimum = 0, Maximum = BackupJob.MaxRetries, Value = BackupJob.DefaultRetries };
        private readonly Label lblParallel = new Label { AutoSize = true };
        private readonly NumericUpDown numParallel = new NumericUpDown { Minimum = 1, Maximum = BackupJob.MaxParallel, Value = BackupJob.DefaultParallel };
        private readonly Label lblParallelHint = new Label { AutoSize = true, UseMnemonic = false };
        private readonly Label lblRetriesHint = new Label { AutoSize = true, UseMnemonic = false };
        private readonly Label lblExample = new Label { AutoSize = false, AutoEllipsis = true, UseMnemonic = false };
        private readonly Label lblPlaceholder = new Label { AutoSize = true, UseMnemonic = false };    // leere Bezeichnung für die Beispielzeile
        private readonly Label lblPlaceholder2 = new Label { AutoSize = true, UseMnemonic = false };   // … und für die zweite Optionszeile
        private readonly ToolTip toolTip = new ToolTip();

        // Aktionsleiste
        private readonly Label lblStatus = new Label { AutoSize = false, AutoEllipsis = true, UseMnemonic = false };
        private readonly Label lblFile = new Label { AutoSize = false, AutoEllipsis = true, UseMnemonic = false };
        private readonly SlimProgressBar progress = new SlimProgressBar();
        private readonly Button btnLog = new Button();
        private readonly Button btnStart = new Button();

        private Func<string> statusText;       // Statuszeile und Dateizeile als Funktion, damit sie
        private Func<string> fileText;         // einem Sprachwechsel folgen; null = leer
        private ThemeMode themeMode;
        private Palette palette = Palette.Light;
        private CancellationTokenSource cts;   // != null, solange ein Backup läuft
        private bool closeWhenDone;
        private bool loading;                  // unterdrückt „geändert“ beim Befüllen der Felder
        private bool dirty;
        private string jobPath;                // null = neuer, noch nicht gespeicherter Auftrag
        private string lastLog;
        private int textPad;

        private bool Running => cts != null;

        /// <summary>Exitcode für den Aufruf per Kommandozeile (siehe Program).</summary>
        public int ExitCode { get; private set; }

        public MainForm(string jobPath, bool startNow, bool auto)
        {
            startJobPath = jobPath;
            this.startNow = startNow;
            this.auto = auto;
            themeMode = Settings.LoadTheme();
            palette = ThemeHelper.Resolve(themeMode);
            BuildUi();
            ApplyTexts();
            WireEvents();
            UpdateUi();
        }

        /// <summary>Rechnet eine für 10 pt bei 96 dpi gedachte Pixelgröße auf Schrift und Bildschirm um.</summary>
        private int S(int px) => (int)Math.Round(px * DeviceDpi / 96f * Font.SizeInPoints / 10f);

        // ------------------------------------------------------------------ Aufbau

        private void BuildUi()
        {
            Text = AppInfo.Name;
            Font = ThemeHelper.CreateBaseFont();   // Systemschrift (folgt „Textgröße“), mindestens 10 pt
            AutoScaleMode = AutoScaleMode.None;    // skaliert wird über S() passend zu Schrift und DPI
            Size = new Size(S(1020), S(800));
            MinimumSize = new Size(S(900), S(700));
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;
            textPad = S(12);
            Icon appIcon = LoadAppIcon(32);
            if (appIcon != null) Icon = appIcon;

            // Menüzeile
            mnuFile.DropDownItems.AddRange(new ToolStripItem[]
            {
                mnuNew, mnuOpen, mnuSave, mnuSaveAs, new ToolStripSeparator(),
                mnuShortcut, mnuLogFolder, new ToolStripSeparator(), mnuExit,
            });
            mnuTheme.DropDownItems.AddRange(new ToolStripItem[] { mnuSystem, mnuLight, mnuDark });
            mnuHelp.DropDownItems.AddRange(new ToolStripItem[] { mnuCmdLine, mnuWebsite, new ToolStripSeparator(), mnuAbout });
            menu.Items.AddRange(new ToolStripItem[] { mnuFile, mnuTheme, mnuLanguage, mnuHelp });
            menu.Font = Font;
            menu.Padding = new Padding(S(8), S(2), 0, S(2));
            MainMenuStrip = menu;

            // Kopfbereich
            header.Dock = DockStyle.Top;
            header.Height = S(76);
            header.Padding = new Padding(S(20), 0, S(20), 0);
            header.Gap = S(14);
            header.Title = AppInfo.Name;
            header.TitleFont = new Font(Font.FontFamily, Font.SizeInPoints + 6f, FontStyle.Bold);
            header.SubtitleFont = Font;
            Icon big = LoadAppIcon(S(44));
            if (big != null) header.Logo = big.ToBitmap();
            header.AllowDrop = true;

            BuildListCard();
            BuildSettingsCard();
            TableLayoutPanel actionBar = BuildActionBar();

            // Hauptraster: Quellen (füllt) · Ziel und Optionen · Aktionsleiste
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowCount = 3;
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.Padding = new Padding(S(20), S(16), S(20), S(16));
            listCard.Dock = DockStyle.Fill;
            listCard.Margin = new Padding(0, 0, 0, S(12));
            settingsCard.Dock = DockStyle.Fill;
            settingsCard.Margin = new Padding(0, 0, 0, S(14));
            actionBar.Dock = DockStyle.Fill;
            actionBar.Margin = Padding.Empty;
            root.Controls.Add(listCard, 0, 0);
            root.Controls.Add(settingsCard, 0, 1);
            root.Controls.Add(actionBar, 0, 2);

            // Reihenfolge wichtig für das Docking: Fill zuerst, Menüzeile zuletzt (ganz oben)
            Controls.Add(root);
            Controls.Add(header);
            Controls.Add(menu);

            // Tab-Reihenfolge = Lesereihenfolge. Bezeichnungen mit Tastenkürzel springen zum nächsten Element.
            int tab = 0;
            foreach (Control c in new Control[] { root, listCard, btnAddFolder, btnAddFiles, btnRemove, dropZone, list,
                         settingsCard,   // Reihenfolge innerhalb der Karte: siehe BuildSettingsCard
                         actionBar, btnLog, btnStart })
                c.TabIndex = tab++;
        }

        private void BuildListCard()
        {
            listCard.Radius = S(8);
            listCard.Padding = new Padding(S(16), S(12), S(16), S(16));

            // Werkzeugleiste: Titel · Anzahl · (Abstand) · Knöpfe – alle vertikal mittig
            var toolbar = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 6, RowCount = 1, Margin = Padding.Empty };
            for (int c = 0; c < 6; c++)
                toolbar.ColumnStyles.Add(c == 2 ? new ColumnStyle(SizeType.Percent, 100) : new ColumnStyle(SizeType.AutoSize));
            lblListTitle.Font = new Font(Font.FontFamily, Font.SizeInPoints + 2f, FontStyle.Bold);
            lblListTitle.Anchor = AnchorStyles.Left;
            lblListTitle.Margin = new Padding(0, 0, S(10), 0);
            lblCount.Anchor = AnchorStyles.Left;
            lblCount.Margin = new Padding(0, S(2), 0, 0);
            foreach (Button b in new[] { btnAddFolder, btnAddFiles, btnRemove })
            {
                PrepareButton(b, false);
                b.Margin = new Padding(S(8), 0, 0, 0);
            }
            toolbar.Controls.Add(lblListTitle, 0, 0);
            toolbar.Controls.Add(lblCount, 1, 0);
            toolbar.Controls.Add(new Label { AutoSize = true, Margin = Padding.Empty }, 2, 0);
            toolbar.Controls.Add(btnAddFolder, 3, 0);
            toolbar.Controls.Add(btnAddFiles, 4, 0);
            toolbar.Controls.Add(btnRemove, 5, 0);

            var spacer = new Panel { Dock = DockStyle.Top, Height = S(12) };

            // Liste und Ablagefläche teilen sich den Platz; sichtbar ist je nach Inhalt eins von beiden
            var host = new Panel { Dock = DockStyle.Fill };
            list.View = View.Details;
            list.FullRowSelect = true;
            list.HideSelection = false;
            list.ShowItemToolTips = true;
            list.BorderStyle = BorderStyle.None;
            list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            list.Dock = DockStyle.Fill;
            list.AllowDrop = true;
            list.OwnerDraw = true;
            list.SmallImageList = new ImageList { ImageSize = new Size(1, S(34)) };   // bestimmt die Zeilenhöhe
            list.Columns.Add("", S(430));
            list.Columns.Add("", S(200));
            list.Columns.Add("", S(240));

            dropZone.Dock = DockStyle.Fill;
            dropZone.AllowDrop = true;
            dropZone.Radius = S(8);
            dropZone.MainFont = new Font(Font.FontFamily, Font.SizeInPoints + 3f);

            host.Controls.Add(list);
            host.Controls.Add(dropZone);
            listCard.Controls.Add(host);
            listCard.Controls.Add(spacer);
            listCard.Controls.Add(toolbar);
        }

        /// <summary>
        /// Karte „Ziel und Optionen“: je Zeile ein Raster aus Bezeichnung und Eingaben. Bezeichnung und
        /// Eingabefeld liegen bewusst im selben Container – nur so melden Screenreader das Tastenkürzel
        /// der Bezeichnung beim Feld. Eine gemeinsame Mindestbreite der Bezeichnungen sorgt dafür,
        /// dass alle Eingaben an derselben Kante beginnen.
        /// </summary>
        private void BuildSettingsCard()
        {
            settingsCard.Radius = S(8);
            settingsCard.AutoSize = true;
            settingsCard.Padding = new Padding(S(16), S(12), S(16), S(12));
            settingsCard.ColumnCount = 1;
            settingsCard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            settingsCard.RowCount = 9;
            for (int i = 0; i < 9; i++) settingsCard.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Zeile 1: Zielordner
            PrepareButton(btnTarget, false);
            txtTarget.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            txtTarget.Margin = new Padding(0, 0, S(8), 0);
            btnTarget.Anchor = AnchorStyles.Left;
            btnTarget.Margin = Padding.Empty;

            // Zeile 2: Sicherungsordner im Ziel (in der .bu-Datei: BackupPfadName)
            txtSub.Width = S(220);
            txtSub.Anchor = AnchorStyles.Left;
            txtSub.Margin = Padding.Empty;
            lblSubHint.Anchor = AnchorStyles.Left;
            lblSubHint.Margin = new Padding(S(12), 0, 0, 0);

            // Zeile 3: Kopiermodus
            rbChanged.Anchor = rbAll.Anchor = AnchorStyles.Left;
            rbChanged.Margin = new Padding(0, 0, S(20), 0);
            rbAll.Margin = Padding.Empty;

            // Zeile 4: Optionen
            chkDrive.Anchor = chkArchive.Anchor = AnchorStyles.Left;
            chkDrive.Margin = new Padding(0, 0, S(20), 0);
            chkArchive.Margin = Padding.Empty;
            chkFolderTime.Anchor = AnchorStyles.Left;
            chkFolderTime.Margin = Padding.Empty;

            // Zeile 5: Fehlergrenze
            numLimit.Width = S(110);
            numLimit.Anchor = AnchorStyles.Left;
            numLimit.Margin = Padding.Empty;
            numLimit.TextAlign = HorizontalAlignment.Right;
            lblLimitHint.Anchor = AnchorStyles.Left;
            lblLimitHint.Margin = new Padding(S(12), 0, 0, 0);

            // Zeile 6: Wiederholungen bei Fehlern
            numRetries.Width = S(110);
            numRetries.Anchor = AnchorStyles.Left;
            numRetries.Margin = Padding.Empty;
            numRetries.TextAlign = HorizontalAlignment.Right;
            lblRetriesHint.Anchor = AnchorStyles.Left;
            lblRetriesHint.Margin = new Padding(S(12), 0, 0, 0);

            // Zeile 7: gleichzeitige Kopien
            numParallel.Width = S(110);
            numParallel.Anchor = AnchorStyles.Left;
            numParallel.Margin = Padding.Empty;
            numParallel.TextAlign = HorizontalAlignment.Right;
            lblParallelHint.Anchor = AnchorStyles.Left;
            lblParallelHint.Margin = new Padding(S(12), 0, 0, 0);

            // Zeile 8: Beispiel, wohin gesichert wird
            lblExample.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            lblExample.Height = TextRenderer.MeasureText("Ag", Font).Height + S(2);
            lblExample.Margin = Padding.Empty;

            var rows = new[]
            {
                SettingsRow(1, lblTarget, txtTarget, btnTarget),
                SettingsRow(3, lblSub, txtSub, lblSubHint),
                SettingsRow(3, lblMode, rbChanged, rbAll),
                SettingsRow(3, lblOptions, chkDrive, chkArchive),
                SettingsRow(2, lblPlaceholder2, chkFolderTime),
                SettingsRow(3, lblLimit, numLimit, lblLimitHint),
                SettingsRow(3, lblRetries, numRetries, lblRetriesHint),
                SettingsRow(3, lblParallel, numParallel, lblParallelHint),
                SettingsRow(1, lblPlaceholder, lblExample),
            };
            rows[rows.Length - 1].Margin = new Padding(0, S(6), 0, S(2));
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].TabIndex = i;
                settingsCard.Controls.Add(rows[i], 0, i);
            }
        }

        /// <summary>Eine Zeile der Einstellungskarte; die Spalte <paramref name="fillColumn"/> nimmt den Rest der Breite.</summary>
        private TableLayoutPanel SettingsRow(int fillColumn, params Control[] controls)
        {
            int columns = Math.Max(controls.Length, fillColumn + 1);
            TableLayoutPanel row = NewRow(columns, fillColumn);
            row.Margin = new Padding(0, S(4), 0, S(4));
            for (int i = 0; i < controls.Length; i++)
            {
                controls[i].TabIndex = i;   // Bezeichnung direkt vor ihrem Feld
                row.Controls.Add(controls[i], i, 0);
            }
            return row;
        }

        private TableLayoutPanel BuildActionBar()
        {
            var bar = new TableLayoutPanel { AutoSize = true, ColumnCount = 3, RowCount = 3 };
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            for (int i = 0; i < 3; i++) bar.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            int lineH = TextRenderer.MeasureText("Ag", Font).Height;
            lblStatus.Height = lineH + S(2);
            lblStatus.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            lblStatus.Margin = new Padding(S(2), 0, S(24), S(2));
            lblFile.Height = lineH + S(2);
            lblFile.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            lblFile.Margin = new Padding(S(2), 0, S(24), S(6));
            progress.Height = S(8);
            progress.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            progress.Margin = new Padding(S(2), 0, S(24), 0);

            PrepareButton(btnLog, false);
            btnLog.Anchor = AnchorStyles.Right;
            btnLog.Margin = new Padding(0, 0, S(10), 0);
            PrepareButton(btnStart, true);
            btnStart.Anchor = AnchorStyles.Right;
            btnStart.Margin = Padding.Empty;

            bar.Controls.Add(lblStatus, 0, 0);
            bar.Controls.Add(lblFile, 0, 1);
            bar.Controls.Add(progress, 0, 2);
            bar.Controls.Add(btnLog, 1, 0);
            bar.Controls.Add(btnStart, 2, 0);
            bar.SetRowSpan(btnLog, 3);
            bar.SetRowSpan(btnStart, 3);
            return bar;
        }

        /// <summary>Einzeiliges Raster, dessen Elemente vertikal mittig stehen.</summary>
        private static TableLayoutPanel NewRow(int columns, int fillColumn)
        {
            var t = new TableLayoutPanel { AutoSize = true, ColumnCount = columns, RowCount = 1, Dock = DockStyle.Fill };
            for (int i = 0; i < columns; i++)
                t.ColumnStyles.Add(i == fillColumn ? new ColumnStyle(SizeType.Percent, 100) : new ColumnStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            return t;
        }

        private void PrepareButton(Button b, bool primary)
        {
            b.AutoSize = true;
            b.AutoSizeMode = AutoSizeMode.GrowAndShrink;   // schrumpft auch beim Sprachwechsel
            b.MinimumSize = primary ? new Size(S(210), S(44)) : new Size(0, S(34));
            b.Padding = new Padding(S(10), 0, S(10), 0);
            b.TextAlign = ContentAlignment.MiddleCenter;
            b.Cursor = Cursors.Hand;
            if (primary) b.Font = new Font(Font.FontFamily, Font.SizeInPoints + 1f, FontStyle.Bold);
            b.EnabledChanged += (s, e) => StyleButton(b, primary);
            b.Tag = primary;
        }

        // ------------------------------------------------------------------ Sprache

        private void ApplyTexts()
        {
            menu.AccessibleName = T("Menuezeile");
            mnuFile.Text = T("Menu_Datei");
            mnuNew.Text = T("Menu_Neu");
            mnuOpen.Text = T("Menu_Oeffnen");
            mnuSave.Text = T("Menu_Speichern");
            mnuSaveAs.Text = T("Menu_SpeichernUnter");
            mnuShortcut.Text = T("Menu_Verknuepfung");
            mnuLogFolder.Text = T("Menu_Protokollordner");
            mnuExit.Text = T("Menu_Beenden");
            mnuTheme.Text = T("Menu_Darstellung");
            foreach (ToolStripMenuItem item in new[] { mnuSystem, mnuLight, mnuDark })
                item.Text = DesignTexte.T("Darstellung_" + (ThemeMode)item.Tag);
            mnuLanguage.TexteSetzen();
            mnuHelp.Text = T("Menu_Hilfe");
            mnuCmdLine.Text = T("Menu_Befehlszeile");
            mnuWebsite.Text = T("Menu_Webseite");
            mnuAbout.Text = F("Menu_Ueber", AppInfo.Name);

            lblListTitle.Text = T("Karte_Quellen");
            btnAddFolder.Text = T("Knopf_Ordner");
            btnAddFiles.Text = T("Knopf_Dateien");
            btnRemove.Text = T("Knopf_Entfernen");
            list.Columns[0].Text = T("Spalte_Pfad");
            list.Columns[1].Text = T("Spalte_Art");
            list.Columns[2].Text = T("Spalte_Ergebnis");
            list.AccessibleName = T("Karte_Quellen");
            list.AccessibleDescription = T("Liste_Info");
            foreach (ListViewItem item in list.Items)
            {
                var entry = (Entry)item.Tag;
                item.SubItems[1].Text = entry.Art;
                SetResult(item, entry.Result, entry.Kind);
            }
            list.Invalidate();
            dropZone.MainText = T("Ablage_Haupt");
            dropZone.SubText = T("Ablage_Unter");
            dropZone.AccessibleName = T("Ablage_Name");
            dropZone.Invalidate();

            lblTarget.Text = T("Feld_Ziel");
            btnTarget.Text = T("Knopf_Durchsuchen");
            btnTarget.AccessibleName = T("Name_ZielWaehlen");
            txtTarget.AccessibleName = T("Name_Ziel");
            txtTarget.AccessibleDescription = T("Info_Ziel");
            lblSub.Text = T("Feld_Unterordner");
            lblSubHint.Text = T("Hinweis_Unterordner");
            txtSub.AccessibleName = T("Name_Unterordner");
            txtSub.AccessibleDescription = lblSubHint.Text;
            lblMode.Text = T("Feld_Kopieren");
            rbChanged.Text = T("Wahl_Geaenderte");
            rbAll.Text = T("Wahl_Alle");
            lblOptions.Text = T("Feld_Optionen");
            chkDrive.Text = T("Option_Laufwerk");
            chkDrive.AccessibleDescription = T("Info_Laufwerk");
            chkArchive.Text = T("Option_Archivbit");
            chkArchive.AccessibleDescription = T("Info_Archivbit");
            chkFolderTime.Text = T("Option_Ordnerzeit");
            chkFolderTime.AccessibleDescription = T("Info_Ordnerzeit");
            lblLimit.Text = T("Feld_Fehlergrenze");
            lblLimitHint.Text = T("Hinweis_Fehlergrenze");
            NameNumber(numLimit, "Name_Fehlergrenze", "Name_FehlergrenzePfeile", lblLimitHint.Text);
            lblRetries.Text = T("Feld_Wiederholungen");
            lblRetriesHint.Text = T("Hinweis_Wiederholungen");
            NameNumber(numRetries, "Name_Wiederholungen", "Name_WiederholungenPfeile", lblRetriesHint.Text);
            lblParallel.Text = T("Feld_Parallel");
            lblParallelHint.Text = T("Hinweis_Parallel");
            NameNumber(numParallel, "Name_Parallel", "Name_ParallelPfeile", lblParallelHint.Text);
            AlignLabels();

            lblFile.AccessibleName = T("Name_AktuelleDatei");
            progress.AccessibleName = T("Name_Fortschritt");
            btnLog.Text = T("Knopf_Protokoll");
            btnStart.Text = T(Running ? "Knopf_Abbrechen" : "Knopf_Starten");
            btnStart.AccessibleName = T(Running ? "Name_Abbrechen" : "Name_Starten");

            UpdateTitle();
            UpdateExample();
            UpdateUi();
            if (statusText != null) lblStatus.Text = statusText();
            if (fileText != null) lblFile.Text = fileText();
        }

        private static void NameNumber(NumericUpDown box, string name, string arrows, string description)
        {
            box.AccessibleName = T(name);
            box.AccessibleDescription = description;
            if (box.Controls.Count > 0) box.Controls[0].AccessibleName = T(arrows);
        }

        /// <summary>Gibt allen Bezeichnungen dieselbe Breite, damit die Eingaben an einer Kante beginnen.</summary>
        private void AlignLabels()
        {
            var labels = new[] { lblTarget, lblSub, lblMode, lblOptions, lblLimit, lblRetries, lblParallel };
            int width = labels.Max(l => TextRenderer.MeasureText(l.Text.Replace("&", ""), Font).Width);
            foreach (Label l in labels.Concat(new[] { lblPlaceholder, lblPlaceholder2 }))
            {
                l.Anchor = AnchorStyles.Left;
                l.MinimumSize = new Size(width, 0);
                l.Margin = new Padding(0, 0, S(16), 0);
            }
        }

        private static Icon LoadAppIcon(int size)
        {
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("HubeSoft.Backup.app.ico"))
                    return s == null ? null : new Icon(s, size, size);
            }
            catch { return null; }
        }

        private void WireEvents()
        {
            foreach (Control c in new Control[] { this, list, dropZone, header })
            {
                c.DragEnter += OnDragEnter;
                c.DragDrop += OnDragDrop;
            }
            dropZone.DragLeave += (s, e) => dropZone.IsDragTarget = false;
            dropZone.Activated += (s, e) => ChooseFolder();

            // Liste: Zeilen und Spaltenköpfe werden selbst gezeichnet
            list.DrawColumnHeader += OnDrawColumnHeader;
            list.DrawItem += (s, e) => { };   // alles in DrawSubItem
            list.DrawSubItem += OnDrawSubItem;
            list.Resize += (s, e) => FitLastColumn();
            list.ColumnWidthChanged += (s, e) => { if (e.ColumnIndex < 2) FitLastColumn(); };
            list.ItemSelectionChanged += (s, e) => { list.Invalidate(e.Item.Bounds); UpdateUi(); };
            list.GotFocus += (s, e) => list.Invalidate();
            list.LostFocus += (s, e) => list.Invalidate();
            list.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete) RemoveSelected();
                if (e.Control && e.KeyCode == Keys.A)
                    foreach (ListViewItem i in list.Items) i.Selected = true;
            };
            // Doppelklick öffnet die Quelle im Explorer
            list.DoubleClick += (s, e) =>
            {
                if (list.SelectedItems.Count == 0) return;
                BackupSource src = ((Entry)list.SelectedItems[0].Tag).Source;
                if (src.IsFolder && Directory.Exists(src.Path)) Process.Start("explorer.exe", $"\"{src.Path}\"");
                else if (File.Exists(src.Path)) Process.Start("explorer.exe", $"/select,\"{src.Path}\"");
            };

            btnAddFolder.Click += (s, e) => ChooseFolder();
            btnAddFiles.Click += (s, e) => ChooseFiles();
            btnRemove.Click += (s, e) => RemoveSelected();

            btnTarget.Click += (s, e) =>
            {
                using (var dlg = new FolderBrowserDialog { Description = T("Dialog_Ziel"), ShowNewFolderButton = true })
                {
                    if (Directory.Exists(txtTarget.Text)) dlg.SelectedPath = txtTarget.Text;
                    if (dlg.ShowDialog(this) == DialogResult.OK) txtTarget.Text = dlg.SelectedPath;
                }
            };

            foreach (Control c in new Control[] { txtTarget, txtSub })
                c.TextChanged += (s, e) => { MarkDirty(); UpdateExample(); };
            foreach (RadioButton rb in new[] { rbChanged, rbAll })
                rb.CheckedChanged += (s, e) => MarkDirty();
            foreach (CheckBox cb in new[] { chkDrive, chkArchive, chkFolderTime })
                cb.CheckedChanged += (s, e) => { MarkDirty(); UpdateExample(); };
            numLimit.ValueChanged += (s, e) => MarkDirty();
            numRetries.ValueChanged += (s, e) => MarkDirty();
            numParallel.ValueChanged += (s, e) => MarkDirty();

            // Menü „Datei“
            mnuNew.Click += (s, e) => { if (ConfirmDiscard()) LoadJob(null, new BackupJob()); };
            mnuOpen.Click += (s, e) => OpenJob();
            mnuSave.Click += (s, e) => SaveJob(false);
            mnuSaveAs.Click += (s, e) => SaveJob(true);
            mnuShortcut.Click += (s, e) => CreateDesktopShortcut();
            mnuLogFolder.Click += (s, e) =>
            {
                Directory.CreateDirectory(AppInfo.LogFolder);
                Process.Start("explorer.exe", $"\"{AppInfo.LogFolder}\"");
            };
            mnuExit.Click += (s, e) => Close();

            foreach (ToolStripMenuItem item in new[] { mnuSystem, mnuLight, mnuDark })
            {
                item.Click += (s, e) =>
                {
                    var mode = (ThemeMode)((ToolStripMenuItem)s).Tag;
                    if (mode == themeMode) return;
                    themeMode = mode;
                    Settings.SaveTheme(mode);
                    ApplyTheme();
                };
            }
            mnuCmdLine.Click += (s, e) =>
                MessageBox.Show(this, Program.HelpText, T("Befehlszeile_Titel"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            mnuWebsite.Click += (s, e) => OpenWebsite();
            mnuAbout.Click += (s, e) => ShowAbout();

            mnuLanguage.Geaendert += (s, ev) =>
            {
                Settings.SaveLanguage(Sprache.Wahl);
                ApplyTexts();
                ApplyTheme();
                header.Invalidate();
            };

            // Fenster-Designs (Bildlaufleisten) lassen sich erst setzen, wenn das jeweilige
            // Steuerelement erzeugt ist – das geschieht nach dem Hauptfenster.
            list.HandleCreated += (s, e) => ThemeHelper.SetControlTheme(list.Handle, palette.IsDark);

            // Umstellungen in Windows (App-Modus, Kontrastdesign) sofort übernehmen
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

            btnStart.Click += (s, e) => StartOrCancel();
            btnLog.Click += (s, e) => { if (lastLog != null && File.Exists(lastLog)) Process.Start(lastLog); };

            Shown += OnShown;

            FormClosing += (s, e) =>
            {
                if (Running)
                {
                    // erst das laufende Backup sauber beenden, dann schließen
                    closeWhenDone = true;
                    cts.Cancel();
                    btnStart.Enabled = false;
                    e.Cancel = true;
                    return;
                }
                if (!auto && !ConfirmDiscard()) e.Cancel = true;
            };
        }

        private void OnShown(object sender, EventArgs e)
        {
            BackupJob job = new BackupJob();
            string path = startJobPath;
            if (path != null && File.Exists(path))
            {
                try { job = BackupJob.Load(path); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    if (auto) { ExitCode = Program.ExitJobMissing; Close(); return; }
                    MessageBox.Show(this, F("Auftrag_NichtLesen", path, ex.Message), AppInfo.Name,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            LoadJob(path, job);
            if (startNow) StartOrCancel();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyTheme();   // vor dem ersten Anzeigen, damit nichts hell aufblitzt
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;   // statisches Ereignis
            base.Dispose(disposing);
        }

        // ------------------------------------------------------------------ Darstellung

        private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (IsDisposed || !IsHandleCreated) return;
            switch (e.Category)
            {
                case UserPreferenceCategory.General:        // heller/dunkler App-Modus
                case UserPreferenceCategory.VisualStyle:
                case UserPreferenceCategory.Color:          // Kontrastdesign, Systemfarben
                case UserPreferenceCategory.Accessibility:
                    BeginInvoke((Action)ApplyTheme);
                    break;
            }
        }

        private void ApplyTheme()
        {
            palette = ThemeHelper.Resolve(themeMode);
            Palette p = palette;
            SuspendLayout();

            if (IsHandleCreated) ThemeHelper.SetTitleBar(Handle, p.IsDark);
            BackColor = p.Back;
            ForeColor = p.Text;
            root.BackColor = p.Back;

            // Menüzeile; im Windows-Kontrastdesign gelten dessen Farben, die Auswahl ist dann gesperrt
            menu.Renderer = p.IsHighContrast ? (ToolStripRenderer)new ToolStripSystemRenderer() : new ThemedMenuRenderer(p);
            menu.BackColor = p.Back;
            foreach (ToolStripMenuItem item in new[] { mnuSystem, mnuLight, mnuDark })
            {
                item.Checked = (ThemeMode)item.Tag == themeMode;
                item.Enabled = !p.IsHighContrast;
                item.ToolTipText = p.IsHighContrast ? T("Kontrast_Hinweis") : null;
            }

            header.Palette = p;
            listCard.Palette = p;
            settingsCard.Palette = p;
            dropZone.Palette = p;
            progress.Palette = p;

            // Texte auf den Karten
            foreach (Label l in new[] { lblListTitle, lblTarget, lblSub, lblMode, lblOptions, lblLimit, lblRetries, lblParallel })
            {
                l.ForeColor = p.Text;
                l.BackColor = p.Card;
            }
            foreach (Label l in new[] { lblCount, lblSubHint, lblLimitHint, lblRetriesHint, lblParallelHint, lblExample })
            {
                l.ForeColor = p.SubtleText;
                l.BackColor = p.Card;
            }
            lblStatus.ForeColor = p.Text;
            lblStatus.BackColor = p.Back;
            lblFile.ForeColor = p.SubtleText;
            lblFile.BackColor = p.Back;

            list.BackColor = p.Card;
            list.ForeColor = p.Text;
            if (list.IsHandleCreated) ThemeHelper.SetControlTheme(list.Handle, p.IsDark);

            foreach (Button b in new[] { btnAddFolder, btnAddFiles, btnRemove, btnTarget, btnLog, btnStart })
                StyleButton(b, (bool)b.Tag);

            foreach (ButtonBase c in new ButtonBase[] { rbChanged, rbAll, chkDrive, chkArchive, chkFolderTime })
            {
                c.FlatStyle = p.IsDark ? FlatStyle.Flat : FlatStyle.Standard;
                c.ForeColor = p.Text;
                c.BackColor = p.Card;
            }

            foreach (Control c in new Control[] { txtTarget, txtSub, numLimit, numRetries, numParallel })
            {
                c.BackColor = p.InputBack;
                c.ForeColor = p.Text;
            }

            ResumeLayout();
            Invalidate(true);
        }

        /// <summary>Flache Knöpfe in den Farben der Palette; der Hauptknopf ist mit der Akzentfarbe gefüllt.</summary>
        private void StyleButton(Button b, bool primary)
        {
            Palette p = palette;
            if (p.IsHighContrast)
            {
                b.FlatStyle = FlatStyle.Standard;
                b.UseVisualStyleBackColor = true;
                b.ForeColor = SystemColors.ControlText;
                return;
            }
            b.FlatStyle = FlatStyle.Flat;
            b.UseVisualStyleBackColor = false;
            if (primary)
            {
                b.BackColor = b.Enabled ? p.Accent : p.DisabledBack;
                b.ForeColor = b.Enabled ? p.AccentText : p.SubtleText;
                b.FlatAppearance.BorderSize = 0;
                b.FlatAppearance.MouseOverBackColor = p.AccentHover;
                b.FlatAppearance.MouseDownBackColor = p.AccentPressed;
            }
            else
            {
                b.BackColor = b.Enabled ? p.ControlBack : p.DisabledBack;
                b.ForeColor = p.Text;
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = p.ControlBorder;
                b.FlatAppearance.MouseOverBackColor = p.ControlHover;
                b.FlatAppearance.MouseDownBackColor = p.ControlBorder;
            }
        }

        private void OnDrawColumnHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            Graphics g = e.Graphics;
            using (var back = new SolidBrush(palette.ListHeaderBack))
            using (var line = new Pen(palette.CardBorder))
            {
                g.FillRectangle(back, e.Bounds);
                g.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                if (e.ColumnIndex < list.Columns.Count - 1)
                    g.DrawLine(line, e.Bounds.Right - 1, e.Bounds.Top + S(6), e.Bounds.Right - 1, e.Bounds.Bottom - S(6));
            }
            var r = new Rectangle(e.Bounds.X + textPad, e.Bounds.Y, e.Bounds.Width - 2 * textPad, e.Bounds.Height);
            using (var bold = new Font(list.Font, FontStyle.Bold))
                TextRenderer.DrawText(g, e.Header.Text, bold, r, palette.SubtleText,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void OnDrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            Graphics g = e.Graphics;
            Palette p = palette;
            ListViewItem item = e.Item;
            var entry = (Entry)item.Tag;
            bool selected = item.Selected;

            Color back = selected ? p.Selection : (e.ItemIndex % 2 == 1 ? p.AltRow : p.Card);
            using (var b = new SolidBrush(back)) g.FillRectangle(b, e.Bounds);

            // Auswahl zusätzlich mit Akzentbalken links kennzeichnen (nicht nur über die Farbe)
            if (selected && e.ColumnIndex == 0)
                using (var b = new SolidBrush(p.Accent)) g.FillRectangle(b, e.Bounds.X, e.Bounds.Y + S(4), S(3), e.Bounds.Height - S(8));

            var r = new Rectangle(e.Bounds.X + textPad, e.Bounds.Y, e.Bounds.Width - 2 * textPad, e.Bounds.Height);
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            Color fore = p.Text;

            switch (e.ColumnIndex)
            {
                case 0:
                    flags |= TextFormatFlags.PathEllipsis;
                    break;
                case 1:
                    fore = p.SubtleText;
                    flags |= TextFormatFlags.EndEllipsis;
                    break;
                default:
                    fore = p.StatusColor(entry.Kind);
                    flags |= TextFormatFlags.EndEllipsis;
                    if (e.SubItem.Text.Length > 0)
                    {
                        int dot = S(9);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        using (var b = new SolidBrush(selected && p.IsHighContrast ? p.SelectionText : fore))
                            g.FillEllipse(b, r.X, e.Bounds.Y + (e.Bounds.Height - dot) / 2, dot, dot);
                        r.X += dot + S(8);
                        r.Width -= dot + S(8);
                    }
                    break;
            }
            if (selected && p.IsHighContrast) fore = p.SelectionText;
            TextRenderer.DrawText(g, e.SubItem.Text, list.Font, r, fore, flags);

            // Tastaturfokus sichtbar machen
            if (e.ColumnIndex == list.Columns.Count - 1 && item.Focused && list.Focused)
            {
                Rectangle row = item.Bounds;
                row.Inflate(-1, -1);
                ControlPaint.DrawFocusRectangle(g, row, p.Text, back);
            }
        }

        /// <summary>Letzte Spalte füllt die Restbreite, damit rechts kein ungestalteter Kopfbereich bleibt.</summary>
        private void FitLastColumn()
        {
            if (list.Columns.Count < 3) return;
            int rest = list.ClientSize.Width - list.Columns[0].Width - list.Columns[1].Width;
            list.Columns[2].Width = Math.Max(S(180), rest);
        }

        // ------------------------------------------------------------------ Auftrag laden/speichern

        private void LoadJob(string path, BackupJob job)
        {
            loading = true;
            try
            {
                jobPath = path;
                list.BeginUpdate();
                list.Items.Clear();
                foreach (BackupSource s in job.Sources) AddSourceItem(s);
                list.EndUpdate();
                txtTarget.Text = job.Target;
                txtSub.Text = job.SubFolder;
                rbAll.Checked = job.Mode == CopyMode.Alle;
                rbChanged.Checked = job.Mode == CopyMode.NurGeaenderte;
                chkDrive.Checked = job.DriveFolders;
                chkArchive.Checked = job.UseArchiveBit;
                chkFolderTime.Checked = job.KeepFolderTimes;
                numLimit.Value = Math.Max(numLimit.Minimum, Math.Min(numLimit.Maximum, job.ErrorLimit));
                numRetries.Value = Math.Max(numRetries.Minimum, Math.Min(numRetries.Maximum, job.Retries));
                numParallel.Value = Math.Max(numParallel.Minimum, Math.Min(numParallel.Maximum, job.Parallel));
                dirty = false;
                lastLog = null;
                progress.Value = 0;
                statusText = fileText = null;
                lblStatus.Text = "";
                lblFile.Text = "";
                toolTip.SetToolTip(lblFile, "");
            }
            finally { loading = false; }
            // beim nächsten Start ohne Parameter wieder diesen Auftrag öffnen (nicht bei Läufen der Aufgabenplanung)
            if (!auto && path != null && File.Exists(path)) Settings.SaveLastJob(path);
            UpdateTitle();
            UpdateExample();
            UpdateUi();
        }

        private BackupJob ReadJob()
        {
            var job = new BackupJob
            {
                Target = txtTarget.Text.Trim(),
                SubFolder = txtSub.Text.Trim().Trim('\\', '/'),
                Mode = rbAll.Checked ? CopyMode.Alle : CopyMode.NurGeaenderte,
                DriveFolders = chkDrive.Checked,
                UseArchiveBit = chkArchive.Checked,
                KeepFolderTimes = chkFolderTime.Checked,
                ErrorLimit = (int)numLimit.Value,
                Retries = (int)numRetries.Value,
                Parallel = (int)numParallel.Value,
            };
            foreach (ListViewItem i in list.Items) job.Sources.Add(((Entry)i.Tag).Source);
            return job;
        }

        private void OpenJob()
        {
            if (Running || !ConfirmDiscard()) return;
            using (var dlg = new OpenFileDialog
            {
                Title = T("Dialog_Oeffnen"),
                Filter = T("Auftrag_Filter"),
                InitialDirectory = jobPath != null ? Path.GetDirectoryName(jobPath) : AppInfo.DataFolder,
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try { LoadJob(dlg.FileName, BackupJob.Load(dlg.FileName)); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    MessageBox.Show(this, F("Auftrag_NichtLesen", Path.GetFileName(dlg.FileName), ex.Message), AppInfo.Name,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        /// <summary>Speichert den Auftrag; true bei Erfolg.</summary>
        private bool SaveJob(bool askForName)
        {
            string path = jobPath;
            if (askForName || path == null)
            {
                Directory.CreateDirectory(AppInfo.DataFolder);
                using (var dlg = new SaveFileDialog
                {
                    Title = T("Dialog_Speichern"),
                    Filter = T("Auftrag_FilterSpeichern"),
                    DefaultExt = "bu",
                    InitialDirectory = path != null ? Path.GetDirectoryName(path) : AppInfo.DataFolder,
                    FileName = path != null ? Path.GetFileName(path) : T("Datei_Vorschlag"),
                })
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return false;
                    path = dlg.FileName;
                }
            }
            try
            {
                ReadJob().Save(path);
                jobPath = path;
                dirty = false;
                if (!auto) Settings.SaveLastJob(path);
                UpdateTitle();
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(this, F("Auftrag_NichtSpeichern", ex.Message), AppInfo.Name,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        /// <summary>Fragt bei ungespeicherten Änderungen nach; false = Vorgang abbrechen.</summary>
        private bool ConfirmDiscard()
        {
            if (!dirty) return true;
            DialogResult r = MessageBox.Show(this, F("Frage_Aenderungen", JobName), AppInfo.Name,
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Cancel) return false;
            return r == DialogResult.No || SaveJob(false);
        }

        private string JobName => jobPath != null ? Path.GetFileName(jobPath) : T("Auftrag_Neu");

        private void MarkDirty()
        {
            if (loading || dirty) return;
            dirty = true;
            UpdateTitle();
        }

        private void UpdateTitle()
        {
            string name = dirty ? F("Auftrag_Geaendert", JobName) : JobName;
            Text = $"{name} – {AppInfo.Name}";
            header.Subtitle = F("Kopf_Untertitel", name);
            header.AccessibleName = F("Kopf_Name", AppInfo.Name, name);
            header.Invalidate();
        }

        /// <summary>Zeigt an einem Beispiel, wohin gesichert wird.</summary>
        private void UpdateExample()
        {
            BackupJob job = ReadJob();
            string text = "";
            if (job.Target.Length > 0)
            {
                string sample = job.Sources.Count > 0 ? job.Sources[0].Path : T("Beispiel_Quelle");
                try { text = F("Beispiel", sample, job.MapToTarget(sample)); }
                catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
                {
                    text = T("Beispiel_Ungueltig");
                }
            }
            lblExample.Text = text;
            lblExample.AccessibleName = text;
            toolTip.SetToolTip(lblExample, text);   // vollständiger Text, falls gekürzt
        }

        // ------------------------------------------------------------------ Quellen

        private void ChooseFolder()
        {
            if (Running) return;
            using (var dlg = new FolderBrowserDialog { Description = T("Dialog_Quellordner"), ShowNewFolderButton = false })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK) AddPaths(new[] { dlg.SelectedPath });
            }
        }

        private void ChooseFiles()
        {
            if (Running) return;
            using (var dlg = new OpenFileDialog { Title = T("Dialog_Quelldateien"), Filter = T("Alle_Dateien"), Multiselect = true })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK) AddPaths(dlg.FileNames);
            }
        }

        private void OnDragEnter(object sender, DragEventArgs e)
        {
            bool ok = !Running && e.Data.GetDataPresent(DataFormats.FileDrop);
            e.Effect = ok ? DragDropEffects.Copy : DragDropEffects.None;
            if (sender == dropZone) dropZone.IsDragTarget = ok;
        }

        private void OnDragDrop(object sender, DragEventArgs e)
        {
            dropZone.IsDragTarget = false;
            if (e.Data.GetData(DataFormats.FileDrop) is string[] paths) AddPaths(paths);
        }

        private void AddPaths(IEnumerable<string> paths)
        {
            if (Running) return;
            var existing = new HashSet<BackupSource>(list.Items.Cast<ListViewItem>().Select(i => ((Entry)i.Tag).Source));
            int added = 0;
            list.BeginUpdate();
            foreach (string p in paths)
            {
                bool folder = Directory.Exists(p);
                if (!folder && !File.Exists(p)) continue;
                var src = new BackupSource(Path.GetFullPath(p), folder);
                if (!existing.Add(src)) continue;
                AddSourceItem(src).Selected = false;
                added++;
            }
            list.EndUpdate();
            if (added > 0) { MarkDirty(); UpdateExample(); }
            UpdateUi();
            SetStatus(() => added == 0 ? T("Status_KeineNeuen")
                : added == 1 ? T("Status_EineHinzu") : F("Status_Hinzu", added), announce: true);
        }

        private ListViewItem AddSourceItem(BackupSource src)
        {
            var entry = new Entry(src);
            var item = new ListViewItem(src.Path) { Tag = entry, ToolTipText = src.Path };
            item.SubItems.Add(entry.Art);
            item.SubItems.Add("");
            list.Items.Add(item);
            return item;
        }

        private void RemoveSelected()
        {
            if (Running || list.SelectedItems.Count == 0) return;
            int n = list.SelectedItems.Count;
            // gesammelt entfernen: erst danach neu zeichnen
            list.BeginUpdate();
            try
            {
                foreach (ListViewItem item in list.SelectedItems.Cast<ListViewItem>().ToList()) list.Items.Remove(item);
            }
            finally { list.EndUpdate(); }
            MarkDirty();
            UpdateExample();
            UpdateUi();
            SetStatus(() => n == 1 ? T("Status_EineEntfernt") : F("Status_Entfernt", n), announce: true);
        }

        private void SetResult(ListViewItem item, Func<string> result, StatusKind kind)
        {
            var entry = (Entry)item.Tag;
            entry.Kind = kind;
            entry.Result = result;
            string text = result();
            item.SubItems[2].Text = text;
            item.ToolTipText = item.Text + (text.Length > 0 ? " – " + text : "");
            list.Invalidate(item.Bounds);
        }

        private void UpdateUi()
        {
            int n = list.Items.Count;
            bool empty = n == 0;
            dropZone.Visible = empty;
            list.Visible = !empty;
            lblCount.Text = empty ? "" : (n == 1 ? T("Ein_Eintrag") : F("Anzahl_Eintraege", n));
            btnRemove.Enabled = !Running && list.SelectedItems.Count > 0;
            btnStart.Enabled = Running ? !cts.IsCancellationRequested : !empty;
            btnLog.Enabled = !Running && lastLog != null;
            if (!Running && string.IsNullOrEmpty(lblStatus.Text))
                SetStatus(() => T(list.Items.Count == 0 ? "Status_BereitLeer" : "Status_Bereit"), announce: false);
            if (!empty) FitLastColumn();
        }

        /// <summary>Statuszeile setzen; wichtige Meldungen werden zusätzlich Screenreadern angesagt.</summary>
        private void SetStatus(Func<string> source, bool announce)
        {
            statusText = source;
            string text = source();
            lblStatus.Text = text;
            if (announce && lblStatus.IsHandleCreated)
            {
                try
                {
                    lblStatus.AccessibilityObject.RaiseAutomationNotification(
                        AutomationNotificationKind.Other, AutomationNotificationProcessing.ImportantMostRecent, text);
                }
                catch (Exception) { /* ältere Windows-Versionen ohne UIA-Benachrichtigungen */ }
            }
        }

        private void SetEditable(bool on)
        {
            foreach (Control c in new Control[] { btnAddFolder, btnAddFiles, txtTarget, btnTarget, txtSub,
                         rbChanged, rbAll, chkDrive, chkArchive, chkFolderTime, numLimit, numRetries, numParallel })
                c.Enabled = on;
            foreach (ToolStripMenuItem m in new ToolStripMenuItem[] { mnuNew, mnuOpen, mnuSave, mnuSaveAs, mnuShortcut, mnuLanguage })
                m.Enabled = on;   // während eines Laufs bleibt auch die Sprache
            dropZone.Enabled = on;
            list.AllowDrop = on;
            btnStart.Text = T(on ? "Knopf_Starten" : "Knopf_Abbrechen");
            btnStart.AccessibleName = T(on ? "Name_Starten" : "Name_Abbrechen");
            UpdateUi();
        }

        // ------------------------------------------------------------------ Backup

        private async void StartOrCancel()
        {
            if (Running)
            {
                cts.Cancel();
                btnStart.Enabled = false;
                SetStatus(() => T("Status_Abbruch"), announce: true);
                return;
            }

            BackupJob job = ReadJob();
            string problem = job.Sources.Count == 0 ? T("Frage_Quelle")
                : job.Target.Length == 0 ? T("Frage_Ziel")
                : null;
            if (problem != null)
            {
                if (auto) { ExitCode = Program.ExitJobMissing; Close(); return; }
                MessageBox.Show(this, problem, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            // Geänderten Auftrag vor dem Lauf sichern (wie HS-Backup 1.x); neue Aufträge bleiben ungespeichert
            if (dirty && jobPath != null && !SaveJob(false)) return;

            foreach (ListViewItem i in list.Items) SetResult(i, () => T("Status_Wartet"), StatusKind.Ready);
            cts = new CancellationTokenSource();
            SetEditable(false);
            progress.Maximum = 1000;
            progress.Value = 0;
            fileText = null;
            lblFile.Text = "";
            toolTip.SetToolTip(lblFile, "");
            SetStatus(() => T("Status_Zaehlt"), announce: true);

            int currentSource = -1;
            var reporter = new Progress<BackupProgress>(p =>
            {
                if (!Running) return;
                if (p.Phase == BackupPhase.Zaehlen)
                {
                    lblStatus.Text = F("Fortschritt_Zaehlen", BackupLog.N(p.Total));
                    return;
                }
                if (p.Phase == BackupPhase.Ordnerzeit)
                {
                    lblStatus.Text = F("Fortschritt_Ordnerzeit", BackupLog.N(p.FoldersDone), BackupLog.N(p.FoldersTotal));
                    lblFile.Text = p.CurrentFile;
                    return;
                }
                if (p.Phase != BackupPhase.Kopieren) return;
                if (p.SourceIndex != currentSource && p.SourceIndex < list.Items.Count)
                {
                    currentSource = p.SourceIndex;
                    SetResult(list.Items[currentSource], () => T("Status_Gesichert"), StatusKind.Busy);
                    list.Items[currentSource].EnsureVisible();
                }
                lblStatus.Text = F("Fortschritt_Kopieren", BackupLog.N(p.Checked), BackupLog.N(p.Total), BackupLog.N(p.Copied), BackupLog.N(p.Errors));
                lblFile.Text = p.CurrentFile;
                progress.Value = p.Total > 0 ? (int)Math.Min(1000, p.Checked * 1000 / p.Total) : 0;
            });

            BackupResult result;
            CancellationToken token = cts.Token;
            try
            {
                result = await Task.Run(() => BackupEngine.Run(job, reporter, token));
            }
            finally
            {
                cts.Dispose();
                cts = null;
            }

            lastLog = BackupLog.Write(jobPath, job, result);
            ShowResult(result);
            SetEditable(true);
            ExitCode = result.FatalError != null ? 1 : result.ExitCode;

            if (auto || closeWhenDone) { Close(); return; }
            if (result.FatalError != null)
                MessageBox.Show(this, result.FatalError, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void ShowResult(BackupResult r)
        {
            for (int i = 0; i < r.Sources.Count && i < list.Items.Count; i++)
            {
                SourceResult s = r.Sources[i];
                if (!s.Done && s.Checked == 0 && s.Errors == 0)
                {
                    string state = r.FatalError != null ? "Zeile_NichtAusgefuehrt" : "Zeile_NichtBearbeitet";
                    SetResult(list.Items[i], () => T(state), StatusKind.Canceled);
                    continue;
                }
                SetResult(list.Items[i], () =>
                {
                    string text = F("Zeile_Kopiert", BackupLog.N(s.Copied), BackupLog.N(s.Checked));
                    if (s.Errors > 0) text += F("Zeile_Fehler", BackupLog.N(s.Errors));
                    if (!s.Done) text += T("Zeile_Abgebrochen");
                    return text;
                }, s.Errors > 0 ? StatusKind.Error : s.Done ? StatusKind.Ok : StatusKind.Canceled);
            }
            progress.Value = r.Success ? 1000 : progress.Value;
            string log = lastLog;
            fileText = () => T(log != null ? "Protokoll_Gespeichert" : "Protokoll_Fehlt");
            lblFile.Text = fileText();
            toolTip.SetToolTip(lblFile, lastLog ?? "");
            SetStatus(() => r.ErrorCount > 0 ? F("Details_Protokoll", BackupLog.Summary(r)) : BackupLog.Summary(r), announce: true);
        }

        // ------------------------------------------------------------------ Verknüpfung, Über

        /// <summary>Legt auf dem Desktop eine Verknüpfung an, die diesen Auftrag sofort ausführt.</summary>
        private void CreateDesktopShortcut()
        {
            if ((jobPath == null || dirty) && !SaveJob(false)) return;
            string exe = Assembly.GetExecutingAssembly().Location;
            string name = $"{AppInfo.Name} – {Path.GetFileNameWithoutExtension(jobPath)}.lnk";
            string lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), name);
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                dynamic shell = Activator.CreateInstance(shellType);
                dynamic link = shell.CreateShortcut(lnk);
                link.TargetPath = exe;
                link.Arguments = $"\"{jobPath}\"";
                link.WorkingDirectory = Path.GetDirectoryName(exe);
                link.IconLocation = exe + ",0";
                link.Description = F("Verknuepfung_Info", Path.GetFileName(jobPath));
                link.Save();
                SetStatus(() => F("Verknuepfung_Erstellt", name), announce: true);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, F("Verknuepfung_Fehler", ex.Message), AppInfo.Name,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ShowAbout()
        {
            string text = F("Ueber_Text", AppInfo.Name, AppInfo.Version, AppInfo.Copyright, AppInfo.Website);
            if (MessageBox.Show(this, text, F("Ueber_Titel", AppInfo.Name), MessageBoxButtons.YesNo, MessageBoxIcon.Information,
                    MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                OpenWebsite();
        }

        /// <summary>Öffnet hubesoft.de im Standardbrowser.</summary>
        private void OpenWebsite()
        {
            try { Process.Start(AppInfo.Website); }
            catch (Exception ex)
            {
                MessageBox.Show(this, F("Fehler_Browser", ex.Message, AppInfo.Website),
                    AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
