using Microsoft.Win32;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MW4CamoStudio;

public partial class MainWindow : Window
{
    private readonly LibraryService _libraryService = new();
    private LibraryData _data = new();
    private CamoItem? _selected;
    private string _filter = "all";
    private bool _loadingNotes;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _data = _libraryService.Load();
        _data.Camos ??= [];
        _data.Collections ??= [];
        _data.Camos = _data.Camos.Where(c => !string.IsNullOrWhiteSpace(c.ImagePath) && File.Exists(c.ImagePath)).ToList();

        CollectionPicker.ItemsSource = _data.Collections;
        if (_data.Collections.Count > 0)
            CollectionPicker.SelectedIndex = 0;
        RefreshGallery();
        UpdateSelection(null);
    }

    private void Window_Closing(object? sender, CancelEventArgs e) => Save();

    private void Save()
    {
        try { _libraryService.Save(_data); }
        catch (Exception ex)
        {
            MessageBox.Show("The local library could not be saved.\n\n" + ex.Message,
                "Warzone Camo Studio", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RefreshGallery()
    {
        GalleryPanel.Children.Clear();
        var query = SearchBox?.Text?.Trim() ?? "";
        IEnumerable<CamoItem> items = _data.Camos;

        if (_filter == "favorites")
            items = items.Where(c => c.IsFavorite);
        else if (_filter == "collection" && CollectionPicker.SelectedItem is CamoCollection collection)
            items = items.Where(c => collection.CamoIds.Contains(c.Id));

        if (!string.IsNullOrWhiteSpace(query))
            items = items.Where(c => c.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                || (c.Notes ?? "").Contains(query, StringComparison.OrdinalIgnoreCase));

        var visible = items.OrderByDescending(c => c.AddedUtc).ToList();
        CountText.Text = $"{visible.Count} IMAGE{(visible.Count == 1 ? "" : "S")}";

        if (visible.Count == 0)
        {
            var empty = new StackPanel { Margin = new Thickness(20), Width = 480 };
            empty.Children.Add(new TextBlock
            {
                Text = _data.Camos.Count == 0 ? "Your library is empty" : "No images found",
                FontSize = 21, FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White, Margin = new Thickness(0, 18, 0, 7)
            });
            empty.Children.Add(new TextBlock
            {
                Text = _data.Camos.Count == 0
                    ? "Import your own camo artwork to build a private preview library."
                    : "Try another search, or switch to All camos.",
                FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(145, 160, 174)),
                TextWrapping = TextWrapping.Wrap
            });
            GalleryPanel.Children.Add(empty);
            return;
        }

        foreach (var item in visible)
            GalleryPanel.Children.Add(CreateCamoCard(item));
    }

    private Border CreateCamoCard(CamoItem item)
    {
        var card = new Border
        {
            Width = 216,
            Margin = new Thickness(0, 0, 13, 13),
            Padding = new Thickness(9),
            CornerRadius = new CornerRadius(10),
            Background = new SolidColorBrush(Color.FromRgb(23, 34, 46)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(43, 58, 73)),
            BorderThickness = new Thickness(1),
            Cursor = Cursors.Hand,
            Tag = item
        };

        var stack = new StackPanel();
        var imageFrame = new Border
        {
            Height = 132,
            Background = new SolidColorBrush(Color.FromRgb(10, 15, 20)),
            CornerRadius = new CornerRadius(7),
            ClipToBounds = true
        };
        var image = new Image { Stretch = Stretch.UniformToFill };
        TrySetImage(image, item.ImagePath);
        imageFrame.Child = image;
        stack.Children.Add(imageFrame);

        var nameRow = new DockPanel { Margin = new Thickness(1, 10, 1, 0) };
        var star = new TextBlock
        {
            Text = item.IsFavorite ? "★" : "☆",
            Foreground = new SolidColorBrush(Color.FromRgb(184, 243, 106)),
            FontSize = 16, Margin = new Thickness(7, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        DockPanel.SetDock(star, Dock.Right);
        nameRow.Children.Add(star);
        nameRow.Children.Add(new TextBlock
        {
            Text = item.Name, FontSize = 12, FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White, TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        });
        stack.Children.Add(nameRow);
        stack.Children.Add(new TextBlock
        {
            Text = "OPEN PREVIEW  →", FontSize = 9, FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(145, 160, 174)),
            Margin = new Thickness(1, 7, 0, 1)
        });

        card.Child = stack;
        card.MouseLeftButtonUp += (_, _) => UpdateSelection(item);
        return card;
    }

    private static void TrySetImage(Image target, string path)
    {
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();
            target.Source = bitmap;
        }
        catch
        {
            target.Source = null;
        }
    }

    private void UpdateSelection(CamoItem? item)
    {
        _selected = item;
        if (item is null)
        {
            PreviewImage.Source = null;
            SelectedName.Text = "Select an image";
            SelectedFile.Text = "Import a PNG or JPG to get started.";
            _loadingNotes = true;
            NotesBox.Text = "";
            _loadingNotes = false;
            NotesBox.IsEnabled = false;
            FavoriteButton.IsEnabled = false;
            WeaponPreviewButton.IsEnabled = false;
            ExportImageButton.IsEnabled = false;
            DeleteButton.IsEnabled = false;
            FavoriteButton.Content = "☆  Add to favourites";
            return;
        }

        TrySetImage(PreviewImage, item.ImagePath);
        SelectedName.Text = item.Name;
        SelectedFile.Text = $"{Path.GetFileName(item.ImagePath)}  •  Added {item.AddedUtc.ToLocalTime():d}";
        _loadingNotes = true;
        NotesBox.Text = item.Notes ?? "";
        _loadingNotes = false;
        NotesBox.IsEnabled = true;
        FavoriteButton.IsEnabled = true;
        WeaponPreviewButton.IsEnabled = true;
        ExportImageButton.IsEnabled = true;
        DeleteButton.IsEnabled = true;
        FavoriteButton.Content = item.IsFavorite ? "★  Remove from favourites" : "☆  Add to favourites";
    }

    private void ImportButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Import camo artwork",
            Filter = "Image files|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|All files|*.*",
            Multiselect = true
        };

        if (dialog.ShowDialog() != true) return;

        var importedItems = new List<CamoItem>();
        foreach (var path in dialog.FileNames)
        {
            try
            {
                var item = _libraryService.ImportImage(path);
                _data.Camos.Add(item);
                importedItems.Add(item);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not import {Path.GetFileName(path)}.\n\n{ex.Message}",
                    "Import failed", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        Save();
        _filter = "all";
        SetActiveNavigation(AllButton);
        PageTitle.Text = "Camo library";
        PageSubtitle.Text = "Organise your artwork and preview it on a 3D weapon.";
        RefreshGallery();
        if (importedItems.Count > 0)
            UpdateSelection(importedItems[^1]);
    }

    private void WeaponPreviewButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is null || !File.Exists(_selected.ImagePath))
            return;

        var window = new WeaponPreview3DWindow(_selected.ImagePath, _selected.Name)
        {
            Owner = this
        };
        window.ShowDialog();
    }

    private void ExportImageButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is null || !File.Exists(_selected.ImagePath)) return;
        var extension = Path.GetExtension(_selected.ImagePath);
        var dialog = new SaveFileDialog
        {
            Title = "Export original image",
            FileName = Path.GetFileName(_selected.ImagePath),
            DefaultExt = extension,
            Filter = $"Original image (*{extension})|*{extension}"
        };
        if (dialog.ShowDialog() != true) return;
        try { File.Copy(_selected.ImagePath, dialog.FileName, true); }
        catch (Exception ex)
        {
            MessageBox.Show("The image could not be exported.\n\n" + ex.Message,
                "Export failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExportLibraryButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            FileName = "warzone-camo-catalog.json",
            Filter = "JSON catalog|*.json"
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            var export = new
            {
                application = "Warzone Camo Studio",
                exportDateUtc = DateTime.UtcNow,
                note = "Catalog metadata only. Image files are not included.",
                camos = _data.Camos.Select(c => new
                {
                    c.Name, c.Notes, c.IsFavorite, c.AddedUtc,
                    imageFile = Path.GetFileName(c.ImagePath)
                }),
                collections = _data.Collections.Select(c => new
                {
                    c.Name,
                    camos = c.CamoIds.Select(id => _data.Camos.FirstOrDefault(x => x.Id == id)?.Name)
                        .Where(name => name is not null)
                })
            };
            File.WriteAllText(dialog.FileName, JsonSerializer.Serialize(export,
                new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            MessageBox.Show("The catalog could not be exported.\n\n" + ex.Message,
                "Export failed", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is null) return;
        var answer = MessageBox.Show(
            $"Remove '{_selected.Name}' and its copied preview image from this library?",
            "Remove image", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        _libraryService.DeleteImage(_selected);
        var id = _selected.Id;
        _data.Camos.Remove(_selected);
        foreach (var collection in _data.Collections)
            collection.CamoIds.Remove(id);
        UpdateSelection(null);
        Save();
        RefreshGallery();
    }

    private void FavoriteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is null) return;
        _selected.IsFavorite = !_selected.IsFavorite;
        FavoriteButton.Content = _selected.IsFavorite
            ? "★  Remove from favourites" : "☆  Add to favourites";
        Save();
        RefreshGallery();
    }

    private void NotesBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_loadingNotes || _selected is null) return;
        _selected.Notes = NotesBox.Text;
        Save();
        if (!string.IsNullOrWhiteSpace(SearchBox.Text))
            RefreshGallery();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => RefreshGallery();

    private void AllButton_Click(object sender, RoutedEventArgs e)
    {
        _filter = "all";
        SetActiveNavigation(AllButton);
        PageTitle.Text = "Camo library";
        PageSubtitle.Text = "Organise your artwork and preview it on a 3D weapon.";
        RefreshGallery();
    }

    private void FavoritesButton_Click(object sender, RoutedEventArgs e)
    {
        _filter = "favorites";
        SetActiveNavigation(FavoritesButton);
        PageTitle.Text = "Favourites";
        PageSubtitle.Text = "Your starred artwork, all in one place.";
        RefreshGallery();
    }

    private void CollectionsButton_Click(object sender, RoutedEventArgs e)
    {
        if (_data.Collections.Count == 0)
        {
            MessageBox.Show("Create a collection from the preview panel first.",
                "No collections yet", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        _filter = "collection";
        SetActiveNavigation(CollectionsButton);
        PageTitle.Text = "Collections";
        PageSubtitle.Text = "Choose a collection in the preview panel to browse its images.";
        if (CollectionPicker.SelectedIndex < 0)
            CollectionPicker.SelectedIndex = 0;
        RefreshGallery();
    }

    private void SetActiveNavigation(Button active)
    {
        foreach (var button in new[] { AllButton, FavoritesButton, CollectionsButton })
        {
            button.Background = Brushes.Transparent;
            button.BorderBrush = Brushes.Transparent;
        }
        active.Background = new SolidColorBrush(Color.FromRgb(36, 50, 65));
        active.BorderBrush = new SolidColorBrush(Color.FromRgb(53, 72, 90));
    }

    private void CreateCollectionButton_Click(object sender, RoutedEventArgs e)
    {
        var name = PromptForName("Create collection", "Collection name:");
        if (string.IsNullOrWhiteSpace(name)) return;

        var collection = new CamoCollection { Name = name.Trim() };
        if (_selected is not null)
            collection.CamoIds.Add(_selected.Id);
        _data.Collections.Add(collection);
        CollectionPicker.ItemsSource = null;
        CollectionPicker.ItemsSource = _data.Collections;
        CollectionPicker.SelectedItem = collection;
        Save();
        _filter = "collection";
        SetActiveNavigation(CollectionsButton);
        PageTitle.Text = collection.Name;
        PageSubtitle.Text = "Images saved in this collection.";
        RefreshGallery();
    }

    private void AddToCollectionButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selected is null)
        {
            MessageBox.Show("Select an image first.", "Nothing selected",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (CollectionPicker.SelectedItem is not CamoCollection collection)
        {
            MessageBox.Show("Create or select a collection first.", "No collection selected",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (!collection.CamoIds.Contains(_selected.Id))
            collection.CamoIds.Add(_selected.Id);
        Save();
        MessageBox.Show($"Added '{_selected.Name}' to '{collection.Name}'.",
            "Collection updated", MessageBoxButton.OK, MessageBoxImage.Information);
        if (_filter == "collection") RefreshGallery();
    }

    private void CollectionPicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_filter == "collection")
        {
            if (CollectionPicker.SelectedItem is CamoCollection collection)
                PageTitle.Text = collection.Name;
            RefreshGallery();
        }
    }

    private static string? PromptForName(string title, string label)
    {
        var prompt = new Window
        {
            Title = title, Width = 390, Height = 180,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize, Owner = Application.Current.MainWindow,
            Background = new SolidColorBrush(Color.FromRgb(18, 27, 37)),
            Foreground = Brushes.White
        };
        var panel = new StackPanel { Margin = new Thickness(18) };
        panel.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 0, 8) });
        var input = new TextBox { Padding = new Thickness(8), Margin = new Thickness(0, 0, 0, 14) };
        panel.Children.Add(input);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var ok = new Button { Content = "Create", IsDefault = true, MinWidth = 85, Margin = new Thickness(0, 0, 8, 0) };
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 85 };
        string? result = null;
        ok.Click += (_, _) => { result = input.Text; prompt.DialogResult = true; };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);
        panel.Children.Add(buttons);
        prompt.Content = panel;
        input.Focus();
        return prompt.ShowDialog() == true ? result : null;
    }
}