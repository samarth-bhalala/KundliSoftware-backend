using FluentValidation;
using KundliSoftware.DTOs;
namespace KundliSoftware.Validators;
public sealed class CreateOrderValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderValidator() { RuleFor(x=>x.ProductId).GreaterThan(0); RuleFor(x=>x.Name).NotEmpty().MaximumLength(100); RuleFor(x=>x.Gender).NotEmpty().MaximumLength(30); RuleFor(x=>x.DateOfBirth).LessThanOrEqualTo(DateOnly.FromDateTime(DateTime.UtcNow)); RuleFor(x=>x.BirthCity).NotEmpty().MaximumLength(100); RuleFor(x=>x.BirthState).NotEmpty().MaximumLength(100); RuleFor(x=>x.BirthCountry).NotEmpty().MaximumLength(100); RuleFor(x=>x.CustomerWhatsApp).NotEmpty().MaximumLength(30); RuleFor(x=>x.CustomerEmail).EmailAddress(); RuleFor(x=>x.ConsentGiven).Equal(true); }
}