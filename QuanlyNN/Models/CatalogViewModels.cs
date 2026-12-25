namespace QuanlyNN.Models;

public sealed class CatalogListRow
{
    public int Id { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }
    public string? DepartmentName { get; init; }
    public bool IsActive { get; init; }
}

public sealed class CatalogEntryViewModel
{
    public int? Id { get; set; }
    public required string Kind { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public bool IsActive { get; set; } = true;
}
