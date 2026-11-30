using DocForce.Application.Features.Communities.Queries;
using DocForce.Share;
using FluentValidation;

namespace DocForce.Application.Validators.Community;

public class SearchCommunityQueryValidator : AbstractValidator<SearchCommunityQuery>
{
    public SearchCommunityQueryValidator()
    {
        RuleFor(c => c.Page)
            .GreaterThanOrEqualTo(Constants.MinPage);

        RuleFor(c => c.PageSize)
            .GreaterThanOrEqualTo(Constants.MinPageSize)
            .LessThanOrEqualTo(Constants.MaxPageSize);
    }
}
