using Microsoft.AspNetCore.Mvc;

namespace Restaurant.Controllers
{
    [Authorize(Roles = "Eigenaar")]
    public class MailController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailService _emailService;
        private readonly RestaurantContext _context;

        public MailController(IUnitOfWork unitOfWork, IEmailService emailService, RestaurantContext context)
        {
            _unitOfWork = unitOfWork;
            _emailService = emailService;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var emails = await _unitOfWork.Mails.GetAllEmails();

            if (emails == null || !emails.Any())
            {
                return View(new List<EmailViewModel>());
            }

            var emailViewModels = emails.Select(email => new EmailViewModel
            {
                Id = email.Id,
                Naam = email.Naam,
                Onderwerp = email.Onderwerp,
                body = email.Body
            }).ToList();

            return View(emailViewModels);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var emails = await _unitOfWork.Mails.GetAllEmails();

            var emailToEdit = emails.FirstOrDefault(e => e.Id == id);

            if (emailToEdit == null)
            {
                return NotFound();
            }

            var emailViewModel = new EmailViewModel
            {
                Id = emailToEdit.Id,
                Naam = emailToEdit.Naam,
                Onderwerp = emailToEdit.Onderwerp,
                body = emailToEdit.Body
            };

            return View(emailViewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EmailViewModel emailViewModel)
        {
            if (ModelState.IsValid)
            {
                var email = await _unitOfWork.Mails.GetAllEmails();

                var emailToUpdate = email.FirstOrDefault(e => e.Id == emailViewModel.Id);

                if (emailToUpdate == null)
                {
                    return NotFound();
                }

                emailToUpdate.Naam = emailViewModel.Naam;
                emailToUpdate.Onderwerp = emailViewModel.Onderwerp;
                emailToUpdate.Body = emailViewModel.body;

                await _unitOfWork.SaveChangesAsync();

                return RedirectToAction("Index");
            }

            return View(emailViewModel);
        }

        public async Task<IActionResult> Delete(int id)
        {
            var email = await _unitOfWork.Mails.GetAllEmails();

            var emailToDelete = email.FirstOrDefault(e => e.Id == id);

            if (emailToDelete == null)
            {
                return NotFound();
            }

            return View(emailToDelete);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var email = await _unitOfWork.Mails.GetByIdAsync(id);

            if (email == null)
            {
                return NotFound();
            }

            try
            {
                await _unitOfWork.Mails.Delete(email);
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting email: {ex.Message}");
                return RedirectToAction(nameof(Index));
            }
        }

        public IActionResult Create()
        {
            return View(new Mail());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Naam,Onderwerp,Body")] Mail mail)
        {
            if (!ModelState.IsValid)
                return View(mail);

            try
            {
                await _unitOfWork.Mails.AddAsync(mail);
                await _unitOfWork.SaveChangesAsync();
                TempData["Success"] = "Email template aangemaakt";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, "Unable to save changes: " + ex.Message);
                return View(mail);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Compose(int id, string? ontvanger = null)
        {
            var template = await _unitOfWork.Mails.GetByIdAsync(id);
            if (template == null)
                return NotFound();

            var vm = new ComposeMailViewModel
            {
                Id = template.Id,
                Naam = template.Naam,
                Onderwerp = template.Onderwerp ?? string.Empty,
                Body = template.Body ?? string.Empty,
                Ontvanger = ontvanger ?? string.Empty
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(ComposeMailViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                return View("Compose", vm);
            }

            if (string.IsNullOrWhiteSpace(vm.Ontvanger))
            {
                ModelState.AddModelError(nameof(vm.Ontvanger), "Ontvanger is verplicht.");
                return View("Compose", vm);
            }

            var htmlBody = System.Web.HttpUtility.HtmlEncode(vm.Body).Replace("\n", "<br/>");

            var result = await _emailService.SendAsync(vm.Ontvanger!, vm.Onderwerp, htmlBody);

            try
            {
                var sent = new SentEmail
                {
                    Ontvanger = vm.Ontvanger!,
                    Onderwerp = vm.Onderwerp ?? string.Empty,
                    VerzendDatum = DateTime.UtcNow,
                    IsSuccessful = result.IsSuccess
                };

                _context.SentEmails.Add(sent);
                await _context.SaveChangesAsync();
            }
            catch
            {
            }

            TempData["Message"] = result.IsSuccess ? "Email succesvol verstuurd." : $"Versturen mislukt: {result.ErrorMessage}";
            return RedirectToAction(nameof(Index));
        }
    }
}