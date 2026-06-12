using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using System.IO;
using System.Text.Json;
using ICSharpCode.AvalonEdit.Highlighting;

namespace CSK
{
    public partial class MainWindow : Window
    {
        private List<Snippet> _snippets;
        private bool _isUpdatingFields = false;
        private bool _isDarkTheme = false;

        private readonly SolidColorBrush LightBackground = new SolidColorBrush(Colors.White);
        private readonly SolidColorBrush DarkBackground = new SolidColorBrush(Color.FromRgb(30, 30, 30));
        private readonly SolidColorBrush LightText = new SolidColorBrush(Colors.Black);
        private readonly SolidColorBrush DarkText = new SolidColorBrush(Colors.White);
        private readonly SolidColorBrush LightEditorBackground = new SolidColorBrush(Colors.White);
        private readonly SolidColorBrush DarkEditorBackground = new SolidColorBrush(Color.FromRgb(40, 40, 40));

        public MainWindow()
        {
            InitializeComponent();
            _snippets = SnippetStorage.Load();
            CodeEditor.SyntaxHighlighting = HighlightingManager.Instance.GetDefinition("C#");
            UpdateListBox();
            SearchPlaceholder.Visibility = Visibility.Visible;
        }

        private void UpdateSyntaxHighlighting(string language)
        {
            if (string.IsNullOrEmpty(language))
            {
                CodeEditor.SyntaxHighlighting = null;
                return;
            }

            var languageMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "c#", "C#" },
                { "csharp", "C#" },
                { "cs", "C#" },
                { "java", "Java" },
                { "javascript", "JavaScript" },
                { "js", "JavaScript" },
                { "python", "Python" },
                { "py", "Python" },
                { "html", "HTML" },
                { "css", "CSS" },
                { "xml", "XML" },
                { "json", "JavaScript" },
                { "sql", "SQL" },
                { "cpp", "C++" },
                { "c++", "C++" },
                { "php", "PHP" },
                { "ruby", "Ruby" },
                { "vb", "VBNET" },
                { "vb.net", "VBNET" },
                { "xaml", "XML" },
                { "markdown", "Markdown" },
                { "typescript", "JavaScript" },
                { "ts", "JavaScript" },
                { "dart", "Dart" }
            };

