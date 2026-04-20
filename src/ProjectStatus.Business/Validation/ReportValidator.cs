using FluentValidation;
using ProjectStatus.Business.Dtos;

namespace ProjectStatus.Business.Validation;

public class ReportValidator : AbstractValidator<ReportDto>
{
    public ReportValidator()
    {
        RuleFor(x => x.Project).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Week).NotEmpty();

        RuleFor(x => x.Overview.ApprovedBudget).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Overview.CurrentBudget).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Overview.Overrun).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Overview.Progress).InclusiveBetween(0, 100);

        RuleFor(x => x.Sprint.Capacity).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Sprint.Estimate).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Sprint.Actual).GreaterThanOrEqualTo(0);

        RuleForEach(x => x.Epics).ChildRules(e =>
        {
            e.RuleFor(y => y.Effort).GreaterThanOrEqualTo(0);
            e.RuleFor(y => y.Actual).GreaterThanOrEqualTo(0);
            e.RuleFor(y => y.Remaining).GreaterThanOrEqualTo(0);
        });
        RuleForEach(x => x.Pbis).ChildRules(p =>
        {
            p.RuleFor(y => y.Est).GreaterThanOrEqualTo(0);
            p.RuleFor(y => y.Actual).GreaterThanOrEqualTo(0);
            p.RuleFor(y => y.Remaining).GreaterThanOrEqualTo(0);
        });
        RuleForEach(x => x.SprintTimesheet).ChildRules(t =>
        {
            t.RuleFor(y => y.Hours).GreaterThanOrEqualTo(0);
        });
    }
}
