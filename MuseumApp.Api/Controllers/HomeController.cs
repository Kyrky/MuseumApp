using Microsoft.AspNetCore.Mvc;
using MuseumApp.Contracts.Exhibits.Queries;
using MuseumApp.Api.Models;
using MediatR;

namespace MuseumApp.Api.Controllers;

public class HomeController : Controller
{
    private readonly IMediator _mediator;

    public HomeController(IMediator mediator)
    {
        _mediator = mediator;
    }

    // GET: /
    [Route("/")]
    [Route("/home")]
    public async Task<IActionResult> Index()
    {
        try
        {
            var exhibitsQuery = new GetAllExhibitsQuery();
            var exhibits = await _mediator.Send(exhibitsQuery);

            // Extract unique categories for filtering
            var uniqueCategories = exhibits
                .Select(e => e.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToList();

            ViewBag.Categories = uniqueCategories;
            return View(exhibits);
        }
        catch (Exception ex)
        {
            ViewBag.Error = "Помилка завантаження даних: " + ex.Message;
            return View(new List<MuseumApp.Contracts.Exhibits.ExhibitResponse>());
        }
    }

    // GET: /exhibit/{id}
    [Route("/exhibit/{id:guid}")]
    [Route("/home/exhibitdetail/{id:guid}")]
    public async Task<IActionResult> ExhibitDetail(Guid id)
    {
        try
        {
            var query = new GetExhibitByIdQuery(id);
            var exhibit = await _mediator.Send(query);

            if (exhibit == null)
            {
                return NotFound();
            }

            return View(exhibit);
        }
        catch (Exception ex)
        {
            ViewBag.Error = "Помилка завантаження експоната: " + ex.Message;
            return RedirectToAction("Index");
        }
    }

    // GET: /category/{name}
    [Route("/category/{name}")]
    [Route("/home/category/{name}")]
    public async Task<IActionResult> Category(string name)
    {
        try
        {
            var exhibitsQuery = new GetAllExhibitsQuery();
            var allExhibits = await _mediator.Send(exhibitsQuery);

            var categoryExhibits = allExhibits.Where(e => e.Category.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();

            ViewBag.CategoryName = name;
            ViewBag.TotalCount = allExhibits.Count;
            ViewBag.CategoryCount = categoryExhibits.Count;

            return View(categoryExhibits);
        }
        catch (Exception ex)
        {
            ViewBag.Error = "Помилка завантаження категорії: " + ex.Message;
            return RedirectToAction("Index");
        }
    }
}