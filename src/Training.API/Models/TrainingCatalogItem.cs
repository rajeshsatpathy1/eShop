namespace eShop.Training.API.Models;

/// <summary>
/// Read-only mirror of the Catalog "Catalog" table.
/// Omits the pgvector Embedding column intentionally — Training.API does not need it
/// and avoids pulling in the Pgvector package.
/// </summary>
public class TrainingCatalogItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public string? PictureFileName { get; set; }
    public int CatalogTypeId { get; set; }
    public TrainingCatalogType? CatalogType { get; set; }
    public int CatalogBrandId { get; set; }
    public TrainingCatalogBrand? CatalogBrand { get; set; }
    public int AvailableStock { get; set; }
    public int RestockThreshold { get; set; }
    public int MaxStockThreshold { get; set; }
    public bool OnReorder { get; set; }
}
