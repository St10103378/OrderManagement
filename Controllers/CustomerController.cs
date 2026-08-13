using Microsoft.AspNetCore.Mvc;
using OrderManagementSystem.Models;
using OrderManagementSystem.Services;

namespace OrderManagementSystem.Controllers
{
    public class CustomerController : Controller
    {
        private readonly CustomerService _customerService;
        private readonly FileStorageService _fileStorageService;

        public CustomerController(
            CustomerService customerService,
            FileStorageService fileStorageService)
        {
            _customerService = customerService;
            _fileStorageService = fileStorageService;
        }

        // GET: /Customer
        public async Task<IActionResult> Index()
        {
            var customers = await _customerService.GetCustomerAsync();

            return View(customers);
        }

        // GET: /Customer/AddCustomer
        [HttpGet]
        public IActionResult AddCustomer()
        {
            return View();
        }

        // POST: /Customer/AddCustomer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCustomer(Customer customer)
        {
            try
            {
                await _customerService.AddCustomerAsync(customer);

                await _fileStorageService.WriteLogAsync(
                    $"Customer added: {customer.Email}"
                );
            }
            catch (Exception ex)
            {
                await _fileStorageService.WriteLogAsync(
                    $"ERROR adding customer: {ex.Message}"
                );

                throw;
            }

            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public async Task<IActionResult> UpdateCustomer(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            var customer =
                await _customerService.GetCustomeroneAsync(id);
           

            if (customer == null)
            {
                return NotFound();
            }

            return View(customer);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCustomer(
    Customer customer)
        {
            if (!ModelState.IsValid)
            {
                return View(customer);
            }

            await _customerService.UpdateCustomerAsync(
                customer);
            await _fileStorageService.WriteLogAsync(
                  $"Customer updated: {customer.Email}"
              );

            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCustomer(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return NotFound();
            }

            await _customerService.DeleteCustomerAsync(id);
            await _fileStorageService.WriteLogAsync(
                  $"Customer deleted: {id}"
              );

            return RedirectToAction(nameof(Index));
        }
    }
}