            if (languageMap.TryGetValue(language.ToLower(), out string highlightingName))
            {
                var highlighting = HighlightingManager.Instance.GetDefinition(highlightingName);
                CodeEditor.SyntaxHighlighting = highlighting;
            }
            else
            {
                CodeEditor.SyntaxHighlighting = null;
            }
        }

        // Drag & Drop

        private void Window_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effects = DragDropEffects.Copy;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        private void Window_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files.Length > 0)
                {
                    LoadFilesAsSnippets(files);
                }
            }
        }

        private void CodeEditor_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files.Length > 0)
                {
                    LoadFilesAsSnippets(files);
                }
            }
            else if (e.Data.GetDataPresent(DataFormats.Text))
            {
                string text = (string)e.Data.GetData(DataFormats.Text);
                int caretIndex = CodeEditor.CaretOffset;
                CodeEditor.Document.Insert(caretIndex, text);
            }
        }

        private void LoadFilesAsSnippets(string[] files)
        {
            foreach (string filePath in files)
            {
                try
                {
                    string code = File.ReadAllText(filePath);
                    string fileName = Path.GetFileNameWithoutExtension(filePath);
                    string extension = Path.GetExtension(filePath).TrimStart('.').ToUpper();

                    var snippet = new Snippet
                    {
                        Title = fileName,
                        Language = GetLanguageFromExtension(extension),
                        Code = code,
                        CreatedAt = DateTime.Now,
                        ModifiedAt = DateTime.Now,
                    };

                    _snippets.Add(snippet);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки файла {filePath}: {ex.Message}",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }

            SnippetStorage.Save(_snippets);
            UpdateListBox(SearchTextBox.Text);

            if (_snippets.Any())
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    SnippetsListBox.SelectedIndex = _snippets.Count - 1;
                    SnippetsListBox.ScrollIntoView(SnippetsListBox.SelectedItem);
                }), System.Windows.Threading.DispatcherPriority.Background);
            }

            ShowStatusMessage($"Загружено файлов: {files.Length}");
        }

        private string GetLanguageFromExtension(string extension)
        {
            var extensionMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "CS", "C#" },
                { "JAVA", "Java" },
                { "JS", "JavaScript" },
                { "PY", "Python" },
                { "HTML", "HTML" },
                { "HTM", "HTML" },
                { "CSS", "CSS" },
                { "XML", "XML" },
                { "JSON", "JSON" },
                { "SQL", "SQL" },
                { "CPP", "C++" },
                { "C", "C" },
                { "PHP", "PHP" },
                { "RB", "Ruby" },
                { "VB", "VB.NET" },
                { "XAML", "XAML" },
                { "MD", "Markdown" },
                { "TS", "TypeScript" },
                { "TXT", "Text" },
                { "DART", "Dart" }
            };

            return extensionMap.TryGetValue(extension, out string language) ? language : extension;
        }

        // Форматирование

        private void FormatCodeButton_Click(object sender, RoutedEventArgs e)
        {
            FormatCurrentCode();
        }

        private void FormatCode_Click(object sender, RoutedEventArgs e)
        {
            FormatCurrentCode();
        }

        private void FormatCurrentCode()
        {
            if (SnippetsListBox.SelectedItem is Snippet selectedSnippet)
            {
                string formattedCode = BasicCodeFormatter.Format(CodeEditor.Text, selectedSnippet.Language);
                CodeEditor.Text = formattedCode;
                ShowStatusMessage("Код отформатирован");
            }
        }

        private void ThemeToggle_Changed(object sender, RoutedEventArgs e)
        {
            _isDarkTheme = ThemeToggleCheckBox.IsChecked == true;
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            if (_isDarkTheme)
            {
                this.Background = DarkBackground;
                this.Foreground = DarkText;

                CodeEditor.Background = DarkEditorBackground;
                CodeEditor.Foreground = new SolidColorBrush(Color.FromRgb(220, 220, 220));
                CodeEditor.LineNumbersForeground = new SolidColorBrush(Colors.Gray);

                SnippetsListBox.Background = DarkEditorBackground;
                SnippetsListBox.Foreground = new SolidColorBrush(Color.FromRgb(220, 220, 220));

                TitleTextBox.Background = DarkEditorBackground;
                TitleTextBox.Foreground = new SolidColorBrush(Color.FromRgb(220, 220, 220));
                TitleTextBox.BorderBrush = new SolidColorBrush(Color.FromRgb(80, 80, 80));

                LanguageTextBox.Background = DarkEditorBackground;
                LanguageTextBox.Foreground = new SolidColorBrush(Color.FromRgb(220, 220, 220));
                LanguageTextBox.BorderBrush = new SolidColorBrush(Color.FromRgb(80, 80, 80));

                SearchTextBox.Background = DarkEditorBackground;
                SearchTextBox.Foreground = new SolidColorBrush(Color.FromRgb(220, 220, 220));
                SearchTextBox.BorderBrush = new SolidColorBrush(Color.FromRgb(80, 80, 80));

                NewTagTextBox.Background = DarkEditorBackground;
                NewTagTextBox.Foreground = new SolidColorBrush(Color.FromRgb(220, 220, 220));
                NewTagTextBox.BorderBrush = new SolidColorBrush(Color.FromRgb(80, 80, 80));

                UpdateButtonsTheme(DarkEditorBackground, new SolidColorBrush(Color.FromRgb(220, 220, 220)));

                SearchPlaceholder.Foreground = new SolidColorBrush(Colors.Gray);
                TagsLabel.Foreground = new SolidColorBrush(Color.FromRgb(220, 220, 220));

                FavoritesFilterCheckBox.Foreground = new SolidColorBrush(Color.FromRgb(220, 220, 220));
                ThemeToggleCheckBox.Foreground = new SolidColorBrush(Color.FromRgb(220, 220, 220));

                if (SnippetsListBox.SelectedItem is Snippet selectedSnippet)
                {
                    UpdateSyntaxHighlighting(selectedSnippet.Language);
                }
            }
            else
            {
                this.Background = LightBackground;
                this.Foreground = LightText;

                CodeEditor.Background = LightEditorBackground;
                CodeEditor.Foreground = LightText;
                CodeEditor.LineNumbersForeground = new SolidColorBrush(Colors.Gray);

                SnippetsListBox.Background = LightBackground;
                SnippetsListBox.Foreground = LightText;

                TitleTextBox.Background = LightBackground;
                TitleTextBox.Foreground = LightText;
                TitleTextBox.BorderBrush = new SolidColorBrush(Colors.LightGray);

                LanguageTextBox.Background = LightBackground;
                LanguageTextBox.Foreground = new SolidColorBrush(Colors.Gray);
                LanguageTextBox.BorderBrush = new SolidColorBrush(Colors.LightGray);

                SearchTextBox.Background = LightBackground;
                SearchTextBox.Foreground = LightText;
                SearchTextBox.BorderBrush = new SolidColorBrush(Colors.LightGray);

                NewTagTextBox.Background = LightBackground;
                NewTagTextBox.Foreground = LightText;
                NewTagTextBox.BorderBrush = new SolidColorBrush(Colors.LightGray);

                UpdateButtonsTheme(new SolidColorBrush(Colors.AliceBlue), LightText);

                SearchPlaceholder.Foreground = new SolidColorBrush(Colors.Gray);
                TagsLabel.Foreground = LightText;

                FavoritesFilterCheckBox.Foreground = LightText;
                ThemeToggleCheckBox.Foreground = LightText;

                if (SnippetsListBox.SelectedItem is Snippet selectedSnippet)
                {
                    UpdateSyntaxHighlighting(selectedSnippet.Language);
                }
            }
        }

        private void UpdateButtonsTheme(SolidColorBrush background, SolidColorBrush foreground)
        {
            var buttons = new[] { AddButton, DeleteButton, CopyButton, SaveButton, ExportButton, ImportButton, AddTagBtn };
            foreach (var button in buttons)
            {
                button.Background = background;
                button.Foreground = foreground;
                button.BorderBrush = new SolidColorBrush(Color.FromRgb(80, 80, 80));
            }
        }

        private void UpdateFields(Snippet snippet)
        {
            _isUpdatingFields = true;
            TitleTextBox.Text = snippet.Title;
            LanguageTextBox.Text = snippet.Language;
            CodeEditor.Text = snippet.Code;
            UpdateFavoriteButton(snippet);
            UpdateSyntaxHighlighting(snippet.Language);
            UpdateTagsDisplay(snippet);
            _isUpdatingFields = false;
        }

        private void UpdateListBox(string searchFilter = null)
        {
            var filteredSnippets = _snippets.AsEnumerable();

            if (FavoritesFilterCheckBox.IsChecked == true)
            {
                filteredSnippets = filteredSnippets.Where(s => s.IsFavorite);
            }

            if (!string.IsNullOrWhiteSpace(searchFilter))
            {
                filteredSnippets = filteredSnippets.Where(s =>
                    s.Title.Contains(searchFilter, StringComparison.OrdinalIgnoreCase) ||
                    s.Language.Contains(searchFilter, StringComparison.OrdinalIgnoreCase) ||
                    s.Tags.Any(t => t.Contains(searchFilter, StringComparison.OrdinalIgnoreCase))
                );
            }

            SnippetsListBox.ItemsSource = null;
            SnippetsListBox.ItemsSource = filteredSnippets.ToList();
        }

        private void UpdateFavoriteButton(Snippet snippet)
        {
            if (snippet.IsFavorite)
            {
                ToggleFavoriteButton.Content = "⭐";
                ToggleFavoriteButton.Foreground = System.Windows.Media.Brushes.Gold;
                ToggleFavoriteButton.ToolTip = "Убрать из избранного";
            }
            else
            {
                ToggleFavoriteButton.Content = "☆";
                ToggleFavoriteButton.Foreground = _isDarkTheme
                    ? new SolidColorBrush(Color.FromRgb(220, 220, 220))
                    : System.Windows.Media.Brushes.Gray;
                ToggleFavoriteButton.ToolTip = "Добавить в избранное";
            }
        }

        private void ToggleFavorite(Snippet snippet)
        {
            if (snippet == null) return;

            snippet.IsFavorite = !snippet.IsFavorite;
            UpdateFavoriteButton(snippet);
            UpdateListBox(SearchTextBox.Text);

            string message = snippet.IsFavorite
                ? $"⭐ \"{snippet.Title}\" добавлен в избранное"
                : $"\"{snippet.Title}\" убран из избранного";

            ShowStatusMessage(message);
        }

        private void SnippetsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SnippetsListBox.SelectedItem is Snippet selectedSnippet)
            {
                UpdateFields(selectedSnippet);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (SnippetsListBox.SelectedItem is Snippet selectedSnippet)
            {
                selectedSnippet.Title = TitleTextBox.Text;
                selectedSnippet.Language = LanguageTextBox.Text;
                selectedSnippet.Code = CodeEditor.Text;
                selectedSnippet.ModifiedAt = DateTime.Now;

                SnippetStorage.Save(_snippets);
                UpdateSyntaxHighlighting(selectedSnippet.Language);
                UpdateListBox(SearchTextBox.Text);

                ShowStatusMessage("Изменения сохранены!");
            }
        }

        private void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(CodeEditor.Text))
            {
                Clipboard.SetText(CodeEditor.Text);
                ShowStatusMessage("Код скопирован в буфер обмена");
            }
        }

        // Теги
        private void UpdateTagsDisplay(Snippet snippet)
        {
            var itemsToRemove = TagsPanel.Children
                .OfType<FrameworkElement>()
                .Where(e => e is Border)
                .ToList();

            foreach (var item in itemsToRemove)
            {
                TagsPanel.Children.Remove(item);
            }

            foreach (var tag in snippet.Tags)
            {
                var tagBorder = new Border
                {
                    Background = System.Windows.Media.Brushes.LightGray,
                    CornerRadius = new CornerRadius(10),
                    Margin = new Thickness(2),
                    Padding = new Thickness(8, 2, 8, 2)
                };

                var tagStack = new StackPanel { Orientation = Orientation.Horizontal };

                var tagText = new TextBlock
                {
                    Text = tag,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = _isDarkTheme
                ? new SolidColorBrush(Color.FromRgb(220, 220, 220))
                : System.Windows.Media.Brushes.Black
                };

                var removeBtn = new Button
                {
                    Content = "❌",
                    Background = System.Windows.Media.Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    FontSize = 10,
                    Padding = new Thickness(5, 0, 0, 0),
                    Cursor = Cursors.Hand,
                    Foreground = _isDarkTheme
                ? new SolidColorBrush(Color.FromRgb(220, 220, 220))
                : System.Windows.Media.Brushes.Black
                };

                removeBtn.Click += (s, e) => RemoveTag(snippet, tag);

                tagStack.Children.Add(tagText);
                tagStack.Children.Add(removeBtn);
                tagBorder.Child = tagStack;

                TagsPanel.Children.Insert(TagsPanel.Children.Count - 2, tagBorder);
            }
        }

        private void RemoveTag(Snippet snippet, string tag)
        {
            snippet.Tags.Remove(tag);
            UpdateTagsDisplay(snippet);
        }

        private void AddTag(Snippet snippet, string tag)
        {
            if (string.IsNullOrEmpty(tag)) return;

            tag = tag.Trim().ToLower();
            if (!snippet.Tags.Contains(tag))
            {
                snippet.Tags.Add(tag);
                UpdateTagsDisplay(snippet);
            }
            NewTagTextBox.Text = string.Empty;
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            SearchPlaceholder.Visibility = string.IsNullOrEmpty(SearchTextBox.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;

            UpdateListBox(SearchTextBox.Text);
        }

        private void FavoritesFilterCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            UpdateListBox(SearchTextBox.Text);
        }

        private void ToggleFavoriteButton_Click(object sender, RoutedEventArgs e)
        {
            if (SnippetsListBox.SelectedItem is Snippet selectedSnippet)
            {
                ToggleFavorite(selectedSnippet);
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var newSnippet = new Snippet
            {
                Title = "Новый сниппет",
                Language = "C#",
                Code = "// Вставьте код сюда"
            };

            _snippets.Add(newSnippet);
            UpdateListBox(SearchTextBox.Text);

            Dispatcher.BeginInvoke(new Action(() =>
            {
                SnippetsListBox.SelectedItem = newSnippet;
                SnippetsListBox.ScrollIntoView(newSnippet);
            }), System.Windows.Threading.DispatcherPriority.Background);
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            DeleteSelectedSnippet();
        }

        private void DeleteSelectedSnippet()
        {
            if (SnippetsListBox.SelectedItem is Snippet selectedSnippet)
            {
                var result = MessageBox.Show(
                    $"Точно удалить \"{selectedSnippet.Title}\"?",
                    "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    _snippets.Remove(selectedSnippet);
                    SnippetStorage.Save(_snippets);
                    UpdateListBox(SearchTextBox.Text);

                    if (_snippets.Any())
                    {
                        SnippetsListBox.SelectedIndex = 0;
                    }
                    else
                    {
                        ClearFields();
                    }

                    ShowStatusMessage($"Сниппет \"{selectedSnippet.Title}\" удален");
                }
            }
        }
        private void CodeEditor_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (CodeEditor.ExtentHeight > CodeEditor.ViewportHeight)
            {
                double newOffset = CodeEditor.VerticalOffset - (e.Delta / 2);
                newOffset = Math.Max(0, Math.Min(newOffset, CodeEditor.ExtentHeight - CodeEditor.ViewportHeight));
                CodeEditor.ScrollToVerticalOffset(newOffset);
                e.Handled = true;
            }
        }

        private void ClearFields()
        {
            TitleTextBox.Text = string.Empty;
            LanguageTextBox.Text = string.Empty;
            CodeEditor.Text = string.Empty;
            ToggleFavoriteButton.Content = "☆";

            var itemToRemove = TagsPanel.Children
                .OfType<FrameworkElement>()
                .Where(e => e is Border)
                .ToList();

            foreach (var item in itemToRemove)
            {
                TagsPanel.Children.Remove(item);
            }
        }

        // Контекстное меню
        private void ToggleFavorite_Click(object sender, RoutedEventArgs e)
        {
            if (SnippetsListBox.SelectedItem is Snippet selectedSnippet)
            {
                ToggleFavorite(selectedSnippet);
            }
        }

        private void CopyFromContextMenu_Click(object sender, RoutedEventArgs e)
        {
            if (SnippetsListBox.SelectedItem is Snippet selectedSnippet)
            {
                Clipboard.SetText(selectedSnippet.Code);
                ShowStatusMessage($"Код сниппета \"{selectedSnippet.Title}\" скопирован");
            }
        }

        private void DuplicateSnippet_Click(object sender, RoutedEventArgs e)
        {
            if (SnippetsListBox.SelectedItem is Snippet selectedSnippet)
            {
                var duplicatedSnippet = new Snippet
                {
                    Title = $"{selectedSnippet.Title} (копия)",
                    Language = selectedSnippet.Language,
                    Code = selectedSnippet.Code,
                    Tags = new List<string>(selectedSnippet.Tags),
                    IsFavorite = false,
                    CreatedAt = DateTime.Now,
                    ModifiedAt = DateTime.Now
                };

                _snippets.Add(duplicatedSnippet);
                SnippetStorage.Save(_snippets);
                UpdateListBox(SearchTextBox.Text);

                Dispatcher.BeginInvoke(new Action(() =>
                {
                    SnippetsListBox.SelectedItem = duplicatedSnippet;
                    SnippetsListBox.ScrollIntoView(duplicatedSnippet);
                }), System.Windows.Threading.DispatcherPriority.Background);

                ShowStatusMessage($"Сниппет \"{selectedSnippet.Title}\" дублирован");
            }
        }

        private void ExportSingleSnippet_Click(object sender, RoutedEventArgs e)
        {
            if (SnippetsListBox.SelectedItem is Snippet selectedSnippet)
            {
                var dialog = new SaveFileDialog
                {
                    Filter = "Json файлы (*.json)|*.json",
                    DefaultExt = "json",
                    FileName = $"snippet_{selectedSnippet.Title}_{DateTime.Now:yyyyMMdd_HHmm}.json"
                };

                if (dialog.ShowDialog() == true)
                {
                    var options = new JsonSerializerOptions { WriteIndented = true };
                    string json = JsonSerializer.Serialize(selectedSnippet, options);
                    File.WriteAllText(dialog.FileName, json);

                    ShowStatusMessage($"Сниппет экспортирован в {dialog.FileName}");
                }
            }
        }

        private void DeleteFromContextMenu_Click(object sender, RoutedEventArgs e)
        {
            DeleteSelectedSnippet();
        }

        // Экспорт/Импорт
        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "JSON файлы (*.json)|*.json",
                DefaultExt = "json",
                FileName = $"snippets_export_{DateTime.Now:yyyyMMdd_HHmmss}.json"
            };

            if (dialog.ShowDialog() == true)
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(_snippets, options);
                File.WriteAllText(dialog.FileName, json);

                ShowStatusMessage($"Сниппеты экспортированы в {dialog.FileName}");
            }
        }

        private void ImportButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "JSON файлы (*.json)|*.json",
                DefaultExt = "json",
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    string json = File.ReadAllText(dialog.FileName);
                    var importedSnippets = JsonSerializer.Deserialize<List<Snippet>>(json);

                    if (importedSnippets != null && importedSnippets.Any())
                    {
                        var result = MessageBox.Show(
                                     $"Найдено {importedSnippets.Count} сниппетов. Добавить?",
                                     "Импорт", MessageBoxButton.YesNoCancel,
                                     MessageBoxImage.Question);

                        if (result == MessageBoxResult.Yes)
                        {
                            _snippets.AddRange(importedSnippets);
                        }
                        else if (result == MessageBoxResult.No)
                        {
                            _snippets = importedSnippets;
                        }
                        else
                        {
                            return;
                        }

                        SnippetStorage.Save(_snippets);
                        UpdateListBox(SearchTextBox.Text);

                        ShowStatusMessage($"Импортировано {importedSnippets.Count} сниппетов");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка импорта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Теги
        private void NewTagTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && SnippetsListBox.SelectedItem is Snippet snippet)
            {
                AddTag(snippet, NewTagTextBox.Text);
            }
        }

        private void AddTagButton_Click(object sender, RoutedEventArgs e)
        {
            if (SnippetsListBox.SelectedItem is Snippet snippet)
            {
                AddTag(snippet, NewTagTextBox.Text);
            }
        }

        // Закрытие окна
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_isUpdatingFields)
            {
                if (SnippetsListBox.SelectedItem is Snippet selectedSnippet)
                {
                    selectedSnippet.Title = TitleTextBox.Text;
                    selectedSnippet.Language = LanguageTextBox.Text;
                    selectedSnippet.Code = CodeEditor.Text;
                    selectedSnippet.ModifiedAt = DateTime.Now;
                }
            }

            SnippetStorage.Save(_snippets);
        }

        private void ShowStatusMessage(string message)
        {
            Title = $"CSK - {message}";

            var timer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(3)
            };
            timer.Tick += (s, args) =>
            {
                Title = "CSK - Менеджер сниппетов";
                timer.Stop();
            };
            timer.Start();
        }
    }
}