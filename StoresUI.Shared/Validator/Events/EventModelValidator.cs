using EmbeddedApiInterface.Validators;
using FluentValidation;
using StoreInterface.Models.Event;
using StoresUI.Shared.Resources;

namespace StoresUI.Shared.Validator.Events;

public class EventModelValidator : BaseValidator<EventModel>
{

    public const string LocationSelectionRequiredContextKey = "LocationSelectionRequired";

    public EventModelValidator()
    {
        //Event name must not be empty.
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage(string.Format(Strings.PleaseEnter, Strings.Name));

        //Event StartDate must not be empty if it has EndDate.
        RuleFor(x => x.StartDate)
            .NotNull()
            .When(x => x.EndDate.HasValue)
            .WithMessage(string.Format(Strings.PleaseSelect, Strings.StartDate));

        //Event EndDate must be after StartDate.
        RuleFor(x => x.EndDate)
            .Must((model, endDate) => endDate.HasValue && endDate.Value.Date >= model.StartDate!.Value.Date)
            .When(x => x.StartDate.HasValue)
            .WithMessage(Strings.EndDateAfterStartDateErrorMessage);

        //Event StartTime must not be empty if it has EndTime.
        RuleFor(x => x.StartTime)
            .NotNull()
            .When(x => x.EndTime.HasValue)
            .WithMessage(string.Format(Strings.PleaseSelect, Strings.StartTime));

        //Event EndTime must be after StartTime.
        RuleFor(x => x.EndTime)
            .Must((model, endTime) => endTime > model.StartTime)
            .When(x => x.StartTime.HasValue)
            .WithMessage(Strings.EndTimeAfterStartTimeErrorMessage);

        //Tags
        RuleFor(x => x.Tags)
            .MaximumLength(1024)
            .WithMessage(Strings.MaxLengthTagErrorMessage)
            .Must(BuiltInValidators.IsValidTagList)
            .Unless(x => string.IsNullOrEmpty(x.Tags))
            .WithMessage(Strings.EnterValidTagMessage);

        //Location
        RuleFor(x => x.Locations)
            .NotEmpty()
            .When((_, ctx) => IsLocationSelectionRequired(ctx))
            .WithMessage(string.Format(Strings.PleaseSelect, Strings.Location));
    }

    private static bool IsLocationSelectionRequired(ValidationContext<EventModel> ctx)
    {
        if (ctx.RootContextData.TryGetValue(LocationSelectionRequiredContextKey, out var value) &&
            value is bool required)
        {
            return required;
        }

        return false;
    }
}