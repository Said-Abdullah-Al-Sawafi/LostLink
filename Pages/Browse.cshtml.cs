using LostLink.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LostLink.Pages;

public class BrowseModel(LostLinkStore store) : PageModel
{
    public IReadOnlyList<DirectoryRow> Rows { get; private set; } = [];
    public void OnGet() => Rows = store.Browse();
}
