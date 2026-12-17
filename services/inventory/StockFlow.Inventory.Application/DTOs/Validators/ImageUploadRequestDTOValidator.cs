using FluentValidation;

namespace StockFlow.Inventory.Application.DTOs.Validators;

public class ImageUploadRequestDTOValidator : AbstractValidator<ImageUploadRequestDTO>
{
    public ImageUploadRequestDTOValidator()
    {
        RuleFor(p => p.ContentType)
            .Must(type => ImageRules.AllowedContentTypes.ContainsKey(type ?? string.Empty))
            .WithMessage("Content Type must be image/jpeg, image/png or image/webp.");

        RuleFor(p => p.SizeBytes)
            .GreaterThan(0).WithMessage("Size must be greater than zero.")
            .LessThanOrEqualTo(ImageRules.MaxSizeBytes).WithMessage("Size must not exceed 2 MB.");
    }
}
