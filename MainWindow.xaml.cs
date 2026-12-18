using JollyCSharpFormatter.Formatting;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace JollyCSharpFormatter
{
    public partial class MainWindow : Window
    {
        private readonly List<SourceFile> _files = new();
        private bool _sync;
        private bool _scrollSync;
        private SourceFile? Current;

        public MainWindow()
        {
            InitializeComponent();
            AddFile(null, "Untitled.cs", "");
            BuildTree();
            SelectFile(_files[0]);
        }

        private void Window_StateChanged(object? sender, EventArgs e)
        {
            if (this.WindowState == WindowState.Maximized)
            {
                RestoreButton.Visibility = Visibility.Visible;
                MaximizeButton.Visibility = Visibility.Collapsed;
            }
            else
            {
                MaximizeButton.Visibility = Visibility.Visible;
                RestoreButton.Visibility = Visibility.Collapsed;
            }
        }

        private void CommandBinding_CanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = true;
        }

        private void CommandBinding_Executed_Minimize(object sender, ExecutedRoutedEventArgs e)
        {
            SystemCommands.MinimizeWindow(this);
        }

        private void CommandBinding_Executed_Maximize(object sender, ExecutedRoutedEventArgs e)
        {
            SystemCommands.MaximizeWindow(this);
        }

        private void CommandBinding_Executed_Restore(object sender, ExecutedRoutedEventArgs e)
        {
            SystemCommands.RestoreWindow(this);
        }

        private void CommandBinding_Executed_Close(object sender, ExecutedRoutedEventArgs e)
        {
            SystemCommands.CloseWindow(this);
        }

        private FormatterOptions GetOptions()
        {
            return new FormatterOptions
            {
                SingleLineMethodDeclarations = SingleLineMethodDeclarationsOption.IsChecked == true,
                SingleLineConstructorDeclarations = SingleLineConstructorDeclarationsOption.IsChecked == true,
                SingleLineMethodCalls = SingleLineMethodCallsOption.IsChecked == true,
                SingleLineConstructorCalls = SingleLineConstructorCallsOption.IsChecked == true,
                SingleLineConditions = SingleLineConditionsOption.IsChecked == true,
                SingleLineRecordDeclarations = SingleLineRecordDeclarationsOption.IsChecked == true,
                ExpandBlocks = ExpandBlocksOption.IsChecked == true,
                UseTabs = TabsOption.IsChecked == true,
                BlankLineAfterBlocks = BlankLineAfterBlocksOption.IsChecked == true,
                BlankLineAfterControlStatements = BlankLineAfterControlStatementsOption.IsChecked == true,
                BlankLineBetweenMembers = BlankLineBetweenMembersOption.IsChecked == true
            };
        }

        private sealed class SourceFile
        {
            public string? Path;
            public string Saved = "";
            public bool Valid;
            public bool Stale;
            public required TextBox Original;
            public required TextBox Formatted;
            public string Label = "";
            public string? Error;
            public CSharpFormatter.SyntaxValidationException? SyntaxError;
            public bool Checked = true;
            public TreeViewItem? Node;
            public TextBlock? Caption;
            public CheckBox? SelectionBox;
        }

        private void AddFile(string? path, string label, string source)
        {
            var original = new TextBox
            {
                Text = source
            };

            var formatted = new TextBox
            {
                IsReadOnly = true
            };

            var file = new SourceFile
            {
                Path = path,
                Saved = source,
                Original = original,
                Formatted = formatted,
                Label = label
            };

            original.TextChanged += (_, _) =>
                {
                    file.Stale = true;
                    UpdateHeader(file);
                };
            original.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, e) => SyncScroll(original, formatted, e)));
            formatted.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, e) => SyncScroll(formatted, original, e)));
            _files.Add(file);
            FormatFile(file, GetOptions());
        }

        private void SyncScroll(TextBox from, TextBox to, ScrollChangedEventArgs e)
        {
            if (_scrollSync || e.VerticalChange == 0 || Current?.Original != from && Current?.Formatted != from)
                return;

            _scrollSync = true;
            try
            {
                to.ScrollToVerticalOffset(e.VerticalOffset);
            }
            finally
            {
                _scrollSync = false;
            }
        }

        private void UpdateHeader(SourceFile file)
        {
            if (file.Caption != null)
            {
                file.Caption.Text = Path.GetFileName(file.Label) + (!file.Valid ? " [error]" : file.Stale ? " [reformat]" : file.Formatted.Text != file.Saved ? " *" : "");
                file.Caption.Foreground = new SolidColorBrush(!file.Valid ? Colors.LightCoral : file.Stale || file.Formatted.Text != file.Saved ? Colors.Gold : Colors.LightGreen);
                file.Node!.ToolTip = file.Error ?? file.Path;
            }

            if (Current == file)
            {
                ErrorText.Items.Clear();
                if (file.SyntaxError is { } syntax && file.Error == syntax.Message)
                {
                    ErrorText.Items.Add(syntax.Diagnostics.Count == 0 ? syntax.Message : syntax.Preview == null ? "Original source syntax errors:" : "Formatted output syntax errors:");
                    foreach (var diagnostic in syntax.Diagnostics)
                        ErrorText.Items.Add(new ListBoxItem
                        {
                            Content = diagnostic.ToString(),
                            Tag = diagnostic
                        });
                }
                else if (file.Error != null)
                {
                    ErrorText.Items.Add(file.Error);
                }

                ErrorText.Visibility = file.Error == null ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        private string? FormatFile(SourceFile file, FormatterOptions options)
        {
            try
            {
                file.Formatted.Text = IsXaml(file.Path ?? file.Label)
                    ? XamlFormatter.Format(file.Original.Text)
                    : CSharpFormatter.Format(file.Original.Text, options);
                file.Valid = true;
                file.Error = null;
                file.SyntaxError = null;
                file.Stale = false;
                UpdateHeader(file);
                return null;
            }
            catch (Exception ex)
            {
                file.Valid = false;
                file.Error = ex.Message;
                file.SyntaxError = ex as CSharpFormatter.SyntaxValidationException;
                file.Formatted.Text = file.SyntaxError?.Preview ?? "";
                UpdateHeader(file);
                return $"{file.Path}: {ex.Message}";
            }
        }

        private void Error_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(ErrorText, source) is ListBoxItem item)
                NavigateError(item);
        }

        private void Error_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && ErrorText.SelectedItem is ListBoxItem item)
            {
                NavigateError(item);
                e.Handled = true;
            }
        }

        private void NavigateError(ListBoxItem item)
        {
            if (Current is not { } file || file.SyntaxError is not { } syntax || item.Tag is not Microsoft.CodeAnalysis.Diagnostic diagnostic || !diagnostic.Location.IsInSource)
                return;

            var editor = syntax.Preview == null ? file.Original : file.Formatted;
            var span = diagnostic.Location.SourceSpan;
            var snapshot = diagnostic.Location.SourceTree?.GetText().ToString();
            if (snapshot != editor.Text)
            {
                StatusText.Text = "Source changed; format again to refresh diagnostics.";
                return;
            }

            var start = Math.Clamp(span.Start, 0, editor.Text.Length);
            var length = Math.Clamp(span.Length, 0, editor.Text.Length - start);
            editor.Focus();
            editor.Select(start, length);
            editor.ScrollToLine(editor.GetLineIndexFromCharacterIndex(start));
            var position = diagnostic.Location.GetLineSpan().StartLinePosition;
            StatusText.Text = $"{diagnostic.Id}: line {position.Line + 1}, column {position.Character + 1}";
        }

        private void SelectFile(SourceFile file)
        {
            Current = file;
            OriginalHost.Content = file.Original;
            FormattedHost.Content = file.Formatted;
            FileNameText.Text = file.Path ?? file.Label;
            UpdateHeader(file);
            if (file.Node != null)
            {
                for (var parent = file.Node.Parent as TreeViewItem; parent != null; parent = parent.Parent as TreeViewItem)
                    parent.IsExpanded = true;

                file.Node.IsSelected = true;
                file.Node.BringIntoView();
            }
        }

        private void Explorer_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (e.NewValue is TreeViewItem { Tag: SourceFile file } && Current != file)
                SelectFile(file);
        }

        private void BuildTree()
        {
            Explorer.Items.Clear();
            var folders = new Dictionary<string, TreeViewItem>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in _files)
            {
                file.Node = null;
                file.Caption = null;
                file.SelectionBox = null;
                if (!file.Label.Contains(SearchBox.Text, StringComparison.OrdinalIgnoreCase) || ModifiedOnly.IsChecked == true && file.Valid && !file.Stale && file.Formatted.Text == file.Saved)
                    continue;

                ItemsControl parent = Explorer;
                var parts = file.Label.Split(new[]
                {
                    '/',
                    '\\'
                }, StringSplitOptions.RemoveEmptyEntries);
                var key = "";
                foreach (var part in parts.SkipLast(1))
                {
                    key += "/" + part;
                    if (!folders.TryGetValue(key, out var folder))
                    {
                        folder = new TreeViewItem
                        {
                            IsExpanded = true,
                            Foreground = Brushes.LightGray
                        };
                        var check = new CheckBox
                        {
                            IsChecked = true,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(0, 0, 5, 0)
                        };

                        var prefix = key.TrimStart('/') + "/";
                        check.Checked += (_, _) => SetFolderChecked(prefix, true);
                        check.Unchecked += (_, _) => SetFolderChecked(prefix, false);
                        var folderHeader = new StackPanel
                        {
                            Orientation = Orientation.Horizontal,
                            Background = Brushes.Transparent
                        };

                        folderHeader.Children.Add(check);
                        folderHeader.Children.Add(new TextBlock
                        {
                            Text = part,
                            Foreground = Brushes.LightGray,
                            VerticalAlignment = VerticalAlignment.Center
                        });
                        folder.Header = folderHeader;
                        parent.Items.Add(folder);
                        folders.Add(key, folder);
                    }

                    parent = folder;
                }

                var caption = new TextBlock();
                var box = new CheckBox
                {
                    IsChecked = file.Checked,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 5, 0)
                };

                caption.VerticalAlignment = VerticalAlignment.Center;
                box.Checked += (_, _) => file.Checked = true;
                box.Unchecked += (_, _) => file.Checked = false;
                var header = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Background = Brushes.Transparent
                };

                header.Children.Add(box);
                header.Children.Add(caption);
                var node = new TreeViewItem
                {
                    Header = header,
                    Tag = file
                };

                caption.MouseLeftButtonDown += (_, e) =>
                {
                    SelectFile(file);
                    node.Focus();
                    e.Handled = true;
                    if (e.ClickCount == 2 && ErrorText.Items.OfType<ListBoxItem>().FirstOrDefault() is { } first)
                        NavigateError(first);
                };
                file.SelectionBox = box;
                file.Node = node;
                file.Caption = caption;
                parent.Items.Add(node);
                UpdateHeader(file);
            }
        }

        private void SetFolderChecked(string prefix, bool value)
        {
            foreach (var file in _files.Where(f => f.Label.Replace('\\', '/').StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            {
                file.Checked = value;
                if (file.SelectionBox is { } box)
                    box.IsChecked = value;
            }
        }

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            if (Explorer != null)
                BuildTree();
        }

        private static void ExpandNodes(ItemsControl parent, bool expanded)
        {
            foreach (var node in parent.Items.OfType<TreeViewItem>())
            {
                node.IsExpanded = expanded;
                ExpandNodes(node, expanded);
            }
        }

        private void Expand_Click(object sender, RoutedEventArgs e) => ExpandNodes(Explorer, true);

        private void Collapse_Click(object sender, RoutedEventArgs e) => ExpandNodes(Explorer, false);

        private void RevealError(SourceFile file)
        {
            SearchBox.Clear();
            BuildTree();
            SelectFile(file);
        }

        private void NextError_Click(object sender, RoutedEventArgs e)
        {
            var errors = _files.Where(f => f.Error != null).ToList();
            if (errors.Count > 0)
                RevealError(errors[(errors.IndexOf(Current!) + 1) % errors.Count]);
        }

        private void RevertFile(SourceFile file)
        {
            file.Original.Text = file.Saved;
            file.Formatted.Text = file.Saved;
            file.Stale = true;
            file.Error = null;
            file.SyntaxError = null;
            file.Valid = true;
            UpdateHeader(file);
        }

        private void Revert_Click(object sender, RoutedEventArgs e)
        {
            if (Current != null)
                RevertFile(Current);
        }

        private void RevertAll_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, "Discard all previews and edits?", "Revert", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                foreach (var file in _files)
                    RevertFile(file);
        }

        private void Open_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Source files (*.cs;*.xaml)|*.cs;*.xaml|C# files (*.cs)|*.cs|XAML files (*.xaml)|*.xaml",
                Multiselect = true
            };

            if (dialog.ShowDialog() == true)
                LoadPaths(dialog.FileNames);
        }

        private void OpenFolder_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog();
            if (dialog.ShowDialog() == true)
                LoadPaths(new[]
                {
                    dialog.FolderName
                });
        }

        private static bool IsXaml(string path)
        {
            return path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsSource(string path)
        {
            return IsXaml(path) || path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase);
        }

        private static IEnumerable<string> Scan(string folder)
        {
            foreach (var file in Directory.EnumerateFiles(folder).Where(IsSource))
                if (!file.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase) && !file.EndsWith(".g.i.cs", StringComparison.OrdinalIgnoreCase) && !file.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase))
                    yield return file;

            foreach (var child in Directory.EnumerateDirectories(folder))
            {
                if (new[]
                {
                    "bin",
                    "obj",
                    ".git",
                    ".vs"
                }.Contains(Path.GetFileName(child), StringComparer.OrdinalIgnoreCase) || File.GetAttributes(child).HasFlag(FileAttributes.ReparsePoint))
                    continue;

                foreach (var file in Scan(child))
                    yield return file;
            }
        }

        private void LoadPaths(IEnumerable<string> paths)
        {
            if (_files.Any(f => f.Stale || f.Valid && f.Formatted.Text != f.Saved) && MessageBox.Show(this, "Discard unsaved changes and open new files?", "Open", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                return;

            var entries = new List<(string Path, string Label, string Text)>();
            var errors = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in paths)
            {
                try
                {
                    var folder = Directory.Exists(path);
                    foreach (var file in (folder ? Scan(path) : new[]
                    {
                        path
                    }).OrderBy(x => x))
                    {
                        if (!IsSource(file) || !seen.Add(Path.GetFullPath(file)))
                            continue;

                        try
                        {
                            entries.Add((file, folder ? Path.Combine(new DirectoryInfo(path).Name, Path.GetRelativePath(path, file)) : Path.GetFileName(file), File.ReadAllText(file)));
                        }
                        catch (Exception ex)
                        {
                            errors.Add($"{file}: {ex.Message}");
                        }
                    }
                }
                catch (Exception ex)
                {
                    errors.Add($"{path}: {ex.Message}");
                }
            }

            if (entries.Count > 0)
            {
                _sync = true;
                try
                {
                    Current = null;
                    OriginalHost.Content = null;
                    FormattedHost.Content = null;
                    _files.Clear();
                    foreach (var entry in entries)
                        AddFile(entry.Path, entry.Label, entry.Text);

                    BuildTree();
                    SelectFile(_files.FirstOrDefault(f => !f.Valid) ?? _files[0]);
                }
                finally
                {
                    _sync = false;
                }
            }

            StatusText.Text = $"Loaded {entries.Count}; {_files.Count(f => !f.Valid)} formatting errors";
            ShowErrors(errors);
        }

        private void Format_Click(object sender, RoutedEventArgs e)
        {
            if (Current is not { } file)
                return;

            var error = FormatFile(file, GetOptions());
            StatusText.Text = error ?? "Formatted";
        }

        private void FormatAll_Click(object sender, RoutedEventArgs e)
        {
            var options = GetOptions();
            var errors = _files.Select(f => FormatFile(f, options)).OfType<string>().ToList();
            StatusText.Text = $"Formatted {_files.Count - errors.Count} of {_files.Count}";
            if (_files.FirstOrDefault(f => !f.Valid) is { } failed)
                RevealError(failed);
        }

        private void Copy_Click(object sender, RoutedEventArgs e)
        {
            if (Current is { Valid: true, Stale: false } file && file.Formatted.Text.Length > 0)
                Clipboard.SetText(file.Formatted.Text);
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (Current is not { } file)
                return;

            if (file.Path is null)
            {
                SaveAs_Click(sender, e);
                return;
            }

            try
            {
                SaveFile(file, file.Path);
                StatusText.Text = "Saved " + file.Path;
            }
            catch (Exception ex)
            {
                file.Error = ex.Message;
                RevealError(file);
            }
        }

        private void SaveAs_Click(object sender, RoutedEventArgs e)
        {
            if (Current is not { } file)
                return;

            var dialog = new SaveFileDialog
            {
                Filter = IsXaml(file.Path ?? file.Label) ? "XAML files (*.xaml)|*.xaml" : "C# files (*.cs)|*.cs",
                DefaultExt = IsXaml(file.Path ?? file.Label) ? ".xaml" : ".cs",
                FileName = Path.GetFileName(file.Path) ?? file.Label
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                SaveFile(file, dialog.FileName);
                FileNameText.Text = file.Path;
            }
            catch (Exception ex)
            {
                file.Error = ex.Message;
                RevealError(file);
            }
        }

        private void SaveFile(SourceFile file, string path)
        {
            if (!file.Valid || file.Stale)
                throw new InvalidOperationException("Format the source successfully before saving.");

            if (file.Path == path && File.ReadAllText(path) != file.Saved)
                throw new IOException("File changed on disk: " + path);

            if (File.Exists(path) && File.ReadAllText(path) == file.Formatted.Text)
            {
                file.Path = path;
                file.Saved = file.Formatted.Text;
                file.Original.Text = file.Saved;
                file.Stale = false;
                UpdateHeader(file);
                return;
            }

            if (BackupOption.IsChecked == true && File.Exists(path))
                File.Copy(path, path + "." + Guid.NewGuid().ToString("N") + ".bak");

            File.WriteAllText(path, file.Formatted.Text);
            file.Path = path;
            file.Saved = file.Formatted.Text;
            file.Original.Text = file.Saved;
            file.Stale = false;
            UpdateHeader(file);
        }

        private void SaveAll_Click(object sender, RoutedEventArgs e)
        {
            SaveBatch(false);
        }

        private void SaveChecked_Click(object sender, RoutedEventArgs e) => SaveBatch(true);

        private void SaveBatch(bool checkedOnly)
        {
            var pending = _files.Where(f => (!checkedOnly || f.Checked) && f.Path != null && f.Valid && !f.Stale && f.Formatted.Text != f.Saved).ToList();
            if (pending.Count == 0)
            {
                StatusText.Text = "No formatted changes to save";
                return;
            }

            if (MessageBox.Show(this, $"Overwrite {pending.Count} source files?", "Save All", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                return;

            var errors = new List<string>();
            foreach (var file in pending)
            {
                try
                {
                    SaveFile(file, file.Path!);
                }
                catch (Exception ex)
                {
                    file.Error = ex.Message;
                    UpdateHeader(file);
                    errors.Add($"{file.Path}: {ex.Message}");
                }
            }

            StatusText.Text = $"Saved {pending.Count - errors.Count} of {pending.Count}; invalid or stale files skipped";
            if (pending.FirstOrDefault(f => f.Error != null) is { } failed)
                RevealError(failed);

            ShowErrors(errors);
        }

        private void ShowErrors(List<string> errors)
        {
            if (errors.Count > 0)
                MessageBox.Show(this, string.Join(Environment.NewLine, errors), "Jolly C# Formatter", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void Window_PreviewDragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        private void Window_PreviewDrop(object sender, DragEventArgs e)
        {
            if (e.Data.GetData(DataFormats.FileDrop) is string[] paths)
                LoadPaths(paths);

            e.Handled = true;
        }
    }
}
