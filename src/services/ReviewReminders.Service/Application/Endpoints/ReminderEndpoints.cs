using PublicaPlus.ReviewReminders.Service.Domain.Reminders;
using PublicaPlus.SharedKernel.Application.Formatters;
using PublicaPlus.SharedKernel.Domain.Identity;

namespace PublicaPlus.ReviewReminders.Service.Application.Endpoints;

public static class ReminderEndpoints
{
    public static RouteGroupBuilder MapReminderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/reminders")
            .WithTags("Reminders");

        group.MapPost("/", CreateReminderAsync)
            .WithDomainInput<Reminder>()
            .WithName("CreateReminder")
            .WithSummary("Creates a new review or study reminder")
            .Produces<Reminder>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapPut("/{id:guid}", UpdateReminderAsync)
            .WithDomainInput<Reminder>()
            .WithName("UpdateReminder")
            .WithSummary("Updates an existing reminder by route identifier")
            .Produces<Reminder>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        group.MapGet("/{id:guid}", GetReminderByIdAsync)
            .WithName("GetReminderById")
            .WithSummary("Gets a reminder by identifier")
            .Produces<Reminder>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return group;
    }

    public static async Task<IResult> CreateReminderAsync(
        HttpContext httpContext,
        ReminderRepository repository,
        CancellationToken cancellationToken)
    {
        var input = httpContext.GetFormattedEntity<Reminder>();
        var reminder = Reminder.Create(
            input.StudentId,
            input.Title,
            input.Description,
            input.Type,
            input.ScheduledFor);

        await repository.AddAsync(reminder, cancellationToken);

        return EntityOutputFormatter.Created($"/api/v1/reminders/{reminder.Id}", reminder);
    }

    public static async Task<IResult> UpdateReminderAsync(
        HttpContext httpContext,
        ReminderRepository repository,
        CancellationToken cancellationToken)
    {
        var input = httpContext.GetFormattedEntity<Reminder>();
        var updated = await repository.UpdateAsync(input, cancellationToken);
        if (!updated)
        {
            return Results.NotFound();
        }

        var updatedReminder = await repository.GetByIdAsync(input.Id, cancellationToken);
        return EntityOutputFormatter.Ok(updatedReminder!);
    }

    public static async Task<IResult> GetReminderByIdAsync(
        Guid id,
        ReminderRepository repository,
        CancellationToken cancellationToken)
    {
        var reminder = await repository.GetByIdAsync(ReminderId.From(id), cancellationToken);
        return reminder is null
            ? Results.NotFound()
            : EntityOutputFormatter.Ok(reminder);
    }
}
