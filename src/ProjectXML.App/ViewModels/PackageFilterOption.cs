namespace ProjectXML.App.ViewModels;

/// <summary>Элемент выпадающего списка фильтра по пакету.</summary>
public sealed class PackageFilterOption
{
    public PackageFilterOption(int? packageId, string title)
    {
        PackageId = packageId;
        Title = title;
    }

    public int? PackageId { get; }

    public string Title { get; }

    public override string ToString() => Title;
}
