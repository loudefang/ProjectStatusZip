using FluentValidation;
using ProjectStatus.Business.Dtos;

namespace ProjectStatus.Business.Validation;

public class CreateReportValidator : AbstractValidator<CreateReportDto>
{
    public CreateReportValidator()
    {
        RuleFor(x => x.Project).NotEmpty().WithMessage("Project is required.");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200).WithMessage("Name is required and ≤ 200 chars.");
        RuleFor(x => x.Week).NotEmpty().WithMessage("Week is required.");
    }
}
