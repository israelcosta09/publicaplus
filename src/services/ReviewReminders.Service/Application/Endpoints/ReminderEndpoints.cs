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
            .WithName("CreateReminder")
            .WithSummary("Creates a new review or study reminder")
            .Produces<Reminder>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapPut("/{id:guid}", UpdateReminderAsync)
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
        HttpRequest request,
        ReminderRepository repository,
        CancellationToken cancellationToken)
    {
        var (input, errors) = await EntityInputFormatter.ReadAndValidateAsync<Reminder>(request, cancellationToken);
        if (input is null)
        {
            return Results.ValidationProblem(errors);
        }

        var studentId = input.StudentId.Value == Guid.Empty ? StudentId.New() : input.StudentId;
        var reminder = Reminder.Create(
            studentId,
            input.Title,
            input.Description,
            input.Type,
            input.ScheduledFor);

        await repository.AddAsync(reminder, cancellationToken);

        return EntityOutputFormatter.Created($"/api/v1/reminders/{reminder.Id}", reminder);
    }

    public static async Task<IResult> UpdateReminderAsync(
        Guid id,
        HttpRequest request,
        ReminderRepository repository,
        CancellationToken cancellationToken)
    {
        var (input, errors) = await EntityInputFormatter.ReadAndValidateAsync<Reminder>(request, cancellationToken);
        if (input is null)
        {
            return Results.ValidationProblem(errors);
        }

        input.Id = ReminderId.From(id);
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
