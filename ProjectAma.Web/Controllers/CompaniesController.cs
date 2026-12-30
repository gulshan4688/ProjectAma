using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectAma.Infrastructure.Services;
using ProjectAma.Web.Models;
using ProjectAma.Web.Services;

namespace ProjectAma.Web.Controllers;

[Authorize]
public class CompaniesController(CompanyService companies, QuestionService questions) : Controller
{
    public async Task<IActionResult> Index(string? search)
    {
        search = search?.Trim();

        return View(new CompaniesViewModel
        {
            Search = search,
            Companies = await companies.GetAllAsync(User.GetUserId()),
            Matches = string.IsNullOrEmpty(search) ? [] : await companies.SearchQuestionsAsync(search)
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var company = await companies.FindAsync(id);
        if (company is null)
            return NotFound();

        return View(new CompanyDetailsViewModel
        {
            Company = company,
            Rows = await questions.GetForCompanyAsync(User.GetUserId(), id)
        });
    }
}
