using Code123.Data;
using Code123.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Code123.Controllers;

[AutoValidateAntiforgeryToken]
public abstract class CrudController<T> : Controller
    where T : class, IEntity, new()
{
    protected ApplicationDbContext Context { get; }

    protected CrudController(ApplicationDbContext context)
    {
        Context = context;
    }

    protected DbSet<T> DbSet => Context.Set<T>();

    protected abstract string DisplayName { get; }

    // Determines whether validation errors should reopen the index modal.
    protected virtual bool UseModalForInvalid => false;

    // Get the view path based on the derived controller's name.
    private string GetAdminViewPath(string viewName)
    {
        string controllerName = GetType().Name.Replace("Controller", "");

        return $"~/Views/Admin/{controllerName}/{viewName}.cshtml";
    }

    // Extension points for derived controllers.
    protected virtual IQueryable<T> GetQuery() =>
        DbSet.AsNoTracking().OrderBy(e => e.Id);

    protected virtual Task PopulateLookupsAsync(T model) =>
        Task.CompletedTask;

    protected virtual Task ValidateAsync(T model, int? id) =>
        Task.CompletedTask;

    protected virtual void OnCreating(T model) { }

    protected abstract void Apply(T existing, T model);

    protected virtual Task<string?> CheckDeleteAsync(T entity) =>
        Task.FromResult<string?>(null);

    // Display all records.
    [HttpGet]
    public virtual async Task<IActionResult> Index()
    {
        var model = await GetQuery().ToListAsync();

        return View(GetAdminViewPath("Index"), model);
    }

    // Create page.
    [HttpGet]
    public virtual async Task<IActionResult> Create()
    {
        var path = GetAdminViewPath("Create");

        // Modal-only sections return to the index page.
        if (!ViewExists(path))
            return RedirectToAction(nameof(Index));

        var model = new T();

        await PopulateLookupsAsync(model);

        return View(path, model);
    }

    // Create record.
    [HttpPost]
    public virtual async Task<IActionResult> Create(T model)
    {
        await ValidateAsync(model, null);

        if (ModelState.IsValid)
        {
            OnCreating(model);

            DbSet.Add(model);

            if (await TrySaveAsync())
            {
                SetSuccess($"{DisplayName} created successfully.");

                return RedirectToAction(nameof(Index));
            }
        }

        return await InvalidAsync(model, "Create");
    }

    // Edit page.
    [HttpGet]
    public virtual async Task<IActionResult> Edit(int id)
    {
        var path = GetAdminViewPath("Edit");

        // Modal-only sections return to the index page.
        if (!ViewExists(path))
            return RedirectToAction(nameof(Index));

        var entity = await DbSet.FindAsync(id);

        if (entity == null)
            return NotFound();

        await PopulateLookupsAsync(entity);

        return View(path, entity);
    }

    // Update record.
    [HttpPost]
    public virtual async Task<IActionResult> Edit(int id, T model)
    {
        var existing = await DbSet.FindAsync(id);

        if (existing is null)
            return NotFound();

        model.Id = id;

        await ValidateAsync(model, id);

        if (ModelState.IsValid)
        {
            Apply(existing, model);

            if (await TrySaveAsync())
            {
                SetSuccess($"{DisplayName} updated successfully.");

                return RedirectToAction(nameof(Index));
            }
        }

        return await InvalidAsync(model, "Edit");
    }

    // Delete record.
    [HttpPost, ActionName("Delete")]
    public virtual async Task<IActionResult> DeleteConfirmed(int id)
    {
        var entity = await DbSet.FindAsync(id);

        if (entity is null)
            return NotFound();

        if (await CheckDeleteAsync(entity) is { } reason)
        {
            SetError(reason);

            return RedirectToAction(nameof(Index));
        }

        DbSet.Remove(entity);

        if (await TrySaveAsync())
            SetSuccess($"{DisplayName} deleted successfully.");
        else
            SetError($"{DisplayName} could not be deleted.");

        return RedirectToAction(nameof(Index));
    }

    // Handle failed Create/Edit submissions.
    protected virtual async Task<IActionResult> InvalidAsync(
    T model,
    string viewName)
    {
        var errors = ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => e.ErrorMessage)
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct()
            .Take(3)
            .ToList();

        SetError(errors.Count > 0
            ? "Please correct the errors: " + string.Join(" ", errors)
            : "Please correct the errors below.");

        // Explicitly use the modal when the controller requests it.
        if (UseModalForInvalid)
        {
            await PopulateLookupsAsync(model);

            ViewBag.OpenModal = true;
            ViewBag.ModalIsEdit = viewName == "Edit";
            ViewBag.FailedId = model.Id;

            var records = await GetQuery().ToListAsync();

            return View(GetAdminViewPath("Index"), records);
        }

        // Otherwise, use the separate Create/Edit page if available.
        var path = GetAdminViewPath(viewName);

        if (ViewExists(path))
        {
            await PopulateLookupsAsync(model);

            return View(path, model);
        }

        return RedirectToAction(nameof(Index));
    }

    // Check whether a Razor view exists.
    private bool ViewExists(string path)
    {
        var engine = HttpContext.RequestServices
            .GetRequiredService<ICompositeViewEngine>();

        return engine.GetView(
            executingFilePath: null,
            viewPath: path,
            isMainPage: true
        ).Success;
    }

    // Set success messages for the shared alert partials.
    private void SetSuccess(string message)
    {
        TempData["SuccessMessage"] = message;
        TempData["Success"] = message;
    }

    // Set error messages for the shared alert partials.
    private void SetError(string message)
    {
        TempData["ErrorMessage"] = message;
        TempData["Error"] = message;
    }

    // Save changes and handle database errors.
    private async Task<bool> TrySaveAsync()
    {
        try
        {
            await Context.SaveChangesAsync();

            return true;
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The record could not be saved. It may conflict with existing data."
            );

            return false;
        }
    }
}
