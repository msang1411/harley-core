using Blog.Domain.Entities;
using FluentValidation;

namespace Blog.Application.Tags;

public sealed class SaveTagRequestValidator : AbstractValidator<SaveTagRequest>
{
    public SaveTagRequestValidator()
    {
        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(name => name.Trim().Length <= Tag.MaxNameLength)
            .WithMessage($"Name must be at most {Tag.MaxNameLength} characters.");
    }
}