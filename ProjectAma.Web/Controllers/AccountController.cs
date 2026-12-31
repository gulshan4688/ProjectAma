using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ProjectAma.core.Entities;
using ProjectAma.Infrastructure.Identity;
using ProjectAma.Infrastructure.Services;
using ProjectAma.Web.Models;
using ProjectAma.Web.Services;

namespace ProjectAma.Web.Controllers;

public class AccountController(UserManager<AppUser> userManager,
                               SignInManager<AppUser> signInManager,
                               SettingsService settings) : Controller
{
    [HttpGet]
    public IActionResult Register(Level level = Level.Interview)
    {
        return View(new RegisterViewModel { Level = Enum.IsDefined(level) ? level : Level.Interview });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(Protection.SignUp)]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = new AppUser
        {
            UserName = model.Email,
            Email = model.Email
        };

        // Checks the password rules, hashes the password and saves the user.
        var result = await userManager.CreateAsync(user, model.Password);

        if (result.Succeeded)
        {
            // Creates the settings row with the chosen level, so the first dashboard shows the right plan.
            await settings.GetAsync(user.Id, model.Level);

            // A new user is logged in straight away.
            await signInManager.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        // UserName and Email are the same here, so a taken email is reported twice. Show it once.
        foreach (var error in result.Errors.Where(e => e.Code != nameof(IdentityErrorDescriber.DuplicateUserName)))
            ModelState.AddModelError(string.Empty, error.Description);

        return View(model);
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(Protection.LogIn)]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        // lockoutOnFailure: 5 wrong passwords lock the account for 5 minutes.
        var result = await signInManager.PasswordSignInAsync(
            model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            // IsLocalUrl stops a link like /Account/Login?returnUrl=https://bad.site
            return Url.IsLocalUrl(model.ReturnUrl)
                ? LocalRedirect(model.ReturnUrl)
                : RedirectToAction("Index", "Home");
        }

        // One message for "no such user" and "wrong password", so nobody can test which emails exist.
        ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? "Too many wrong tries. Wait 5 minutes and try again."
            : "Wrong email or password.");

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}
