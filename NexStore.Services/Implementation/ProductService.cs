using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SkiaSharp;
using NexStore.DataAccess.Data;
using NexStore.Entities.Models;
using NexStore.Entities.Repositories;
using NexStore.Entities.ViewModels;

namespace NexStore.Services.Implementation
{
    public class ProductService : IProductService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ApplicationDbContext? _context;
        private readonly ImageUploadSettings _imageUploadSettings;

        public ProductService(
            IUnitOfWork unitOfWork,
            IOptions<ImageUploadSettings> imageUploadSettings,
            ApplicationDbContext? context = null)
        {
            _unitOfWork = unitOfWork;
            _context = context;
            _imageUploadSettings = imageUploadSettings.Value;
        }

        // FIX 11: Includeword → includeWord
        public IEnumerable<Product> GetAllProducts() =>
            _context != null
                ? _context.Products.AsNoTracking()
                    .Include(p => p.Category)
                    .Include(p => p.Images)
                    .ToList()
                : _unitOfWork.Product.GetAll(includeWord: "Category");

        // FIX 11: GetFirstorDefault → GetFirstOrDefault; Includeword → includeWord
        public Product? GetProductById(int id) =>
            _context != null
                ? _context.Products.AsNoTracking()
                    .Include(p => p.Category)
                    .Include(p => p.Images)
                    .FirstOrDefault(x => x.Id == id)
                : _unitOfWork.Product.GetFirstOrDefault(x => x.Id == id, includeWord: "Category");

        public IEnumerable<Product> GetProductsByCategoryId(int categoryId) =>
            _context != null
                ? _context.Products.AsNoTracking()
                    .Include(p => p.Category)
                    .Include(p => p.Images)
                    .Where(x => x.CategoryId == categoryId)
                    .ToList()
                : _unitOfWork.Product.GetAll(x => x.CategoryId == categoryId, includeWord: "Category");

