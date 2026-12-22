using Blog.Domain.Entities;
using FluentValidation;

namespace Blog.Application.Categories;

public sealed class SaveCategoryRequestValidator : AbstractValidator<SaveCategoryRequest>
{
    public SaveCategoryRequestValidator()
    {
        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(name => name.Trim().Length <= Category.MaxNameLength)
            .WithMessage($"Name must be at most {Category.MaxNameLength} characters.");

        RuleFor(x => x.Description)
            .MaximumLength(Category.MaxDescriptionLength)
            .When(x => x.Description is not null);
    }
}