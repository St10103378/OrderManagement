using Microsoft.AspNetCore.Mvc;
using OrderManagementSystem.Services;

namespace OrderManagementSystem.Controllers
{
    public class LogController : Controller
    {
            private readonly FileStorageService _fileStorageService;

            public LogController(FileStorageService fileStorageService)
            {
                _fileStorageService = fileStorageService;
            }

            // GET: /Log
            public async Task<IActionResult> Index()
            {
                var files =
                    await _fileStorageService.GetLogFilesAsync();

                return View(files);
            }

            // GET: /Log/ViewLog?fileName=application-2026-08-12.log
            public async Task<IActionResult> ViewLog(string fileName)
            {
                if (string.IsNullOrWhiteSpace(fileName))
                {
                    return RedirectToAction(nameof(Index));
                }

                var content =
                    await _fileStorageService.GetLogContentAsync(fileName);

                ViewBag.FileName = fileName;
                ViewBag.Content = content;

                return View();
            }

        // GET: /Log/DownloadLog?fileName=application-2026-08-12.log
        [HttpGet]
        public async Task<IActionResult> DownloadLog(
            string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return RedirectToAction(nameof(Index));
            }

            byte[] fileBytes =
                await _fileStorageService
                    .DownloadLogAsync(fileName);

            return File(
                fileBytes,
                "text/plain",
                fileName);
        }
    }
    }