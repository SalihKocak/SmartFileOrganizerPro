using System.Collections.ObjectModel;
using SmartFileOrganizer.App.Mvvm;
using SmartFileOrganizer.Core.Services;

namespace SmartFileOrganizer.App.ViewModels;

public sealed class ConfigEditorViewModel : ObservableObject
{
    private readonly ConfigService _configService = new();

    public ConfigEditorViewModel(string configPath)
    {
        ConfigPath = configPath;
        Categories = new ObservableCollection<CategoryEntry>();
    }

    public string ConfigPath { get; }
    public ObservableCollection<CategoryEntry> Categories { get; }

    private CategoryEntry? _selectedCategory;
    public CategoryEntry? SelectedCategory
    {
        get => _selectedCategory;
        set => SetProperty(ref _selectedCategory, value);
    }

    private string _newCategoryName = string.Empty;
    public string NewCategoryName
    {
        get => _newCategoryName;
        set => SetProperty(ref _newCategoryName, value);
    }

    private string _newExtension = string.Empty;
    public string NewExtension
    {
        get => _newExtension;
        set => SetProperty(ref _newExtension, value);
    }

    public async Task LoadAsync()
    {
        var load = await _configService.TryLoadAsync(ConfigPath, CancellationToken.None).ConfigureAwait(true);
        Categories.Clear();

        if (!load.Success)
        {
            // Start with empty for editing/repair.
            return;
        }

        foreach (var kvp in load.Categories.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
        {
            var cat = new CategoryEntry(kvp.Key);
            foreach (var ext in kvp.Value)
            {
                cat.Extensions.Add(ext);
            }
            Categories.Add(cat);
        }
    }

    public void AddCategory()
    {
        string name = (NewCategoryName ?? string.Empty).Trim();
        if (name.Length == 0)
        {
            return;
        }

        if (Categories.Any(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        var entry = new CategoryEntry(name);
        Categories.Add(entry);
        SelectedCategory = entry;
        NewCategoryName = string.Empty;
    }

    public void RemoveSelectedCategory()
    {
        if (SelectedCategory is null)
        {
            return;
        }

        Categories.Remove(SelectedCategory);
        SelectedCategory = null;
    }

    public void AddExtensionToSelected()
    {
        if (SelectedCategory is null)
        {
            return;
        }

        string ext = ConfigService.NormalizeExtension(NewExtension ?? string.Empty);
        if (ext.Length == 0)
        {
            return;
        }

        if (Categories.SelectMany(c => c.Extensions).Any(e => string.Equals(e, ext, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        if (!SelectedCategory.Extensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
        {
            SelectedCategory.Extensions.Add(ext);
            SelectedCategory.SortExtensions();
        }

        NewExtension = string.Empty;
    }

    public void RemoveExtension(CategoryEntry category, string extension)
    {
        category.Extensions.Remove(extension);
    }

    public async Task<(bool Success, string ErrorMessage)> SaveAsync()
    {
        var errors = Validate();
        if (errors.Count > 0)
        {
            return (false, string.Join("\n", errors));
        }

        var dict = Categories.ToDictionary(
            c => c.Name,
            c => (IReadOnlyList<string>)c.Extensions.ToList(),
            StringComparer.OrdinalIgnoreCase);

        try
        {
            await _configService.SaveAsync(ConfigPath, dict, CancellationToken.None).ConfigureAwait(true);
            return (true, string.Empty);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    private List<string> Validate()
    {
        var errors = new List<string>();

        if (Categories.Count == 0)
        {
            errors.Add("Add at least one category.");
            return errors;
        }

        foreach (var c in Categories)
        {
            if (string.IsNullOrWhiteSpace(c.Name))
            {
                errors.Add("Category name cannot be empty.");
            }
            if (c.Extensions.Count == 0)
            {
                errors.Add($"Category '{c.Name}' must have at least one extension.");
            }
        }

        // Ensure no duplicates across categories.
        var all = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var ext in Categories.SelectMany(c => c.Extensions))
        {
            if (!all.Add(ext))
            {
                errors.Add($"Extension '{ext}' is duplicated across categories.");
            }
        }

        return errors;
    }

    public sealed class CategoryEntry : ObservableObject
    {
        public CategoryEntry(string name)
        {
            Name = name;
            Extensions = new ObservableCollection<string>();
        }

        public string Name { get; }
        public ObservableCollection<string> Extensions { get; }

        public void SortExtensions()
        {
            var sorted = Extensions.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
            Extensions.Clear();
            foreach (var s in sorted)
            {
                Extensions.Add(s);
            }
        }
    }
}


