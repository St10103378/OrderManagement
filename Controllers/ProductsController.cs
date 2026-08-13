using Microsoft.AspNetCore.Mvc;
using OrderManagementSystem.Models;
using OrderManagementSystem.Services;

namespace OrderManagementSystem.Controllers
{
    public class ProductsController : Controller
    {
        private readonly ProductService _productService;
        private readonly BlobStorageService _blobStorageService;
        private readonly FileStorageService _fileStorageService;



        public ProductsController(ProductService productService, BlobStorageService blobStorageService, FileStorageService fileStorageService)
        {
            _productService = productService;
            _blobStorageService = blobStorageService;
            _fileStorageService = fileStorageService;
        }

        public async Task<IActionResult> Index()
        {
            List<Products> products = await _productService.GetProductsAsync();

            return View(products);
        }
        [HttpGet]
        public IActionResult AddProduct()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddProduct(
    Products product,
    IFormFile image)
        {
            

            if (image != null && image.Length > 0)
            {
                product.ImageUrl =
                    await _blobStorageService.UploadImageAsync(image);
            }

            try
            {
                await _productService.AddProductAsync(product);
                await _fileStorageService.WriteProductLogAsync(
                    $"Product added: {product.ProductName}"
                );
            }
            catch (Exception ex)
            {
                await _fileStorageService.WriteLogAsync(
                    $"ERROR adding product: {ex.Message}"
                );

                throw;
            }
           

            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public async Task<IActionResult> UpdateProduct(string id)
        {
            var product =
                await _productService.GetProductAsync(id);

            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProduct(
    Products product)
        {
            if (!ModelState.IsValid)
            {
                return View(product);
            }

            await _productService.UpdateProductAsync(product);
            await _fileStorageService.WriteProductLogAsync(
                   $"Product updated: {product.ProductName}"
               );

            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProduct(string id)
        {
            await _productService.DeleteProductAsync(id);
            await _fileStorageService.WriteProductLogAsync(
                   $"Product deleted: {id}"
               );

            return RedirectToAction(nameof(Index));
        }
    }
}
