using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.Automation;
using Microsoft.Win32;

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
        private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

        /// <summary>Ein Listeneintrag: Quelle und Ergebnis des letzten Laufs.</summary>
        private sealed class Entry
        {
            public Entry(BackupSource source) { Source = source; }
            public BackupSource Source { get; }
            public StatusKind Kind { get; set; } = StatusKind.Ready;
        }

        // „&“ markiert das Tastenkürzel (Alt + Buchstabe); jedes Kürzel nur einmal vergeben.
        // Vergeben: D A H (Menü) · O T E (Quellen) · Z S N G L B I U F W K (Ziel/Optionen) · P R C (Aktionsleiste)
        private const string StartText = "Backup sta&rten";
        private const string CancelText = "Abbre&chen";

        private readonly string startJobPath;
        private readonly bool startNow;
        private readonly bool auto;

        // Menü
        private readonly MenuStrip menu = new MenuStrip();
        private readonly ToolStripMenuItem mnuFile = new ToolStripMenuItem("&Datei");
        private readonly ToolStripMenuItem mnuNew = new ToolStripMenuItem("&Neu") { ShortcutKeys = Keys.Control | Keys.N };
        private readonly ToolStripMenuItem mnuOpen = new ToolStripMenuItem("Ö&ffnen …") { ShortcutKeys = Keys.Control | Keys.O };
        private readonly ToolStripMenuItem mnuSave = new ToolStripMenuItem("&Speichern") { ShortcutKeys = Keys.Control | Keys.S };
        private readonly ToolStripMenuItem mnuSaveAs = new ToolStripMenuItem("Speichern &unter …");
        private readonly ToolStripMenuItem mnuShortcut = new ToolStripMenuItem("&Verknüpfung auf dem Desktop erstellen …");
        private readonly ToolStripMenuItem mnuLogFolder = new ToolStripMenuItem("&Protokollordner öffnen");
        private readonly ToolStripMenuItem mnuExit = new ToolStripMenuItem("&Beenden");
        private readonly ToolStripMenuItem mnuTheme = new ToolStripMenuItem("D&arstellung");
        private readonly ToolStripMenuItem mnuSystem = new ToolStripMenuItem("&System (wie Windows)") { Tag = ThemeMode.System };
        private readonly ToolStripMenuItem mnuLight = new ToolStripMenuItem("&Hell") { Tag = ThemeMode.Hell };
        private readonly ToolStripMenuItem mnuDark = new ToolStripMenuItem("D&unkel") { Tag = ThemeMode.Dunkel };
        private readonly ToolStripMenuItem mnuHelp = new ToolStripMenuItem("&Hilfe");
        private readonly ToolStripMenuItem mnuCmdLine = new ToolStripMenuItem("&Kommandozeile und Aufgabenplanung …");
        private readonly ToolStripMenuItem mnuWebsite = new ToolStripMenuItem("HubeSoft im &Web (hubesoft.de)");
        private readonly ToolStripMenuItem mnuAbout = new ToolStripMenuItem("Ü&ber HS-Backup …");

        // Kopf und Layout
        private readonly HeaderBanner header = new HeaderBanner();
        private readonly TableLayoutPanel root = new TableLayoutPanel();
        private readonly CardPanel listCard = new CardPanel();
        private readonly CardTable settingsCard = new CardTable();

        // Karte „Quellen“
        private readonly Label lblListTitle = new Label { Text = "Quellen", AutoSize = true, UseMnemonic = false };
        private readonly Label lblCount = new Label { AutoSize = true, UseMnemonic = false };
        private readonly Button btnAddFolder = new Button { Text = "&Ordner hinzufügen …" };
        private readonly Button btnAddFiles = new Button { Text = "Da&teien hinzufügen …" };
        private readonly Button btnRemove = new Button { Text = "Markierte &entfernen" };
        private readonly SmoothListView list = new SmoothListView();
        private readonly DropZone dropZone = new DropZone();

        // Karte „Ziel und Optionen“
        private readonly Label lblTarget = new Label { Text = "&Zielordner:", AutoSize = true };
        private readonly TextBox txtTarget = new TextBox { BorderStyle = BorderStyle.FixedSingle };
        private readonly Button btnTarget = new Button { Text = "Durch&suchen …" };
        private readonly Label lblSub = new Label { Text = "Sicheru&ngsordner im Ziel:", AutoSize = true };
        private readonly TextBox txtSub = new TextBox { BorderStyle = BorderStyle.FixedSingle };
        private readonly Label lblSubHint = new Label { Text = "Ordner im Ziel, in dem die Sicherung abgelegt wird (optional)", AutoSize = true, UseMnemonic = false };
        private readonly Label lblMode = new Label { Text = "Kopieren:", AutoSize = true };
        private readonly RadioButton rbChanged = new RadioButton { Text = "nur &geänderte und neue Dateien", AutoSize = true, Checked = true };
        private readonly RadioButton rbAll = new RadioButton { Text = "a&lle Dateien", AutoSize = true };
        private readonly Label lblOptions = new Label { Text = "Optionen:", AutoSize = true };
        private readonly CheckBox chkDrive = new CheckBox { Text = "Laufwerks&buchstaben als Ordner (Disk_C)", AutoSize = true };
        private readonly CheckBox chkArchive = new CheckBox { Text = "Arch&ivbit auswerten und danach zurücksetzen", AutoSize = true };
        private readonly CheckBox chkFolderTime = new CheckBox { Text = "Datum der Ordner (erstellt, geändert) a&us der Quelle übernehmen", AutoSize = true, Checked = true };
        private readonly Label lblLimit = new Label { Text = "&Fehlergrenze:", AutoSize = true };
        private readonly NumericUpDown numLimit = new NumericUpDown { Minimum = 1, Maximum = 1000000, Value = BackupJob.DefaultErrorLimit, ThousandsSeparator = true };
        private readonly Label lblLimitHint = new Label { Text = "Fehler – danach wird das Backup abgebrochen", AutoSize = true, UseMnemonic = false };
        private readonly Label lblRetries = new Label { Text = "&Wiederholungen bei Fehlern:", AutoSize = true };
        private readonly NumericUpDown numRetries = new NumericUpDown { Minimum = 0, Maximum = BackupJob.MaxRetries, Value = BackupJob.DefaultRetries };
        private readonly Label lblParallel = new Label { Text = "Gleichzeitige &Kopien:", AutoSize = true };
        private readonly NumericUpDown numParallel = new NumericUpDown { Minimum = 1, Maximum = BackupJob.MaxParallel, Value = BackupJob.DefaultParallel };
        private readonly Label lblParallelHint = new Label { Text = "Dateien gleichzeitig (1 für klassische Festplatten, mehr für SSD und Netzlaufwerke)", AutoSize = true, UseMnemonic = false };
        private readonly Label lblRetriesHint = new Label { Text = "So oft wird eine Datei nach einem Fehler erneut versucht (0 bis 100)", AutoSize = true, UseMnemonic = false };
        private readonly Label lblExample = new Label { AutoSize = false, AutoEllipsis = true, UseMnemonic = false };
        private readonly ToolTip toolTip = new ToolTip();

        // Aktionsleiste
        private readonly Label lblStatus = new Label { AutoSize = false, AutoEllipsis = true, UseMnemonic = false };
        private readonly Label lblFile = new Label { AutoSize = false, AutoEllipsis = true, UseMnemonic = false };
        private readonly SlimProgressBar progress = new SlimProgressBar();
        private readonly Button btnLog = new Button { Text = "&Protokoll anzeigen" };
        private readonly Button btnStart = new Button { Text = StartText };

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
            menu.Items.AddRange(new ToolStripItem[] { mnuFile, mnuTheme, mnuHelp });
            menu.Font = Font;
            menu.Padding = new Padding(S(8), S(2), 0, S(2));
            menu.AccessibleName = "Menüzeile";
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
            list.Columns.Add("Pfad", S(430));
            list.Columns.Add("Art", S(200));
            list.Columns.Add("Ergebnis", S(240));
            list.AccessibleName = "Quellen";
            list.AccessibleDescription = "Zu sichernde Ordner und Dateien mit dem Ergebnis des letzten Laufs. Entf entfernt markierte Einträge.";

            dropZone.Dock = DockStyle.Fill;
            dropZone.AllowDrop = true;
            dropZone.Radius = S(8);
            dropZone.MainText = "Ordner oder Dateien zum Sichern hierher ziehen";
            dropZone.SubText = "oder hier klicken, um einen Ordner auszuwählen";
            dropZone.MainFont = new Font(Font.FontFamily, Font.SizeInPoints + 3f);
            dropZone.AccessibleName = "Ordner hinzufügen – oder Ordner und Dateien hierher ziehen";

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

            var labels = new[] { lblTarget, lblSub, lblMode, lblOptions, lblLimit, lblRetries, lblParallel };
            int labelWidth = labels.Max(l => TextRenderer.MeasureText(l.Text.Replace("&", ""), Font).Width);
            var placeholder = new Label { AutoSize = true, UseMnemonic = false };   // leere Bezeichnung für die Beispielzeile
            var placeholder2 = new Label { AutoSize = true, UseMnemonic = false };  // leere Bezeichnung für die zweite Optionszeile
            foreach (Label l in labels.Concat(new[] { placeholder, placeholder2 }))
            {
                l.Anchor = AnchorStyles.Left;
                l.MinimumSize = new Size(labelWidth, 0);
                l.Margin = new Padding(0, 0, S(16), 0);
            }

            // Zeile 1: Zielordner
            PrepareButton(btnTarget, false);
            btnTarget.AccessibleName = "Zielordner auswählen";
            txtTarget.AccessibleName = "Zielordner";
            txtTarget.AccessibleDescription = "Laufwerk oder Ordner, in den gesichert wird, z. B. E:\\ oder \\\\Server\\Freigabe";
            txtTarget.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            txtTarget.Margin = new Padding(0, 0, S(8), 0);
            btnTarget.Anchor = AnchorStyles.Left;
            btnTarget.Margin = Padding.Empty;

            // Zeile 2: Sicherungsordner im Ziel (in der .bu-Datei: BackupPfadName)
            txtSub.Width = S(220);
            txtSub.Anchor = AnchorStyles.Left;
            txtSub.Margin = Padding.Empty;
            txtSub.AccessibleName = "Sicherungsordner im Ziel";
            txtSub.AccessibleDescription = lblSubHint.Text;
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
            chkDrive.AccessibleDescription = "Legt im Ziel je Laufwerk einen Ordner an, z. B. Disk_C";
            chkArchive.AccessibleDescription = "Kopiert zusätzlich Dateien mit gesetztem Archivbit und setzt es danach zurück";
            chkFolderTime.Anchor = AnchorStyles.Left;
            chkFolderTime.Margin = Padding.Empty;
            chkFolderTime.AccessibleDescription = "Ordner im Ziel erhalten dieselbe Erstell- und Änderungszeit wie in der Quelle, statt der Zeit der Sicherung";

            // Zeile 5: Fehlergrenze
            numLimit.Width = S(110);
            numLimit.Anchor = AnchorStyles.Left;
            numLimit.Margin = Padding.Empty;
            numLimit.TextAlign = HorizontalAlignment.Right;
            numLimit.AccessibleName = "Fehlergrenze";
            numLimit.AccessibleDescription = lblLimitHint.Text;
            if (numLimit.Controls.Count > 0) numLimit.Controls[0].AccessibleName = "Fehlergrenze erhöhen oder verringern";
            lblLimitHint.Anchor = AnchorStyles.Left;
            lblLimitHint.Margin = new Padding(S(12), 0, 0, 0);

            // Zeile 6: Wiederholungen bei Fehlern
            numRetries.Width = S(110);
            numRetries.Anchor = AnchorStyles.Left;
            numRetries.Margin = Padding.Empty;
            numRetries.TextAlign = HorizontalAlignment.Right;
            numRetries.AccessibleName = "Wiederholungen bei Fehlern";
            numRetries.AccessibleDescription = lblRetriesHint.Text;
            if (numRetries.Controls.Count > 0) numRetries.Controls[0].AccessibleName = "Wiederholungen erhöhen oder verringern";
            lblRetriesHint.Anchor = AnchorStyles.Left;
            lblRetriesHint.Margin = new Padding(S(12), 0, 0, 0);

            // Zeile 7: gleichzeitige Kopien
            numParallel.Width = S(110);
            numParallel.Anchor = AnchorStyles.Left;
            numParallel.Margin = Padding.Empty;
            numParallel.TextAlign = HorizontalAlignment.Right;
            numParallel.AccessibleName = "Gleichzeitige Kopien";
            numParallel.AccessibleDescription = lblParallelHint.Text;
            if (numParallel.Controls.Count > 0) numParallel.Controls[0].AccessibleName = "Gleichzeitige Kopien erhöhen oder verringern";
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
                SettingsRow(2, placeholder2, chkFolderTime),
                SettingsRow(3, lblLimit, numLimit, lblLimitHint),
                SettingsRow(3, lblRetries, numRetries, lblRetriesHint),
                SettingsRow(3, lblParallel, numParallel, lblParallelHint),
                SettingsRow(1, placeholder, lblExample),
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
            lblFile.AccessibleName = "Aktuelle Datei";
            progress.Height = S(8);
            progress.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            progress.Margin = new Padding(S(2), 0, S(24), 0);
            progress.AccessibleName = "Fortschritt des Backups";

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
            b.AutoSizeMode = AutoSizeMode.GrowOnly;
            b.MinimumSize = primary ? new Size(S(210), S(44)) : new Size(0, S(34));
            b.Padding = new Padding(S(10), 0, S(10), 0);
            b.TextAlign = ContentAlignment.MiddleCenter;
            b.Cursor = Cursors.Hand;
            if (primary) b.Font = new Font(Font.FontFamily, Font.SizeInPoints + 1f, FontStyle.Bold);
            b.EnabledChanged += (s, e) => StyleButton(b, primary);
            b.Tag = primary;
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
                using (var dlg = new FolderBrowserDialog { Description = "Zielordner für das Backup wählen", ShowNewFolderButton = true })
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
                MessageBox.Show(this, Program.HelpText, "Kommandozeile und Aufgabenplanung", MessageBoxButtons.OK, MessageBoxIcon.Information);
            mnuWebsite.Click += (s, e) => OpenWebsite();
            mnuAbout.Click += (s, e) => ShowAbout();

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
                    MessageBox.Show(this, $"Der Auftrag „{path}“ kann nicht gelesen werden:\n{ex.Message}", AppInfo.Name,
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
                item.ToolTipText = p.IsHighContrast ? "Das Windows-Kontrastdesign ist aktiv und hat Vorrang." : null;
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
                lblStatus.Text = "";
                lblFile.Text = "";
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
                Title = "Backup-Auftrag öffnen",
                Filter = "Backup-Aufträge (*.bu)|*.bu|Alle Dateien (*.*)|*.*",
                InitialDirectory = jobPath != null ? Path.GetDirectoryName(jobPath) : AppInfo.DataFolder,
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try { LoadJob(dlg.FileName, BackupJob.Load(dlg.FileName)); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    MessageBox.Show(this, $"Der Auftrag kann nicht gelesen werden:\n{ex.Message}", AppInfo.Name,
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
                    Title = "Backup-Auftrag speichern",
                    Filter = "Backup-Aufträge (*.bu)|*.bu",
                    DefaultExt = "bu",
                    InitialDirectory = path != null ? Path.GetDirectoryName(path) : AppInfo.DataFolder,
                    FileName = path != null ? Path.GetFileName(path) : "Auftrag.bu",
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
                MessageBox.Show(this, $"Der Auftrag kann nicht gespeichert werden:\n{ex.Message}", AppInfo.Name,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        /// <summary>Fragt bei ungespeicherten Änderungen nach; false = Vorgang abbrechen.</summary>
        private bool ConfirmDiscard()
        {
            if (!dirty) return true;
            DialogResult r = MessageBox.Show(this, $"Die Änderungen am Auftrag „{JobName}“ speichern?", AppInfo.Name,
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Cancel) return false;
            return r == DialogResult.No || SaveJob(false);
        }

        private string JobName => jobPath != null ? Path.GetFileName(jobPath) : "Neuer Auftrag";

        private void MarkDirty()
        {
            if (loading || dirty) return;
            dirty = true;
            UpdateTitle();
        }

        private void UpdateTitle()
        {
            string name = JobName + (dirty ? " (geändert)" : "");
            Text = $"{name} – {AppInfo.Name}";
            header.Subtitle = "Dateien und Ordner sichern  ·  Auftrag: " + name;
            header.AccessibleName = $"{AppInfo.Name} – Dateien und Ordner sichern. Auftrag: {name}";
            header.Invalidate();
        }

        /// <summary>Zeigt an einem Beispiel, wohin gesichert wird.</summary>
        private void UpdateExample()
        {
            BackupJob job = ReadJob();
            string text = "";
            if (job.Target.Length > 0)
            {
                string sample = job.Sources.Count > 0 ? job.Sources[0].Path : @"C:\Daten";
                try { text = $"Beispiel: {sample}  →  {job.MapToTarget(sample)}"; }
                catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
                {
                    text = "Der Zielordner enthält ungültige Zeichen.";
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
            using (var dlg = new FolderBrowserDialog { Description = "Ordner zum Sichern wählen (samt Unterordnern)", ShowNewFolderButton = false })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK) AddPaths(new[] { dlg.SelectedPath });
            }
        }

        private void ChooseFiles()
        {
            if (Running) return;
            using (var dlg = new OpenFileDialog { Title = "Einzelne Dateien zum Sichern wählen", Filter = "Alle Dateien (*.*)|*.*", Multiselect = true })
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
            SetStatus(added == 0 ? "Keine neuen Quellen – bereits in der Liste."
                : added == 1 ? "1 Quelle hinzugefügt." : $"{added} Quellen hinzugefügt.", announce: true);
        }

        private ListViewItem AddSourceItem(BackupSource src)
        {
            var item = new ListViewItem(src.Path) { Tag = new Entry(src), ToolTipText = src.Path };
            item.SubItems.Add(src.IsFolder ? "Ordner mit Unterordnern" : "einzelne Datei");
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
            SetStatus(n == 1 ? "1 Quelle entfernt." : $"{n} Quellen entfernt.", announce: true);
        }

        private void SetResult(ListViewItem item, string text, StatusKind kind)
        {
            ((Entry)item.Tag).Kind = kind;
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
            lblCount.Text = empty ? "" : (n == 1 ? "1 Eintrag" : $"{n} Einträge");
            btnRemove.Enabled = !Running && list.SelectedItems.Count > 0;
            btnStart.Enabled = Running ? !cts.IsCancellationRequested : !empty;
            btnLog.Enabled = !Running && lastLog != null;
            if (!Running && string.IsNullOrEmpty(lblStatus.Text))
                lblStatus.Text = empty ? "Bereit – bitte Ordner oder Dateien hinzufügen." : "Bereit.";
            if (!empty) FitLastColumn();
        }

        /// <summary>Statuszeile setzen; wichtige Meldungen werden zusätzlich Screenreadern angesagt.</summary>
        private void SetStatus(string text, bool announce)
        {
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
            foreach (ToolStripMenuItem m in new[] { mnuNew, mnuOpen, mnuSave, mnuSaveAs, mnuShortcut })
                m.Enabled = on;
            dropZone.Enabled = on;
            list.AllowDrop = on;
            btnStart.Text = on ? StartText : CancelText;
            btnStart.AccessibleName = on ? "Backup starten" : "Backup abbrechen";
            UpdateUi();
        }

        // ------------------------------------------------------------------ Backup

        private async void StartOrCancel()
        {
            if (Running)
            {
                cts.Cancel();
                btnStart.Enabled = false;
                SetStatus("Wird abgebrochen …", announce: true);
                return;
            }

            BackupJob job = ReadJob();
            string problem = job.Sources.Count == 0 ? "Bitte mindestens einen Ordner oder eine Datei als Quelle hinzufügen."
                : job.Target.Length == 0 ? "Bitte einen Zielordner angeben."
                : null;
            if (problem != null)
            {
                if (auto) { ExitCode = Program.ExitJobMissing; Close(); return; }
                MessageBox.Show(this, problem, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            // Geänderten Auftrag vor dem Lauf sichern (wie HS-Backup 1.x); neue Aufträge bleiben ungespeichert
            if (dirty && jobPath != null && !SaveJob(false)) return;

            foreach (ListViewItem i in list.Items) SetResult(i, "wartet", StatusKind.Ready);
            cts = new CancellationTokenSource();
            SetEditable(false);
            progress.Maximum = 1000;
            progress.Value = 0;
            lblFile.Text = "";
            SetStatus("Backup läuft – Dateien werden gezählt …", announce: true);

            int currentSource = -1;
            var reporter = new Progress<BackupProgress>(p =>
            {
                if (!Running) return;
                if (p.Phase == BackupPhase.Zaehlen)
                {
                    lblStatus.Text = $"Dateien werden gezählt … {p.Total.ToString("N0", De)}";
                    return;
                }
                if (p.Phase == BackupPhase.Ordnerzeit)
                {
                    lblStatus.Text = $"Datum der Ordner wird übernommen … {p.FoldersDone.ToString("N0", De)} von {p.FoldersTotal.ToString("N0", De)} Ordnern";
                    lblFile.Text = p.CurrentFile;
                    return;
                }
                if (p.Phase != BackupPhase.Kopieren) return;
                if (p.SourceIndex != currentSource && p.SourceIndex < list.Items.Count)
                {
                    currentSource = p.SourceIndex;
                    SetResult(list.Items[currentSource], "wird gesichert …", StatusKind.Busy);
                    list.Items[currentSource].EnsureVisible();
                }
                lblStatus.Text = $"{p.Checked.ToString("N0", De)} von {p.Total.ToString("N0", De)} Dateien geprüft · " +
                                 $"{p.Copied.ToString("N0", De)} kopiert · {p.Errors.ToString("N0", De)} Fehler";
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
                    SetResult(list.Items[i], r.FatalError != null ? "nicht ausgeführt" : "nicht bearbeitet", StatusKind.Canceled);
                    continue;
                }
                string text = $"{s.Copied.ToString("N0", De)} von {s.Checked.ToString("N0", De)} kopiert";
                if (s.Errors > 0) text += $", {s.Errors.ToString("N0", De)} Fehler";
                if (!s.Done) text += " – abgebrochen";
                SetResult(list.Items[i], text, s.Errors > 0 ? StatusKind.Error : s.Done ? StatusKind.Ok : StatusKind.Canceled);
            }
            progress.Value = r.Success ? 1000 : progress.Value;
            lblFile.Text = lastLog != null
                ? "Das Protokoll wurde gespeichert – „Protokoll anzeigen“ öffnet es."
                : "Das Protokoll konnte nicht geschrieben werden.";
            toolTip.SetToolTip(lblFile, lastLog ?? "");
            string summary = BackupLog.Summary(r);
            if (r.ErrorCount > 0) summary += " Details im Protokoll.";
            SetStatus(summary, announce: true);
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
                link.Description = $"Backup-Auftrag {Path.GetFileName(jobPath)} ausführen";
                link.Save();
                SetStatus($"Verknüpfung „{name}“ auf dem Desktop erstellt.", announce: true);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Die Verknüpfung kann nicht erstellt werden:\n{ex.Message}", AppInfo.Name,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ShowAbout()
        {
            string text =
                $"{AppInfo.Name}  Version {AppInfo.Version} (64 Bit)\n" +
                "Sichert Dateien und Ordner anhand von Backup-Aufträgen.\n\n" +
                $"{AppInfo.Copyright}\n" +
                "Lizenztext: siehe LICENSE.txt.\n\n" +
                $"Webseite: {AppInfo.Website}\n\n" +
                "Webseite jetzt im Browser öffnen?";
            if (MessageBox.Show(this, text, "Über " + AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Information,
                    MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                OpenWebsite();
        }

        /// <summary>Öffnet hubesoft.de im Standardbrowser.</summary>
        private void OpenWebsite()
        {
            try { Process.Start(AppInfo.Website); }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Der Browser kann nicht geöffnet werden:\n{ex.Message}\n\nAdresse: {AppInfo.Website}",
                    AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
