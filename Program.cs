using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.VisualBasic.FileIO;

[assembly: AssemblyTitle("Antigravity Chat Migrator")]
[assembly: AssemblyDescription("Portable tool to export, import, and map Antigravity chat history")]
[assembly: AssemblyProduct("Antigravity Chat Migrator")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]

namespace AntigravityChatMigrator
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    public class MainForm : Form
    {
        private TextBox txtBasePath;
        private Button btnBrowsePath;
        private ListView lvConversations;
        private Button btnSelectAll;
        private Button btnDeselectAll;
        private Button btnRefresh;
        private Button btnExport;
        private Button btnDelete;
        private Button btnImport;
        private Button btnOpenBackupFolder;
        private Button btnRestoreIndex;
        private CheckBox chkRebuildIndex;
        private ComboBox cmbOldPath;
        private Button btnScanOldPaths;
        private TextBox txtNewPath;
        private Button btnBrowseNewPath;
        private Button btnCreateMapping;
        private ComboBox cmbDeviceFilter;
        private ComboBox cmbSourceFilter;
        private TextBox txtSearch;
        private Label lblStatus;
        private ProgressBar progressBar;

        private Dictionary<string, string> deviceOrigins = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, string> syncHashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, string> sourceCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private int sortColumn = 3; // Default sort: Last Modified
        private SortOrder sortOrder = SortOrder.Descending;

        public MainForm()
        {
            Text = "Antigravity Chat Migrator v2.0 (Portable)";
            Size = new Size(860, 600);
            MinimumSize = new Size(720, 480);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);

            InitializeUI();
            LoadDefaultPath();
            RefreshConversations();
        }

        private void InitializeUI()
        {
            var topPanel = new Panel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(12, 10, 12, 6) };
            var lblPath = new Label { Text = "Antigravity Folder:", AutoSize = true, Left = 12, Top = 16 };
            txtBasePath = new TextBox { Left = 135, Top = 13, Width = 600, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            btnBrowsePath = new Button { Text = "Browse...", Left = 745, Top = 12, Width = 85, Height = 26, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            btnBrowsePath.Click += (s, e) => BrowseBasePath();
            topPanel.Controls.AddRange(new Control[] { lblPath, txtBasePath, btnBrowsePath });

            var tabControl = new TabControl { Dock = DockStyle.Fill, Padding = new Point(12, 6) };

            // --- Export Tab ---
            var tabExport = new TabPage("Export Chats") { Padding = new Padding(10) };
            var filterPanel = new Panel { Dock = DockStyle.Top, Height = 36 };
            var lblFilter = new Label { Text = "Device:", AutoSize = true, Left = 0, Top = 7 };
            cmbDeviceFilter = new ComboBox { Left = 50, Top = 3, Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbDeviceFilter.SelectedIndexChanged += (s, e) => PopulateListView();

            var lblSource = new Label { Text = "Source:", AutoSize = true, Left = 210, Top = 7 };
            cmbSourceFilter = new ComboBox { Left = 262, Top = 3, Width = 125, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbSourceFilter.Items.AddRange(new object[] { "All Sources", "IDE", "Agentic App" });
            cmbSourceFilter.SelectedIndex = 0;
            cmbSourceFilter.SelectedIndexChanged += (s, e) => PopulateListView();

            var lblSearch = new Label { Text = "Search:", AutoSize = true, Left = 400, Top = 7 };
            txtSearch = new TextBox { Left = 454, Top = 4, Width = 240 };
            txtSearch.TextChanged += (s, e) => PopulateListView();

            filterPanel.Controls.AddRange(new Control[] { lblFilter, cmbDeviceFilter, lblSource, cmbSourceFilter, lblSearch, txtSearch });

            lvConversations = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                CheckBoxes = true,
                FullRowSelect = true,
                GridLines = true
            };
            lvConversations.Columns.Add("Title", 220);
            lvConversations.Columns.Add("Source", 95);
            lvConversations.Columns.Add("Origin Device", 115);
            lvConversations.Columns.Add("Last Modified", 130);
            lvConversations.Columns.Add("Size (MB)", 75, HorizontalAlignment.Right);
            lvConversations.Columns.Add("Conversation UUID", 210);
            lvConversations.ColumnClick += LvConversations_ColumnClick;

            var exportBottom = new Panel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(0, 8, 0, 0) };
            btnSelectAll = new Button { Text = "Select All", Left = 0, Top = 8, Width = 85, Height = 30 };
            btnDeselectAll = new Button { Text = "Deselect All", Left = 91, Top = 8, Width = 90, Height = 30 };
            btnRefresh = new Button { Text = "Refresh", Left = 187, Top = 8, Width = 80, Height = 30 };

            var rightButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 325,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(0)
            };
            btnExport = new Button { Text = "Export Selected to ZIP...", Width = 175, Height = 30, Margin = new Padding(6, 0, 0, 0) };
            btnDelete = new Button { Text = "Delete Selected", Width = 130, Height = 30, Margin = new Padding(0) };

            btnSelectAll.Click += (s, e) => SetAllChecked(true);
            btnDeselectAll.Click += (s, e) => SetAllChecked(false);
            btnRefresh.Click += (s, e) => RefreshConversations();
            btnDelete.Click += (s, e) => DeleteSelected();
            btnExport.Click += (s, e) => ExportSelected();

            rightButtons.Controls.Add(btnExport);
            rightButtons.Controls.Add(btnDelete);
            exportBottom.Controls.AddRange(new Control[] { btnSelectAll, btnDeselectAll, btnRefresh, rightButtons });

            tabExport.Controls.Add(lvConversations);
            tabExport.Controls.Add(filterPanel);
            tabExport.Controls.Add(exportBottom);

            // --- Import Tab ---
            var tabImport = new TabPage("Import Chats") { Padding = new Padding(16) };
            var lblImportInfo = new Label
            {
                Text = "Import a .zip bundle exported from another device.\n\n" +
                       "• New chats are added; newer/conflicting chats automatically back up your local copy first (3 latest sets kept).\n" +
                       "• Antigravity will be closed safely before modifying files.",
                AutoSize = false,
                Width = 760,
                Height = 80,
                Left = 16,
                Top = 16
            };

            chkRebuildIndex = new CheckBox
            {
                Text = "Rebuild summary index on next launch (only runs when new chats are added)",
                Checked = true,
                AutoSize = true,
                Left = 16,
                Top = 105
            };

            btnImport = new Button
            {
                Text = "Select ZIP & Import...",
                Left = 16,
                Top = 145,
                Width = 180,
                Height = 36
            };
            btnImport.Click += (s, e) => ImportZip();

            btnOpenBackupFolder = new Button
            {
                Text = "Open Backup Folder",
                Left = 210,
                Top = 145,
                Width = 160,
                Height = 36
            };
            btnOpenBackupFolder.Click += (s, e) => OpenBackupFolder();

            btnRestoreIndex = new Button
            {
                Text = "Restore Index Backup",
                Left = 384,
                Top = 145,
                Width = 170,
                Height = 36
            };
            btnRestoreIndex.Click += (s, e) => RestoreIndexBackup();

            tabImport.Controls.AddRange(new Control[] { lblImportInfo, chkRebuildIndex, btnImport, btnOpenBackupFolder, btnRestoreIndex });

            // --- Map Project Folder Tab ---
            var tabMap = new TabPage("Map Project Folder") { Padding = new Padding(16) };
            var lblMapInfo = new Label
            {
                Text = "Workflow:\n1. Import chats first (in 'Import Chats' tab).\n2. Select Old Project Path (from imported chats) & New Project Path (on this device).\n3. Click 'Create Junction Mapping' so Antigravity finds the project automatically.",
                Dock = DockStyle.Top,
                Height = 68
            };

            var mapLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 180,
                ColumnCount = 2,
                RowCount = 5,
                Padding = new Padding(0, 8, 0, 0)
            };
            mapLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            mapLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115f));

            var lblOld = new Label { Text = "Old Project Path (type or scan from imported chats):", AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
            cmbOldPath = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown };
            btnScanOldPaths = new Button { Text = "Scan Chats", Dock = DockStyle.Fill, Height = 26 };
            btnScanOldPaths.Click += (s, e) => ScanOldProjectPaths();

            var lblNew = new Label { Text = "New Project Path (on this device):", AutoSize = true, Margin = new Padding(0, 10, 0, 4) };
            txtNewPath = new TextBox { Dock = DockStyle.Fill };
            btnBrowseNewPath = new Button { Text = "Browse...", Dock = DockStyle.Fill, Height = 26 };
            btnBrowseNewPath.Click += (s, e) => BrowseNewProjectPath();

            btnCreateMapping = new Button { Text = "Create Junction Mapping", Width = 200, Height = 34, Margin = new Padding(0, 14, 0, 0) };
            btnCreateMapping.Click += (s, e) => CreateJunctionMapping();

            mapLayout.Controls.Add(lblOld, 0, 0);
            mapLayout.SetColumnSpan(lblOld, 2);
            mapLayout.Controls.Add(cmbOldPath, 0, 1);
            mapLayout.Controls.Add(btnScanOldPaths, 1, 1);
            mapLayout.Controls.Add(lblNew, 0, 2);
            mapLayout.SetColumnSpan(lblNew, 2);
            mapLayout.Controls.Add(txtNewPath, 0, 3);
            mapLayout.Controls.Add(btnBrowseNewPath, 1, 3);
            mapLayout.Controls.Add(btnCreateMapping, 0, 4);

            tabMap.Controls.Add(mapLayout);
            tabMap.Controls.Add(lblMapInfo);

            tabControl.TabPages.Add(tabExport);
            tabControl.TabPages.Add(tabImport);
            tabControl.TabPages.Add(tabMap);

            var statusPanel = new Panel { Dock = DockStyle.Bottom, Height = 30, Padding = new Padding(12, 4, 12, 4) };
            progressBar = new ProgressBar { Dock = DockStyle.Right, Width = 220, Visible = false };
            lblStatus = new Label { Text = "Ready.", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            statusPanel.Controls.Add(lblStatus);
            statusPanel.Controls.Add(progressBar);

            Controls.Add(tabControl);
            Controls.Add(topPanel);
            Controls.Add(statusPanel);
        }

        private void LvConversations_ColumnClick(object sender, ColumnClickEventArgs e)
        {
            if (e.Column == sortColumn)
                sortOrder = (sortOrder == SortOrder.Ascending) ? SortOrder.Descending : SortOrder.Ascending;
            else
            {
                sortColumn = e.Column;
                sortOrder = SortOrder.Ascending;
            }
            lvConversations.ListViewItemSorter = new ListViewColumnSorter(sortColumn, sortOrder);
            lvConversations.Sort();
        }

        private void LoadDefaultPath()
        {
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            txtBasePath.Text = Path.Combine(userProfile, ".gemini", "antigravity");
        }

        private void BrowseBasePath()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Select .gemini\\antigravity folder";
                if (Directory.Exists(txtBasePath.Text))
                    dlg.SelectedPath = txtBasePath.Text;

                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    txtBasePath.Text = dlg.SelectedPath;
                    RefreshConversations();
                }
            }
        }

        private void LoadOrigins()
        {
            deviceOrigins.Clear();
            string originFile = Path.Combine(txtBasePath.Text, "migrator_origins.txt");
            if (!File.Exists(originFile)) return;

            foreach (string line in File.ReadAllLines(originFile))
            {
                int idx = line.IndexOf('=');
                if (idx > 0)
                {
                    string uuid = line.Substring(0, idx).Trim();
                    string dev = line.Substring(idx + 1).Trim();
                    if (!string.IsNullOrEmpty(uuid) && !string.IsNullOrEmpty(dev))
                        deviceOrigins[uuid] = dev;
                }
            }
        }

        private void SaveOrigins()
        {
            string originFile = Path.Combine(txtBasePath.Text, "migrator_origins.txt");
            var lines = deviceOrigins.Select(kv => kv.Key + "=" + kv.Value).ToArray();
            File.WriteAllLines(originFile, lines);
        }

        private void LoadSyncHashes()
        {
            syncHashes.Clear();
            string syncFile = Path.Combine(txtBasePath.Text, "migrator_sync.txt");
            if (!File.Exists(syncFile)) return;

            foreach (string line in File.ReadAllLines(syncFile))
            {
                string[] parts = line.Split('|');
                if (parts.Length >= 2 && !string.IsNullOrWhiteSpace(parts[0]) && !string.IsNullOrWhiteSpace(parts[1]))
                    syncHashes[parts[0].Trim()] = parts[1].Trim();
            }
        }

        private void SaveSyncHashes()
        {
            string syncFile = Path.Combine(txtBasePath.Text, "migrator_sync.txt");
            string now = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
            var lines = syncHashes.Select(kv => kv.Key + "|" + kv.Value + "|" + now).ToArray();
            File.WriteAllLines(syncFile, lines);
        }

        private string GetOriginForUuid(string uuid)
        {
            string dev;
            if (deviceOrigins.TryGetValue(uuid, out dev))
                return dev;
            return Environment.MachineName;
        }

        private void RefreshConversations()
        {
            LoadOrigins();
            LoadSyncHashes();
            sourceCache.Clear();

            var devices = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            devices.Add("All Devices");
            devices.Add(Environment.MachineName);
            foreach (var dev in deviceOrigins.Values)
                devices.Add(dev);

            string prev = cmbDeviceFilter.SelectedItem as string;
            cmbDeviceFilter.Items.Clear();
            foreach (var d in devices)
                cmbDeviceFilter.Items.Add(d);

            if (!string.IsNullOrEmpty(prev) && cmbDeviceFilter.Items.Contains(prev))
                cmbDeviceFilter.SelectedItem = prev;
            else
                cmbDeviceFilter.SelectedIndex = 0;

            PopulateListView();
        }

        private void PopulateListView()
        {
            lvConversations.Items.Clear();
            string convDir = Path.Combine(txtBasePath.Text, "conversations");

            if (!Directory.Exists(convDir))
            {
                lblStatus.Text = "Conversations folder not found.";
                return;
            }

            string filter = cmbDeviceFilter.SelectedItem as string ?? "All Devices";
            string sourceFilter = cmbSourceFilter != null ? (cmbSourceFilter.SelectedItem as string ?? "All Sources") : "All Sources";
            string search = (txtSearch != null ? txtSearch.Text : "").Trim();

            var files = new DirectoryInfo(convDir)
                .GetFiles("*.db")
                .OrderByDescending(f => f.LastWriteTime)
                .ToList();

            int shown = 0;
            lvConversations.BeginUpdate();
            foreach (var file in files)
            {
                string uuid = Path.GetFileNameWithoutExtension(file.Name);
                string origin = GetOriginForUuid(uuid);
                if (filter != "All Devices" && !string.Equals(origin, filter, StringComparison.OrdinalIgnoreCase))
                    continue;

                string source = GetSourceForUuid(uuid);
                if (sourceFilter != "All Sources" && !string.Equals(source, sourceFilter, StringComparison.OrdinalIgnoreCase))
                    continue;

                string title = GetTitleForUuid(uuid);
                if (!string.IsNullOrEmpty(search))
                {
                    bool matchTitle = title.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
                    bool matchUuid = uuid.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!matchTitle && !matchUuid) continue;
                }

                double sizeMb = Math.Round(file.Length / (1024.0 * 1024.0), 2);
                var item = new ListViewItem(title);
                item.SubItems.Add(source);
                item.SubItems.Add(origin);
                item.SubItems.Add(file.LastWriteTime.ToString("yyyy-MM-dd HH:mm"));
                item.SubItems.Add(sizeMb.ToString("0.00"));
                item.SubItems.Add(uuid);
                item.Tag = uuid;
                lvConversations.Items.Add(item);
                shown++;
            }
            lvConversations.EndUpdate();

            lblStatus.Text = string.Format("Showing {0} of {1} conversation(s).", shown, files.Count);
        }

        private string GetTitleForUuid(string uuid)
        {
            try
            {
                string annPath = Path.Combine(txtBasePath.Text, "annotations", uuid + ".pbtxt");
                if (File.Exists(annPath))
                {
                    string content = File.ReadAllText(annPath);
                    var m = Regex.Match(content, @"title:\s*""((?:[^""\\]|\\.)*)""");
                    if (m.Success && !string.IsNullOrWhiteSpace(m.Groups[1].Value))
                        return m.Groups[1].Value.Replace("\\\"", "\"");
                }
            }
            catch { }
            return "(No Title)";
        }

        private string GetSourceForUuid(string uuid)
        {
            string cached;
            if (sourceCache.TryGetValue(uuid, out cached))
                return cached;

            string source = "Agentic App";
            try
            {
                string transcriptPath = Path.Combine(txtBasePath.Text, "brain", uuid, ".system_generated", "logs", "transcript.jsonl");
                if (File.Exists(transcriptPath))
                {
                    using (var reader = new StreamReader(transcriptPath))
                    {
                        for (int i = 0; i < 50; i++)
                        {
                            string line = reader.ReadLine();
                            if (line == null) break;
                            if (line.IndexOf("Active Document:", StringComparison.Ordinal) >= 0)
                            {
                                source = "IDE";
                                break;
                            }
                        }
                    }
                }
            }
            catch { }

            sourceCache[uuid] = source;
            return source;
        }

        private void SetAllChecked(bool check)
        {
            foreach (ListViewItem item in lvConversations.Items)
                item.Checked = check;
        }

        private List<Process> GetRunningAntigravityProcesses()
        {
            int currentPid = Process.GetCurrentProcess().Id;
            var list = new List<Process>();
            foreach (var proc in Process.GetProcesses())
            {
                try
                {
                    if (proc.Id == currentPid) continue;
                    string name = proc.ProcessName;
                    if (string.Equals(name, "Antigravity", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(name, "language_server", StringComparison.OrdinalIgnoreCase))
                    {
                        list.Add(proc);
                    }
                }
                catch { }
            }
            return list;
        }

        private bool EnsureAntigravityClosed(string basePath)
        {
            var procs = GetRunningAntigravityProcesses();
            if (procs.Count == 0)
                return true;

            var summary = string.Join(", ", procs.GroupBy(p => p.ProcessName).Select(g => string.Format("{0} ({1})", g.Key, g.Count())));
            var res = MessageBox.Show(
                string.Format("Antigravity is currently running: {0}.\n\nClick 'Yes' to close Antigravity gracefully (waits up to 10s), or 'No' to cancel.", summary),
                "Antigravity Running", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (res != DialogResult.Yes) return false;

            foreach (var p in procs)
            {
                try
                {
                    if (p.MainWindowHandle != IntPtr.Zero)
                        p.CloseMainWindow();
                }
                catch { }
            }

            // Wait up to 10 seconds for graceful exit
            for (int i = 0; i < 20; i++)
            {
                Thread.Sleep(500);
                if (GetRunningAntigravityProcesses().Count == 0)
                    return true;
            }

            var remaining = GetRunningAntigravityProcesses();
            if (remaining.Count > 0)
            {
                var forceRes = MessageBox.Show(
                    string.Format("Antigravity did not close within 10 seconds ({0} process(es) remaining).\n\nForce Kill now? (Warning: Force Kill may risk unsaved work in open chats.)", remaining.Count),
                    "Force Kill Antigravity?", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if (forceRes != DialogResult.Yes) return false;

                foreach (var p in remaining)
                {
                    try
                    {
                        p.Kill();
                        p.WaitForExit(3000);
                    }
                    catch { }
                }
            }

            return GetRunningAntigravityProcesses().Count == 0;
        }

        private static string ComputeSha256(string filePath)
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(filePath))
            {
                byte[] hash = sha.ComputeHash(fs);
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }

        private static string ComputeSha256(Stream stream)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(stream);
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }

        private void ExportSelected()
        {
            var selected = lvConversations.CheckedItems.Cast<ListViewItem>().Select(i => (string)i.Tag).ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show("Please check at least one conversation to export.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string basePath = txtBasePath.Text;
            if (!EnsureAntigravityClosed(basePath)) return;

            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "ZIP Archive (*.zip)|*.zip";
                sfd.FileName = string.Format("antigravity-chats-{0:yyyyMMdd-HHmm}.zip", DateTime.Now);
                if (sfd.ShowDialog() != DialogResult.OK) return;

                string zipPath = sfd.FileName;
                var filesToPack = new List<Tuple<string, string, long>>();
                long totalBytes = 0;

                foreach (string uuid in selected)
                {
                    CollectFile(filesToPack, Path.Combine(basePath, "conversations", uuid + ".db"), "conversations/" + uuid + ".db", ref totalBytes);

                    string walPath = Path.Combine(basePath, "conversations", uuid + ".db-wal");
                    if (File.Exists(walPath) && new FileInfo(walPath).Length > 0)
                    {
                        CollectFile(filesToPack, walPath, "conversations/" + uuid + ".db-wal", ref totalBytes);
                        CollectFile(filesToPack, Path.Combine(basePath, "conversations", uuid + ".db-shm"), "conversations/" + uuid + ".db-shm", ref totalBytes);
                    }

                    CollectFile(filesToPack, Path.Combine(basePath, "annotations", uuid + ".pbtxt"), "annotations/" + uuid + ".pbtxt", ref totalBytes);
                    CollectFile(filesToPack, Path.Combine(basePath, "chapter_titles", uuid + ".pb"), "chapter_titles/" + uuid + ".pb", ref totalBytes);

                    string brainUuidDir = Path.Combine(basePath, "brain", uuid);
                    if (Directory.Exists(brainUuidDir))
                    {
                        foreach (string file in Directory.GetFiles(brainUuidDir, "*", System.IO.SearchOption.AllDirectories))
                        {
                            string rel = file.Substring(brainUuidDir.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                            string entryName = "brain/" + uuid + "/" + rel.Replace('\\', '/');
                            CollectFile(filesToPack, file, entryName, ref totalBytes);
                        }
                    }
                }

                SetControlsEnabled(false);
                progressBar.Value = 0;
                progressBar.Visible = true;
                double totalMb = totalBytes / (1024.0 * 1024.0);

                System.Threading.Tasks.Task.Run(() =>
                {
                    try
                    {
                        if (File.Exists(zipPath)) File.Delete(zipPath);
                        long processedBytes = 0;
                        var manifestLines = new List<string>
                        {
                            "version=2",
                            "device=" + Environment.MachineName,
                            "created=" + DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
                        };

                        using (var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
                        {
                            var originEntry = zip.CreateEntry("origins.txt");
                            using (var writer = new StreamWriter(originEntry.Open()))
                            {
                                foreach (string uuid in selected)
                                {
                                    string orig = deviceOrigins.ContainsKey(uuid) ? deviceOrigins[uuid] : Environment.MachineName;
                                    writer.WriteLine(uuid + "=" + orig);
                                }
                            }

                            int count = 0;
                            foreach (var item in filesToPack)
                            {
                                string hash = ComputeSha256(item.Item1);
                                manifestLines.Add("file|" + item.Item2 + "|" + hash);

                                if (item.Item2.StartsWith("conversations/", StringComparison.OrdinalIgnoreCase) &&
                                    item.Item2.EndsWith(".db", StringComparison.OrdinalIgnoreCase))
                                {
                                    string uuid = Path.GetFileNameWithoutExtension(item.Item2);
                                    lock (syncHashes) { syncHashes[uuid] = hash; }
                                }

                                zip.CreateEntryFromFile(item.Item1, item.Item2, CompressionLevel.Optimal);
                                processedBytes += item.Item3;
                                count++;

                                if (count % 10 == 0 || count == filesToPack.Count)
                                {
                                    int pct = totalBytes > 0 ? (int)Math.Min(100, (processedBytes * 100L) / totalBytes) : 100;
                                    double procMb = processedBytes / (1024.0 * 1024.0);
                                    BeginInvoke((Action)(() =>
                                    {
                                        progressBar.Value = pct;
                                        lblStatus.Text = string.Format("Exporting: {0}% ({1:0.0} / {2:0.0} MB)", pct, procMb, totalMb);
                                    }));
                                }
                            }

                            var manifestEntry = zip.CreateEntry("manifest.txt");
                            using (var writer = new StreamWriter(manifestEntry.Open()))
                            {
                                foreach (string line in manifestLines)
                                    writer.WriteLine(line);
                            }
                        }

                        lock (syncHashes) { SaveSyncHashes(); }
                        long finalZipSize = new FileInfo(zipPath).Length;
                        double finalZipMb = finalZipSize / (1024.0 * 1024.0);

                        BeginInvoke((Action)(() =>
                        {
                            progressBar.Visible = false;
                            SetControlsEnabled(true);
                            lblStatus.Text = string.Format("Exported {0} conversation(s) ({1:0.0} MB) to {2}", selected.Count, finalZipMb, Path.GetFileName(zipPath));
                            MessageBox.Show(
                                string.Format("Export completed successfully!\n\nConversations: {0}\nArchive Size: {1:0.00} MB", selected.Count, finalZipMb),
                                "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }));
                    }
                    catch (Exception ex)
                    {
                        BeginInvoke((Action)(() =>
                        {
                            progressBar.Visible = false;
                            SetControlsEnabled(true);
                            MessageBox.Show("Export failed:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }));
                    }
                });
            }
        }

        private void SetControlsEnabled(bool enabled)
        {
            btnExport.Enabled = enabled;
            btnImport.Enabled = enabled;
            btnDelete.Enabled = enabled;
            btnRestoreIndex.Enabled = enabled;
        }

        private static void CollectFile(List<Tuple<string, string, long>> list, string sourcePath, string entryName, ref long totalBytes)
        {
            if (File.Exists(sourcePath))
            {
                long len = new FileInfo(sourcePath).Length;
                list.Add(Tuple.Create(sourcePath, entryName, len));
                totalBytes += len;
            }
        }

        private void DeleteSelected()
        {
            var selected = lvConversations.CheckedItems.Cast<ListViewItem>().Select(i => (string)i.Tag).ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show("Please check at least one conversation to delete.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string basePath = txtBasePath.Text;
            if (!EnsureAntigravityClosed(basePath)) return;

            var confirm = MessageBox.Show(
                string.Format("Make sure you have already backed up / exported these {0} conversation(s) to a .zip file if needed.\n\nMove {0} selected conversation(s) to the Windows Recycle Bin?\n(You can restore them from the Recycle Bin or from a .zip backup.)", selected.Count),
                "Confirm Move to Recycle Bin", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            int deleted = 0;
            try
            {
                foreach (string uuid in selected)
                {
                    DeleteFileToRecycleBin(Path.Combine(basePath, "conversations", uuid + ".db"), ref deleted);
                    int dummy = 0;
                    DeleteFileToRecycleBin(Path.Combine(basePath, "conversations", uuid + ".db-wal"), ref dummy);
                    DeleteFileToRecycleBin(Path.Combine(basePath, "conversations", uuid + ".db-shm"), ref dummy);
                    DeleteFileToRecycleBin(Path.Combine(basePath, "annotations", uuid + ".pbtxt"), ref dummy);
                    DeleteFileToRecycleBin(Path.Combine(basePath, "chapter_titles", uuid + ".pb"), ref dummy);

                    string brainUuidDir = Path.Combine(basePath, "brain", uuid);
                    if (Directory.Exists(brainUuidDir))
                        FileSystem.DeleteDirectory(brainUuidDir, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);

                    deviceOrigins.Remove(uuid);
                    syncHashes.Remove(uuid);
                }

                SaveOrigins();
                SaveSyncHashes();
                RefreshConversations();
                lblStatus.Text = string.Format("Moved {0} conversation(s) to Recycle Bin.", deleted);
                MessageBox.Show(string.Format("Moved {0} conversation(s) to the Windows Recycle Bin.", deleted), "Delete Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Delete failed:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void DeleteFileToRecycleBin(string path, ref int count)
        {
            if (File.Exists(path))
            {
                FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                count++;
            }
        }

        private static bool IsValidChatEntry(string norm, out string uuid)
        {
            uuid = null;
            string[] parts = norm.Split(Path.DirectorySeparatorChar);
            if (parts.Length < 2) return false;

            string root = parts[0].ToLowerInvariant();
            if (root == "conversations")
            {
                if (parts.Length != 2) return false;
                string name = parts[1];
                if (name.EndsWith(".db", StringComparison.OrdinalIgnoreCase)) uuid = name.Substring(0, name.Length - 3);
                else if (name.EndsWith(".db-wal", StringComparison.OrdinalIgnoreCase)) uuid = name.Substring(0, name.Length - 7);
                else if (name.EndsWith(".db-shm", StringComparison.OrdinalIgnoreCase)) uuid = name.Substring(0, name.Length - 7);
                else return false;
            }
            else if (root == "annotations")
            {
                if (parts.Length != 2 || !parts[1].EndsWith(".pbtxt", StringComparison.OrdinalIgnoreCase)) return false;
                uuid = parts[1].Substring(0, parts[1].Length - 6);
            }
            else if (root == "chapter_titles")
            {
                if (parts.Length != 2 || !parts[1].EndsWith(".pb", StringComparison.OrdinalIgnoreCase)) return false;
                uuid = parts[1].Substring(0, parts[1].Length - 3);
            }
            else if (root == "brain")
            {
                if (parts.Length < 3) return false;
                uuid = parts[1];
            }
            else
            {
                return false;
            }

            Guid parsed;
            return Guid.TryParse(uuid, out parsed);
        }

        private void ImportZip()
        {
            string basePath = txtBasePath.Text;
            if (!Directory.Exists(basePath))
            {
                MessageBox.Show("Target Antigravity folder does not exist:\n" + basePath, "Invalid Folder", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!EnsureAntigravityClosed(basePath)) return;

            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "ZIP Archive (*.zip)|*.zip";
                if (ofd.ShowDialog() != DialogResult.OK) return;

                string zipFilePath = ofd.FileName;

                // Preview & validate zip metadata first
                var previewOrigins = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var previewUuids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                long totalUncompressed = 0;
                int rejectedPreview = 0;
                bool hasManifest = false;

                try
                {
                    using (var zip = ZipFile.OpenRead(zipFilePath))
                    {
                        hasManifest = zip.GetEntry("manifest.txt") != null;
                        var originsEntry = zip.GetEntry("origins.txt");
                        if (originsEntry != null)
                        {
                            using (var reader = new StreamReader(originsEntry.Open()))
                            {
                                string line;
                                while ((line = reader.ReadLine()) != null)
                                {
                                    int idx = line.IndexOf('=');
                                    if (idx > 0) previewOrigins.Add(line.Substring(idx + 1).Trim());
                                }
                            }
                        }

                        foreach (var entry in zip.Entries)
                        {
                            if (string.IsNullOrEmpty(entry.Name)) continue;
                            if (entry.FullName == "manifest.txt" || entry.FullName == "origins.txt" || entry.FullName == "origin.txt") continue;

                            string norm = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                            string u;
                            if (!IsValidChatEntry(norm, out u))
                            {
                                rejectedPreview++;
                                continue;
                            }
                            previewUuids.Add(u);
                            totalUncompressed += entry.Length;
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Cannot read ZIP file:\n" + ex.Message, "Invalid ZIP", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                string previewMsg = string.Format(
                    "Archive: {0}\nConversations: {1}\nOrigin Device(s): {2}\nTotal Size: {3:0.00} MB\nIntegrity Manifest: {4}{5}\n\nProceed with Import?",
                    Path.GetFileName(zipFilePath),
                    previewUuids.Count,
                    previewOrigins.Count > 0 ? string.Join(", ", previewOrigins) : "Unknown (v1)",
                    totalUncompressed / (1024.0 * 1024.0),
                    hasManifest ? "Present (SHA-256 verified)" : "None (legacy v1)",
                    rejectedPreview > 0 ? string.Format("\nInvalid entries (will be rejected): {0}", rejectedPreview) : "");

                if (MessageBox.Show(previewMsg, "Import Preview", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                bool rebuildIndex = chkRebuildIndex.Checked;
                SetControlsEnabled(false);
                progressBar.Value = 0;
                progressBar.Visible = true;

                System.Threading.Tasks.Task.Run(() =>
                {
                    int copied = 0;
                    int updated = 0;
                    int skipped = 0;
                    int conflicts = 0;
                    int rejected = 0;
                    int newConversationsAdded = 0;

                    string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                    string backupRoot = Path.Combine(basePath, "migrator_backups", stamp);

                    var zipOrigins = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    var manifestHashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    string fallbackDevice = "Imported";

                    try
                    {
                        using (var zip = ZipFile.OpenRead(zipFilePath))
                        {
                            var manifestEntry = zip.GetEntry("manifest.txt");
                            if (manifestEntry != null)
                            {
                                using (var reader = new StreamReader(manifestEntry.Open()))
                                {
                                    string line;
                                    while ((line = reader.ReadLine()) != null)
                                    {
                                        if (line.StartsWith("file|", StringComparison.Ordinal))
                                        {
                                            string[] p = line.Split('|');
                                            if (p.Length >= 3) manifestHashes[p[1]] = p[2];
                                        }
                                    }
                                }
                            }

                            var originsEntry = zip.GetEntry("origins.txt");
                            if (originsEntry != null)
                            {
                                using (var reader = new StreamReader(originsEntry.Open()))
                                {
                                    string line;
                                    while ((line = reader.ReadLine()) != null)
                                    {
                                        int idx = line.IndexOf('=');
                                        if (idx > 0)
                                            zipOrigins[line.Substring(0, idx).Trim()] = line.Substring(idx + 1).Trim();
                                    }
                                }
                            }
                            else
                            {
                                var originEntry = zip.GetEntry("origin.txt");
                                if (originEntry != null)
                                {
                                    using (var reader = new StreamReader(originEntry.Open()))
                                    {
                                        string line = reader.ReadLine();
                                        if (!string.IsNullOrWhiteSpace(line))
                                            fallbackDevice = line.Trim();
                                    }
                                }
                            }

                            int totalEntries = zip.Entries.Count;
                            int idxEntry = 0;

                            foreach (var entry in zip.Entries)
                            {
                                idxEntry++;
                                if (string.IsNullOrEmpty(entry.Name)) continue;
                                if (entry.FullName == "manifest.txt" || entry.FullName == "origins.txt" || entry.FullName == "origin.txt") continue;

                                string norm = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                                string uuid;
                                if (!IsValidChatEntry(norm, out uuid))
                                {
                                    rejected++;
                                    continue;
                                }

                                string destPath = Path.GetFullPath(Path.Combine(basePath, norm));
                                if (!destPath.StartsWith(Path.GetFullPath(basePath), StringComparison.OrdinalIgnoreCase))
                                {
                                    rejected++;
                                    continue;
                                }

                                // Compute hash of zip entry & validate against manifest if present
                                string zipHash;
                                using (var es = entry.Open())
                                    zipHash = ComputeSha256(es);

                                string expectedHash;
                                if (manifestHashes.TryGetValue(entry.FullName, out expectedHash) &&
                                    !string.Equals(zipHash, expectedHash, StringComparison.OrdinalIgnoreCase))
                                {
                                    rejected++;
                                    continue;
                                }

                                bool isDbFile = norm.StartsWith("conversations" + Path.DirectorySeparatorChar) &&
                                                norm.EndsWith(".db", StringComparison.OrdinalIgnoreCase);

                                if (isDbFile && !deviceOrigins.ContainsKey(uuid))
                                {
                                    string orig;
                                    deviceOrigins[uuid] = zipOrigins.TryGetValue(uuid, out orig) ? orig : fallbackDevice;
                                }

                                if (File.Exists(destPath))
                                {
                                    string localHash = ComputeSha256(destPath);
                                    if (string.Equals(localHash, zipHash, StringComparison.OrdinalIgnoreCase))
                                    {
                                        if (isDbFile) lock (syncHashes) { syncHashes[uuid] = zipHash; }
                                        skipped++;
                                    }
                                    else if (isDbFile)
                                    {
                                        string lastSynced;
                                        bool hasSyncRecord = syncHashes.TryGetValue(uuid, out lastSynced);
                                        bool localChanged = !hasSyncRecord || !string.Equals(localHash, lastSynced, StringComparison.OrdinalIgnoreCase);
                                        bool zipChanged = !hasSyncRecord || !string.Equals(zipHash, lastSynced, StringComparison.OrdinalIgnoreCase);

                                        if (!localChanged && zipChanged)
                                        {
                                            BackupLocalFile(destPath, basePath, backupRoot);
                                            entry.ExtractToFile(destPath, true);
                                            lock (syncHashes) { syncHashes[uuid] = zipHash; }
                                            updated++;
                                        }
                                        else if (localChanged && !zipChanged)
                                        {
                                            skipped++;
                                        }
                                        else
                                        {
                                            // Conflict: both sides changed or never synced before -> Option A: backup local, apply zip
                                            BackupLocalFile(destPath, basePath, backupRoot);
                                            entry.ExtractToFile(destPath, true);
                                            lock (syncHashes) { syncHashes[uuid] = zipHash; }
                                            conflicts++;
                                        }
                                    }
                                    else
                                    {
                                        // Non-.db auxiliary file (brain, annotation, etc.) with different hash -> backup local & update
                                        BackupLocalFile(destPath, basePath, backupRoot);
                                        entry.ExtractToFile(destPath, true);
                                        updated++;
                                    }
                                }
                                else
                                {
                                    Directory.CreateDirectory(Path.GetDirectoryName(destPath));
                                    entry.ExtractToFile(destPath, false);
                                    if (isDbFile)
                                    {
                                        lock (syncHashes) { syncHashes[uuid] = zipHash; }
                                        newConversationsAdded++;
                                    }
                                    copied++;
                                }

                                if (idxEntry % 15 == 0 || idxEntry == totalEntries)
                                {
                                    int pct = totalEntries > 0 ? (int)Math.Min(100, (idxEntry * 100L) / totalEntries) : 100;
                                    BeginInvoke((Action)(() =>
                                    {
                                        progressBar.Value = pct;
                                        lblStatus.Text = string.Format("Importing: {0}% ({1}/{2})", pct, idxEntry, totalEntries);
                                    }));
                                }
                            }
                        }

                        SaveOrigins();
                        SaveSyncHashes();
                        RotateBackupFolders(Path.Combine(basePath, "migrator_backups"), 3);

                        if (rebuildIndex && newConversationsAdded > 0)
                        {
                            BackupIndexFile(basePath, "conversation_summaries.db", stamp);
                            BackupIndexFile(basePath, "conversation_summaries.db-wal", stamp);
                            BackupIndexFile(basePath, "conversation_summaries.db-shm", stamp);
                            BackupIndexFile(basePath, "agyhub_summaries_proto.pb", stamp);
                            RotateIndexBackups(basePath, 3);
                        }

                        BeginInvoke((Action)(() =>
                        {
                            progressBar.Visible = false;
                            SetControlsEnabled(true);
                            RefreshConversations();
                            lblStatus.Text = string.Format("Import done: {0} added, {1} updated, {2} conflicts (backed up), {3} skipped.", copied, updated, conflicts, skipped);
                            MessageBox.Show(
                                string.Format("Import complete!\n\nAdded (new): {0} file(s)\nUpdated (zip newer): {1} file(s)\nConflicts (local backed up & zip applied): {2} file(s)\nSkipped (up-to-date): {3} file(s)\nRejected / Corrupted: {4} file(s)",
                                    copied, updated, conflicts, skipped, rejected),
                                "Import Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }));
                    }
                    catch (Exception ex)
                    {
                        BeginInvoke((Action)(() =>
                        {
                            progressBar.Visible = false;
                            SetControlsEnabled(true);
                            MessageBox.Show("Import failed:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }));
                    }
                });
            }
        }

        private static void BackupLocalFile(string filePath, string basePath, string backupRoot)
        {
            if (!File.Exists(filePath)) return;
            string fullBase = Path.GetFullPath(basePath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string fullFile = Path.GetFullPath(filePath);
            string rel = fullFile.StartsWith(fullBase, StringComparison.OrdinalIgnoreCase)
                ? fullFile.Substring(fullBase.Length)
                : Path.GetFileName(fullFile);

            string dest = Path.Combine(backupRoot, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            File.Copy(filePath, dest, true);
        }

        private static void RotateBackupFolders(string backupsRoot, int keepCount)
        {
            if (!Directory.Exists(backupsRoot)) return;
            var dirs = new DirectoryInfo(backupsRoot)
                .GetDirectories()
                .OrderByDescending(d => d.Name)
                .Skip(keepCount)
                .ToList();

            foreach (var d in dirs)
            {
                try { FileSystem.DeleteDirectory(d.FullName, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin); }
                catch { }
            }
        }

        private static void RotateIndexBackups(string basePath, int keepCount)
        {
            var stamps = new DirectoryInfo(basePath)
                .GetFiles("conversation_summaries.db.bak-*")
                .Select(f => f.Name.Substring("conversation_summaries.db.bak-".Length))
                .OrderByDescending(s => s)
                .Skip(keepCount)
                .ToList();

            string[] prefixes = { "conversation_summaries.db.bak-", "conversation_summaries.db-wal.bak-", "conversation_summaries.db-shm.bak-", "agyhub_summaries_proto.pb.bak-" };
            foreach (string st in stamps)
            {
                foreach (string pref in prefixes)
                {
                    string p = Path.Combine(basePath, pref + st);
                    if (File.Exists(p))
                    {
                        try { FileSystem.DeleteFile(p, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin); }
                        catch { }
                    }
                }
            }
        }

        private void OpenBackupFolder()
        {
            string dir = Path.Combine(txtBasePath.Text, "migrator_backups");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            Process.Start("explorer.exe", dir);
        }

        private void RestoreIndexBackup()
        {
            string basePath = txtBasePath.Text;
            if (!EnsureAntigravityClosed(basePath)) return;

            var latest = new DirectoryInfo(basePath)
                .GetFiles("conversation_summaries.db.bak-*")
                .OrderByDescending(f => f.Name)
                .FirstOrDefault();

            if (latest == null)
            {
                MessageBox.Show("No index backup (.bak-*) found in:\n" + basePath, "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string stamp = latest.Name.Substring("conversation_summaries.db.bak-".Length);
            var res = MessageBox.Show(
                string.Format("Restore summary index from backup '{0}'?", stamp),
                "Restore Index Backup", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (res != DialogResult.Yes) return;

            string[] names = { "conversation_summaries.db", "conversation_summaries.db-wal", "conversation_summaries.db-shm", "agyhub_summaries_proto.pb" };
            int restored = 0;
            foreach (string name in names)
            {
                string bak = Path.Combine(basePath, name + ".bak-" + stamp);
                string target = Path.Combine(basePath, name);
                if (File.Exists(bak))
                {
                    File.Copy(bak, target, true);
                    restored++;
                }
            }

            lblStatus.Text = string.Format("Restored {0} index file(s) from backup {1}.", restored, stamp);
            MessageBox.Show(string.Format("Restored {0} index file(s) from '{1}'.", restored, stamp), "Restore Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static void BackupIndexFile(string basePath, string fileName, string stamp)
        {
            string src = Path.Combine(basePath, fileName);
            if (File.Exists(src))
            {
                string dst = Path.Combine(basePath, fileName + ".bak-" + stamp);
                File.Move(src, dst);
            }
        }

        private void BrowseNewProjectPath()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Select the project folder on this device";
                if (Directory.Exists(txtNewPath.Text))
                    dlg.SelectedPath = txtNewPath.Text;
                if (dlg.ShowDialog() == DialogResult.OK)
                    txtNewPath.Text = dlg.SelectedPath;
            }
        }

        private void ScanOldProjectPaths()
        {
            string brainDir = Path.Combine(txtBasePath.Text, "brain");
            if (!Directory.Exists(brainDir))
            {
                MessageBox.Show("Brain folder not found:\n" + brainDir, "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var importedUuids = deviceOrigins
                .Where(kv => !string.Equals(kv.Value, Environment.MachineName, StringComparison.OrdinalIgnoreCase))
                .Select(kv => kv.Key)
                .ToList();

            if (importedUuids.Count == 0)
            {
                lblStatus.Text = "No imported chats from other devices found yet.";
                MessageBox.Show("No imported chats from other devices found yet.\nImport a .zip from another device first, or type the Old Project Path manually.", "Scan Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var rxWin = new Regex(@"""([A-Za-z]:\\\\(?:[^\\""\r\n<>|*?]+\\\\){1,6}[^\\""\r\n<>|*?]+)""", RegexOptions.Compiled);
            var rxUri = new Regex(@"file:///([A-Za-z]:/(?:[^/""'\r\n<>|*?]+/){1,6}[^/""'\r\n<>|*?]+)", RegexOptions.Compiled);

            foreach (string uuid in importedUuids)
            {
                string file = Path.Combine(brainDir, uuid, ".system_generated", "logs", "transcript.jsonl");
                if (!File.Exists(file)) continue;

                try
                {
                    foreach (string line in File.ReadLines(file))
                    {
                        foreach (Match m in rxWin.Matches(line))
                            AddCandidatePath(counts, m.Groups[1].Value.Replace("\\\\", "\\"));

                        foreach (Match m in rxUri.Matches(line))
                            AddCandidatePath(counts, Uri.UnescapeDataString(m.Groups[1].Value).Replace('/', '\\'));
                    }
                }
                catch { }
            }

            cmbOldPath.Items.Clear();
            foreach (var kv in counts.OrderByDescending(x => x.Value).ThenBy(x => x.Key))
            {
                string label = Directory.Exists(kv.Key) ? "[Exists] " + kv.Key : kv.Key;
                cmbOldPath.Items.Add(label);
            }

            if (cmbOldPath.Items.Count > 0)
            {
                cmbOldPath.SelectedIndex = 0;
                lblStatus.Text = string.Format("Found {0} candidate path(s) from imported chat logs.", cmbOldPath.Items.Count);
            }
            else
            {
                lblStatus.Text = "No project paths found in imported chat logs.";
                MessageBox.Show("No project paths were detected in imported transcript logs. You can type the Old Project Path manually.", "Scan Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private static void AddCandidatePath(Dictionary<string, int> counts, string p)
        {
            if (string.IsNullOrWhiteSpace(p) || p.Length < 5) return;
            if (p.IndexOf("\\n", StringComparison.Ordinal) >= 0 || p.IndexOf("\\r", StringComparison.Ordinal) >= 0 || p.IndexOf("\\t", StringComparison.Ordinal) >= 0) return;
            if (p.IndexOf("\\.gemini\\", StringComparison.OrdinalIgnoreCase) >= 0 || p.EndsWith("\\.gemini", StringComparison.OrdinalIgnoreCase)) return;
            if (p.IndexOf("\\Windows\\", StringComparison.OrdinalIgnoreCase) >= 0) return;
            if (p.IndexOf("\\Program Files", StringComparison.OrdinalIgnoreCase) >= 0) return;
            if (p.IndexOf("\\AppData\\", StringComparison.OrdinalIgnoreCase) >= 0) return;

            if (Path.HasExtension(p))
                p = Path.GetDirectoryName(p);

            if (!string.IsNullOrEmpty(p) && p.Length > 4)
            {
                int c;
                counts[p] = counts.TryGetValue(p, out c) ? c + 1 : 1;
            }
        }

        private void CreateJunctionMapping()
        {
            string oldPath = (cmbOldPath.Text ?? "").Trim();
            if (oldPath.StartsWith("[Exists] ", StringComparison.Ordinal))
                oldPath = oldPath.Substring("[Exists] ".Length);
            oldPath = oldPath.Trim().TrimEnd('\\', '/');

            string newPath = (txtNewPath.Text ?? "").Trim().TrimEnd('\\', '/');

            if (string.IsNullOrEmpty(oldPath) || string.IsNullOrEmpty(newPath))
            {
                MessageBox.Show("Please fill in both Old Project Path and New Project Path.", "Missing Path", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!EnsureAntigravityClosed(txtBasePath.Text)) return;

            if (!Directory.Exists(newPath))
            {
                MessageBox.Show("New Project Path does not exist:\n" + newPath, "Invalid Target", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (Directory.Exists(oldPath) || File.Exists(oldPath))
            {
                MessageBox.Show("Old Project Path already exists on this device:\n" + oldPath + "\n\nRemove or rename it first before creating a junction.", "Path Exists", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string parent = Path.GetDirectoryName(oldPath);
                if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent))
                    Directory.CreateDirectory(parent);

                var psi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = string.Format("/c mklink /J \"{0}\" \"{1}\"", oldPath, newPath),
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                using (var proc = Process.Start(psi))
                {
                    string stdout = proc.StandardOutput.ReadToEnd();
                    string stderr = proc.StandardError.ReadToEnd();
                    proc.WaitForExit();

                    if (proc.ExitCode == 0)
                    {
                        lblStatus.Text = "Junction mapped: " + oldPath + " -> " + newPath;
                        MessageBox.Show("Junction created successfully!\n\n" + stdout.Trim(), "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show("Failed to create junction:\n" + stderr + "\n" + stdout, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error creating junction:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    internal class ListViewColumnSorter : IComparer
    {
        private readonly int col;
        private readonly SortOrder order;

        public ListViewColumnSorter(int column, SortOrder sortOrder)
        {
            col = column;
            order = sortOrder;
        }

        public int Compare(object x, object y)
        {
            var itemX = (ListViewItem)x;
            var itemY = (ListViewItem)y;
            string sx = itemX.SubItems[col].Text;
            string sy = itemY.SubItems[col].Text;

            int result;
            double dx, dy;
            if (col == 4 && double.TryParse(sx, out dx) && double.TryParse(sy, out dy))
                result = dx.CompareTo(dy);
            else
                result = string.Compare(sx, sy, StringComparison.OrdinalIgnoreCase);

            return order == SortOrder.Descending ? -result : result;
        }
    }
}