        public async Task<PagedProductResult> SearchProductsAsync(string term, int? categoryId, int page, int pageSize)
        {
            term = term.Trim();
            page = Math.Max(page, 1);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var context = _context ?? throw new InvalidOperationException(
                "Full-text search requires the configured ApplicationDbContext.");

            try
            {
                var totalCount = await context.Database.SqlQuery<int>($@"
                    SELECT COUNT(*) AS [Value]
                    FROM FREETEXTTABLE([dbo].[Products], [SearchText], {term}) AS ft
                    INNER JOIN [dbo].[Products] AS p ON p.[Id] = ft.[KEY]
                    WHERE p.[IsApproved] = 1
                      AND ({categoryId} IS NULL OR p.[CategoryId] = {categoryId})")
                    .SingleAsync();

                var skip = (page - 1) * pageSize;
                var hits = await context.Database.SqlQuery<ProductSearchHit>($@"
                    SELECT p.[Id] AS [ProductId], ft.[RANK] AS [Rank]
                    FROM FREETEXTTABLE([dbo].[Products], [SearchText], {term}) AS ft
                    INNER JOIN [dbo].[Products] AS p ON p.[Id] = ft.[KEY]
                    WHERE p.[IsApproved] = 1
                      AND ({categoryId} IS NULL OR p.[CategoryId] = {categoryId})
                    ORDER BY ft.[RANK] DESC, p.[Id] DESC
                    OFFSET {skip} ROWS FETCH NEXT {pageSize} ROWS ONLY")
                    .ToListAsync();

                var ids = hits.Select(hit => hit.ProductId).ToArray();
                var products = ids.Length == 0
                    ? new List<Product>()
                    : await context.Products
                        .AsNoTracking()
                        .Include(product => product.Category)
                        .Include(product => product.Images)
                        .Where(product => ids.Contains(product.Id))
                        .ToListAsync();

                var rankById = hits.ToDictionary(hit => hit.ProductId, hit => hit.Rank);
                var orderedProducts = products
                    .OrderByDescending(product => rankById[product.Id])
                    .ThenByDescending(product => product.Id)
                    .ToList();

                return new PagedProductResult
                {
                    Items = orderedProducts,
                    TotalCount = totalCount,
                    PageNumber = page,
                    PageSize = pageSize
                };
            }
            catch
            {
                // Fallback for environments without FullTextCatalog support (e.g. LocalDB)
                var query = context.Products
                    .AsNoTracking()
                    .Include(p => p.Category)
                    .Include(p => p.Images)
                    .Where(p => p.IsApproved &&
                               (categoryId == null || p.CategoryId == categoryId) &&
                               (p.Name.Contains(term) || p.Description.Contains(term)));

                var totalCount = await query.CountAsync();
                var items = await query
                    .OrderByDescending(p => p.Id)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                return new PagedProductResult
                {
                    Items = items,
                    TotalCount = totalCount,
                    PageNumber = page,
                    PageSize = pageSize
                };
            }
        }

        public async Task<IReadOnlyList<Product>> GetSellerProductsAsync(int sellerProfileId) =>
            await _context!.Products.AsNoTracking()
                .Include(product => product.Category)
                .Include(product => product.Images)
                .Where(product => product.SellerProfileId == sellerProfileId)
                .OrderByDescending(product => product.Id)
                .ToListAsync();

        public Product AddSellerProduct(
            Product product,
            int sellerProfileId,
            Stream? imageStream,
            string? imageFileName,
            IReadOnlyList<(Stream Stream, string FileName)>? extraImages = null)
        {
            var category = _unitOfWork.Category.GetFirstOrDefault(item => item.Id == product.CategoryId);
            if (category == null)
                throw new InvalidOperationException("The selected category does not exist.");

            product.SellerProfileId = sellerProfileId;
            product.IsApproved = false;
            product.SearchText = string.Join(" ", new[] { product.Name, product.Description, category.Name }
                .Where(value => !string.IsNullOrWhiteSpace(value)));
            if (imageStream != null && !string.IsNullOrEmpty(imageFileName))
                product.Img = ProcessAndSaveImage(imageStream, imageFileName);

            if (extraImages is { Count: > 0 })
            {
                var order = 1;
                foreach (var (stream, name) in extraImages)
                {
                    if (stream == null || string.IsNullOrEmpty(name)) continue;
                    var savedUrl = ProcessAndSaveImage(stream, name);
                    if (string.IsNullOrEmpty(product.Img))
                    {
                        product.Img = savedUrl;
                    }
                    product.Images.Add(new ProductImage
                    {
                        ImageUrl = savedUrl,
                        DisplayOrder = order++
                    });
                }
            }

            _unitOfWork.Product.Add(product);
            _unitOfWork.Complete();
            return product;
        }

        public Product? UpdateSellerProduct(
            int productId,
            int sellerProfileId,
            Product updatedProduct,
            Stream? imageStream,
            string? imageFileName,
            IReadOnlyList<(Stream Stream, string FileName)>? extraImages = null)
        {
            var product = _context!.Products
                .Include(item => item.Images)
                .FirstOrDefault(item => item.Id == productId && item.SellerProfileId == sellerProfileId);
            if (product == null)
                return null;

            var category = _context.Categories.FirstOrDefault(item => item.Id == updatedProduct.CategoryId);
            if (category == null)
                throw new InvalidOperationException("The selected category does not exist.");

            product.Name = updatedProduct.Name;
            product.Description = updatedProduct.Description;
            product.Price = updatedProduct.Price;
            product.StockQuantity = updatedProduct.StockQuantity;
            product.CategoryId = updatedProduct.CategoryId;
            product.SearchText = string.Join(" ", new[] { product.Name, product.Description, category.Name }
                .Where(value => !string.IsNullOrWhiteSpace(value)));
            // Changes to a listing require review again.
            product.IsApproved = false;

            if (imageStream != null && !string.IsNullOrEmpty(imageFileName))
            {
                var newImagePath = ProcessAndSaveImage(imageStream, imageFileName);
                DeleteOldImage(product.Img);
                product.Img = newImagePath;
            }

            if (extraImages is { Count: > 0 })
            {
                var nextOrder = product.Images.Count > 0 ? product.Images.Max(i => i.DisplayOrder) + 1 : 1;
                foreach (var (stream, name) in extraImages)
                {
                    if (stream == null || string.IsNullOrEmpty(name)) continue;
                    var savedUrl = ProcessAndSaveImage(stream, name);
                    if (string.IsNullOrEmpty(product.Img))
                    {
                        product.Img = savedUrl;
                    }
                    product.Images.Add(new ProductImage
                    {
                        ProductId = product.Id,
                        ImageUrl = savedUrl,
                        DisplayOrder = nextOrder++
                    });
                }
            }

            _context.SaveChanges();
            return product;
        }

        public bool ReviewSellerProduct(int productId, bool approve)
        {
            var product = _context!.Products.FirstOrDefault(item => item.Id == productId && item.SellerProfileId != null);
            if (product == null)
                return false;

            product.IsApproved = approve;
            _context.SaveChanges();
            return true;
        }

        public ProductVM GetProductForCreate() => new ProductVM
        {
            Product = new Product(),
            CategoryList = _unitOfWork.Category.GetAll()
                .Select(x => new SelectListItem { Text = x.Name, Value = x.Id.ToString() })
        };

        public ProductVM GetProductForEdit(int id) => new ProductVM
        {
            // FIX 11: GetFirstorDefault → GetFirstOrDefault
            Product = _unitOfWork.Product.GetFirstOrDefault(x => x.Id == id),
            CategoryList = _unitOfWork.Category.GetAll()
                .Select(x => new SelectListItem { Text = x.Name, Value = x.Id.ToString() })
        };

        public void AddProduct(ProductVM productVM, Stream? fileStream, string? fileName)
        {
            RefreshSearchText(productVM.Product);
            if (fileStream != null && !string.IsNullOrEmpty(fileName))
                productVM.Product.Img = ProcessAndSaveImage(fileStream, fileName);

            _unitOfWork.Product.Add(productVM.Product);
            _unitOfWork.Complete();
        }

        // FIX M-1: New image is processed BEFORE deleting the old one.
        // Previously: old image deleted first → if ProcessAndSaveImage threw, product was left with no image.
        public void UpdateProduct(ProductVM productVM, Stream? fileStream, string? fileName)
        {
            RefreshSearchText(productVM.Product);
            if (fileStream != null && !string.IsNullOrEmpty(fileName))
            {
                var newImagePath = ProcessAndSaveImage(fileStream, fileName); // Save new first
                DeleteOldImage(productVM.Product.Img);                        // Then delete old
                productVM.Product.Img = newImagePath;
            }
            _unitOfWork.Product.Update(productVM.Product);
            _unitOfWork.Complete();
        }

        public bool DeleteProduct(int id)
        {
            // FIX 11: GetFirstorDefault → GetFirstOrDefault
            var product = _unitOfWork.Product.GetFirstOrDefault(x => x.Id == id);
            if (product == null) return false;
            DeleteOldImage(product.Img);
            _unitOfWork.Product.Remove(product);
            _unitOfWork.Complete();
            return true;
        }

        private string ProcessAndSaveImage(Stream fileStream, string fileName)
        {
            string uniqueFileName = Guid.NewGuid().ToString() + ".webp";
            string uploads = Path.Combine(_imageUploadSettings.WebRootPath, "Images", "Products");
            if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);
            string filePath = Path.Combine(uploads, uniqueFileName);

            using var codec = SKCodec.Create(fileStream);
            if (codec == null) throw new InvalidOperationException("Failed to decode image stream.");

            using var bitmap = SKBitmap.Decode(codec);
            if (bitmap == null) throw new InvalidOperationException("Failed to decode image bitmap.");

            int newWidth = bitmap.Width > 800 ? 800 : bitmap.Width;
            int newHeight = bitmap.Width > 800
                ? (int)(bitmap.Height * (800.0 / bitmap.Width))
                : bitmap.Height;

            var info = new SKImageInfo(newWidth, newHeight);
            using var resizedBitmap = bitmap.Resize(info, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None));
            if (resizedBitmap == null) throw new InvalidOperationException("Failed to resize image.");

            using var image = SKImage.FromBitmap(resizedBitmap);
            using var data = image.Encode(SKEncodedImageFormat.Webp, 75);
            if (data == null) throw new InvalidOperationException("Failed to encode image to WebP.");

            using var stream = File.OpenWrite(filePath);
            data.SaveTo(stream);

            return "/Images/Products/" + uniqueFileName;
        }

        private void DeleteOldImage(string? imgPath)
        {
            if (string.IsNullOrEmpty(imgPath)) return;
            var oldPath = Path.Combine(_imageUploadSettings.WebRootPath, imgPath.TrimStart('/'));
            if (File.Exists(oldPath)) File.Delete(oldPath);
        }

        private void RefreshSearchText(Product product)
        {
            var categoryName = _unitOfWork.Category
                .GetFirstOrDefault(category => category.Id == product.CategoryId)?.Name;
            product.SearchText = string.Join(" ", new[] { product.Name, product.Description, categoryName }
                .Where(value => !string.IsNullOrWhiteSpace(value)));
        }

        public sealed class ProductSearchHit
        {
            public int ProductId { get; set; }
            public int Rank { get; set; }
        }
    }
}
