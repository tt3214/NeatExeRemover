using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using NeatExeRemover.Core;
using NeatExeRemover.Sys;
using WUH.Shared;

namespace NeatExeRemover.UI
{
    public sealed class MainForm : UtilityForm
    {
        private const string AppName = "NeatExe Remover";

        private readonly bool _sample = Environment.GetEnvironmentVariable("WUH_SAMPLE") == "1";
        private readonly KnownReleases _releases = KnownReleases.FromResources(Assembly.GetExecutingAssembly());
        private readonly CheckBox _programs;
        private readonly Button _scan, _choose, _cancel, _remove, _manual;
        private readonly Label _extra, _detail;
        private readonly StatusPanel _status;
        private readonly CheckList _list;
        private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 300 };
        private string _extraFolder;
        private Scanner _scanner;
        private CancellationTokenSource _cts;
        private ScanResult _result;
        private bool _busy, _updating;

        public MainForm() : base(AppName, "Find what NeatExe tools left on this PC and remove what you choose.", 780, true, true)
        {
            _scan = PrimaryButton("Scan", 120);
            _cancel = SecondaryButton("Cancel", 90);
            _cancel.Visible = false;
            _choose = SecondaryButton("Also search a folder...", 190);
            _programs = Option("Also look for NeatExe programs in Downloads, Desktop and Documents");
            _programs.Margin = new Padding(0, 0, 0, S(6));
            Root.Controls.Add(_programs);

            var top = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            _scan.Margin = new Padding(0, 0, S(8), 0);
            _choose.Margin = new Padding(0, 0, S(8), 0);
            _cancel.Margin = Padding.Empty;
            top.Controls.AddRange(new Control[] { _scan, _choose, _cancel });
            Root.Controls.Add(top);
            _extra = HintLabel("");
            _extra.Visible = false;
            Root.Controls.Add(_extra);

            _status = NewStatusPanel();
            _status.Show(StatusKind.Info, "Select Scan to start.", "Scanning only looks. Nothing is removed until you tick items and confirm.");
            Root.Controls.Add(_status);

            _list = new CheckList(Theme, Font)
            {
                Size = new Size(ContentWidth, S(300)), Margin = new Padding(0, 0, 0, S(6)), AccessibleName = "Items found",
            };
            _list.Columns.Add("Item", S(470));
            _list.Columns.Add("Tool", S(200));
            _list.Columns.Add("Size", S(80));
            Root.Controls.Add(_list);

            _detail = new Label
            {
                AutoSize = false, Size = new Size(ContentWidth, S(52)), ForeColor = Theme.MutedText,
                Font = new Font("Segoe UI", 8.75f), Margin = new Padding(0, 0, 0, S(8)), UseMnemonic = false, AutoEllipsis = true,
            };
            Root.Controls.Add(_detail);

            _remove = DangerButton("Remove selected...", 180);
            var close = SecondaryButton("Close");
            _manual = SecondaryButton("What removal can't undo", 200);
            Root.Controls.Add(ActionRow(new[] { _manual }, close, _remove));
            Root.Controls.Add(FooterLabel("Version " + Version + "  ·  Files and folders go to the Recycle Bin. Nothing is sent over the internet. " +
                                          "When you are finished, delete NeatExeRemover.exe yourself."));

            _scan.Click += (s, e) => StartScan(null);
            _cancel.Click += (s, e) => _cts?.Cancel();
            _choose.Click += (s, e) => ChooseFolder();
            _remove.Click += (s, e) => RemoveSelected();
            _manual.Click += (s, e) => ShowText("What removal can't undo", "Removing files does not take back changes you made with a tool. Undo those by hand:", ManualSteps.Text());
            close.Click += (s, e) => Close();
            _list.ItemChecked += (s, e) => OnChecked(e.Item);
            _list.SelectedIndexChanged += (s, e) => ShowDetail();
            _list.ClientSizeChanged += (s, e) => { if (IsHandleCreated) BeginInvoke((Action)FitColumns); };
            _timer.Tick += (s, e) =>
            {
                var folder = _scanner?.Current;
                if (!string.IsNullOrEmpty(folder)) _status.UpdateDetail("Looking in: " + (folder.Length > 90 ? "..." + folder.Substring(folder.Length - 87) : folder));
            };
            FormClosing += (s, e) => _cts?.Cancel();
            Disposed += (s, e) => _timer.Dispose();
            AcceptButton = _scan;
            CancelButton = close;
            UpdateButtons();
            FinishLayout(_list, true);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_sample)
            {
                _programs.Checked = true;
                _result = SampleData.Result();
                ShowResult();
                var first = _list.Items.Cast<ListViewItem>().FirstOrDefault(i => !CheckList.IsHeading(i));
                if (first != null) first.Selected = true;
                ActiveControl = _scan;
            }
            FitColumns();
        }

        private void FitColumns()
        {
            if (!_list.IsHandleCreated || _list.Columns.Count < 3) return;
            var width = _list.ClientSize.Width - _list.Columns[1].Width - _list.Columns[2].Width - 1;
            if (width > Px(80) && _list.Columns[0].Width != width) _list.Columns[0].Width = width;
        }

        private void ChooseFolder()
        {
            using (var dialog = new FolderBrowserDialog { Description = "Choose one more folder to search for NeatExe programs", ShowNewFolderButton = false })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (Matchers.IsDriveRoot(dialog.SelectedPath))
                {
                    _status.Show(StatusKind.Warning, "Choose a folder, not a whole drive.");
                    return;
                }
                _extraFolder = dialog.SelectedPath;
                _extra.Text = "Also searching: " + _extraFolder;
                _extra.Visible = true;
                _programs.Checked = true;
            }
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            _scan.Enabled = _choose.Enabled = _programs.Enabled = _list.Enabled = !busy;
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            _remove.Enabled = !_busy && CheckedFindings().Count > 0;
        }

        private void StartScan(string note)
        {
            if (_busy) return;
            if (_sample) { _result = SampleData.Result(); ShowResult(); return; }
            var roots = Scanner.RealRoots();
            var programs = _programs.Checked;
            if (programs)
            {
                roots.ProgramFolders = Scanner.DefaultProgramFolders();
                if (_extraFolder != null) roots.ProgramFolders.Add(_extraFolder);
            }
            _cts = new CancellationTokenSource();
            var cts = _cts;
            _scanner = new Scanner(roots, _releases, Application.ExecutablePath);
            var scanner = _scanner;
            _list.Items.Clear();
            _detail.Text = "";
            _result = null;
            SetBusy(true);
            _cancel.Visible = true;
            _status.Show(StatusKind.Progress, "Scanning...", programs ? "Looking for programs can take a while in large folders." : null);
            _timer.Start();
            Task.Run(() => scanner.Scan(programs, cts.Token)).ContinueWith(t =>
            {
                try { BeginInvoke((Action)(() => ScanFinished(t, cts, note))); } catch (InvalidOperationException) { }
            });
        }

        private void ScanFinished(Task<ScanResult> t, CancellationTokenSource cts, string note)
        {
            _timer.Stop();
            cts.Dispose();
            _cts = null;
            _cancel.Visible = false;
            SetBusy(false);
            if (t.IsCanceled || (t.IsFaulted && t.Exception.GetBaseException() is OperationCanceledException))
            {
                _status.Show(StatusKind.Info, "Scan cancelled.", "Nothing was changed.");
                return;
            }
            if (t.IsFaulted)
            {
                _status.Show(StatusKind.Error, "The scan could not finish.", "Windows reported a problem: " + t.Exception.GetBaseException().GetType().Name);
                return;
            }
            _result = t.Result;
            ShowResult(note);
        }

        private static readonly Dictionary<ItemGroup, string> Headings = new Dictionary<ItemGroup, string>
        {
            { ItemGroup.Data, "Settings and data" }, { ItemGroup.Startup, "Starts with Windows" },
            { ItemGroup.Tasks, "Scheduled tasks" }, { ItemGroup.Programs, "NeatExe programs" },
        };

        private void ShowResult(string note = null)
        {
            _updating = true;
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (var group in _result.Items.GroupBy(i => i.Group).OrderBy(g => g.Key))
            {
                var heading = new ListViewItem(Headings[group.Key] + " (" + group.Count() + ")") { Tag = Headings[group.Key] };
                heading.SubItems.Add("");
                heading.SubItems.Add("");
                _list.Items.Add(heading);
                foreach (var f in group)
                {
                    var item = new ListViewItem(f.Target) { Tag = f, ToolTipText = f.Target };
                    item.SubItems.Add(f.Tool);
                    item.SubItems.Add(Matchers.FormatSize(f.Size));
                    _list.Items.Add(item);
                    item.Checked = f.CheckedByDefault;
                }
                heading.Checked = group.All(f => f.CheckedByDefault);
            }
            _list.EndUpdate();
            _updating = false;
            FitColumns();

            var lines = new List<string>();
            if (note != null) lines.Add(note);
            if (_result.Running.Count > 0) lines.Add("Running now, close first: " + string.Join(", ", _result.Running) + ".");
            if (!_result.SearchedForPrograms) lines.Add("Programs were not searched for. Tick the box above to include them.");
            if (_result.UnreadableFolders > 0) lines.Add(_result.UnreadableFolders + " folder(s) could not be opened.");
            var detail = lines.Count > 0 ? string.Join(" ", lines) : "Tick what you want to remove. Select a row to see what it is.";
            if (_result.Items.Count == 0)
                _status.Show(StatusKind.Success, "Nothing from NeatExe tools was found.", detail);
            else
                _status.Show(_result.Running.Count > 0 ? StatusKind.Warning : StatusKind.Info,
                    _result.Items.Count == 1 ? "1 item found." : _result.Items.Count + " items found.", detail);
            _detail.Text = "";
            UpdateButtons();
        }

        private void OnChecked(ListViewItem item)
        {
            if (_updating) return;
            _updating = true;
            if (CheckList.IsHeading(item))
            {
                for (var i = item.Index + 1; i < _list.Items.Count && !CheckList.IsHeading(_list.Items[i]); i++)
                    _list.Items[i].Checked = item.Checked;
            }
            else if (item.Index >= 0)
            {
                var h = item.Index;
                while (h > 0 && !CheckList.IsHeading(_list.Items[h])) h--;
                var all = true;
                for (var i = h + 1; i < _list.Items.Count && !CheckList.IsHeading(_list.Items[i]); i++) all &= _list.Items[i].Checked;
                _list.Items[h].Checked = all;
            }
            _updating = false;
            _list.Invalidate();
            UpdateButtons();
        }

        private void ShowDetail()
        {
            var f = _list.SelectedItems.Count > 0 ? _list.SelectedItems[0].Tag as Finding : null;
            _detail.Text = f == null ? "" : f.Tool + ": " + f.What + "\n" + f.Target;
        }

        private List<Finding> CheckedFindings() =>
            _list.Items.Cast<ListViewItem>().Where(i => i.Checked).Select(i => i.Tag).OfType<Finding>().ToList();

        private static string Label(Finding f) =>
            f.Kind == ItemKind.RunValue ? "Startup entry: " + f.Target :
            f.Kind == ItemKind.ScheduledTask ? "Scheduled task: " + f.Target : f.Target;

        private bool ShowText(string title, string heading, string body, string accept = null)
        {
            using (var dialog = new TextDialog(Theme, UiScale, title, heading, body, accept, accept == null ? "Close" : "Cancel") { Icon = Icon })
                return dialog.ShowDialog(this) == DialogResult.OK;
        }

        private void RemoveSelected()
        {
            var items = CheckedFindings();
            if (_busy || items.Count == 0) return;
            var body = new StringBuilder();
            foreach (var group in items.GroupBy(i => i.Group).OrderBy(g => g.Key))
            {
                body.Append(Headings[group.Key]).Append("\r\n");
                foreach (var f in group) body.Append("  ").Append(Label(f)).Append("\r\n");
                if (group.Key == ItemGroup.Tasks) body.Append("  Note: delayed programs stop starting with Windows. Turn them on again in Task Manager > Startup apps.\r\n");
                body.Append("\r\n");
            }
            if (!ShowText("Confirm removal",
                    "Remove these " + items.Count + " item(s)? Files and folders go to the Recycle Bin. Startup entries and tasks are deleted and cannot be restored from there.",
                    body.ToString().TrimEnd(), "Remove") || _sample) return;

            var remover = new Remover(Scanner.RealRoots(), _releases, Application.ExecutablePath);
            SetBusy(true);
            _status.Show(StatusKind.Progress, "Removing...");
            // The Recycle Bin is a shell operation, so it runs on its own single-threaded-apartment thread.
            var done = new TaskCompletionSource<List<RemoveOutcome>>();
            var thread = new Thread(() =>
            {
                try { done.SetResult(remover.Remove(items)); }
                catch (Exception ex) { done.SetException(ex); }
            }) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            done.Task.ContinueWith(t =>
            {
                try { BeginInvoke((Action)(() => RemoveFinished(t))); } catch (InvalidOperationException) { }
            });
        }

        private static string Words(RemoveStatus s)
        {
            switch (s)
            {
                case RemoveStatus.Removed: return "Removed";
                case RemoveStatus.Gone: return "Already gone";
                case RemoveStatus.Changed: return "Skipped, it changed since the scan";
                case RemoveStatus.Running: return "Skipped, close the tool and scan again";
                case RemoveStatus.NoRecycleBin: return "Skipped, no Recycle Bin on that drive (delete it yourself)";
                case RemoveStatus.NeedsAdmin: return "Needs administrator";
                case RemoveStatus.Cancelled: return "Cancelled";
                default: return "Could not be removed (it may be in use)";
            }
        }

        private void RemoveFinished(Task<List<RemoveOutcome>> t)
        {
            SetBusy(false);
            if (t.IsFaulted)
            {
                _status.Show(StatusKind.Error, "Removal stopped early.", "Scan again to see what is left.");
                _list.Items.Clear();
                UpdateButtons();
                return;
            }
            var results = t.Result;
            var removed = results.Count(r => r.Status == RemoveStatus.Removed);
            var body = string.Join("\r\n", results.Select(r => Words(r.Status) + ":  " + Label(r.Item)));
            var summary = "Removed " + removed + " of " + results.Count + " item(s).";
            ShowText("Summary", summary + " Removed files are in the Recycle Bin. When you are finished, delete NeatExeRemover.exe yourself.", body);
            if (results.Any(r => r.Status == RemoveStatus.NeedsAdmin) && !Elevation.IsElevated &&
                Elevation.OfferRestartElevated(this, AppName, "A scheduled task was created with administrator rights, so removing it needs them too."))
            {
                Close();
                return;
            }
            StartScan(summary);
        }
    }
}
