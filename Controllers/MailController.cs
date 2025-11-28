using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Restaurant.Data;
using Restaurant.Models;
using Restaurant.ViewModels;

namespace Restaurant.Controllers
{
    [Authorize(Roles = "Eigenaar")]
    public class MailController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailService _emailService;
        private readonly RestaurantContext _context;
        private readonly IMapper _mapper;

        public MailController(IUnitOfWork unitOfWork, IEmailService emailService, RestaurantContext context, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _emailService = emailService;
            _context = context;
            _mapper = mapper;
        }

        public async Task<IActionResult> Index()
        {
            var emails = await _unitOfWork.Mails.GetAllEmails();

            if (emails == null || !emails.Any())
            {
                return View(new List<EmailViewModel>());
            }

            var emailViewModels = _mapper.Map<List<EmailViewModel>>(emails);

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

            var emailViewModel = _mapper.Map<EmailViewModel>(emailToEdit);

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

                _mapper.Map(emailViewModel, emailToUpdate);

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

            var vm = _mapper.Map<ComposeMailViewModel>(template);
            vm.Ontvanger = ontvanger ?? string.Empty;
            vm.Onderwerp = vm.Onderwerp ?? string.Empty;
            vm.Body = vm.Body ?? string.Empty;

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