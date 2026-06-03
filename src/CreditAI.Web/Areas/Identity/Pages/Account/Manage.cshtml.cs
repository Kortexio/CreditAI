using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CreditAI.Web.Areas.Identity.Pages.Account;

public class ManageRedirectModel : PageModel
{
    public IActionResult OnGet() =>
        RedirectToPage("/Account/Manage/Index", new { area = "Identity" });
}
