using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using ZadElealm.Core.Localization;

namespace ZadElealm.Apis.Localization;

/// <summary>
/// Gives every validation rule that has no text of its own an Arabic one, so a new input
/// cannot bring the framework's English messages back.
/// </summary>
public sealed class ArabicValidationMessages : IValidationMetadataProvider
{
    private static readonly string EmailDefault = new EmailAddressAttribute().ErrorMessage ?? string.Empty;
    private static readonly string PhoneDefault = new PhoneAttribute().ErrorMessage ?? string.Empty;

    public static void Use(MvcOptions options)
    {
        options.ModelMetadataDetailsProviders.Add(new ArabicValidationMessages());

        var binding = options.ModelBindingMessageProvider;
        binding.SetMissingBindRequiredValueAccessor(name => $"حقل «{name}» مطلوب");
        binding.SetMissingKeyOrValueAccessor(() => "القيمة مطلوبة");
        binding.SetMissingRequestBodyRequiredValueAccessor(() => "بيانات الطلب مطلوبة");
        binding.SetValueMustNotBeNullAccessor(_ => "القيمة مطلوبة");
        binding.SetValueIsInvalidAccessor(_ => "القيمة غير صالحة");
        binding.SetValueMustBeANumberAccessor(name => $"حقل «{name}» يجب أن يكون رقمًا");
        binding.SetNonPropertyValueMustBeANumberAccessor(() => "القيمة يجب أن تكون رقمًا");
        binding.SetAttemptedValueIsInvalidAccessor((_, name) => $"قيمة «{name}» غير صالحة");
        binding.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => "القيمة غير صالحة");
        binding.SetUnknownValueIsInvalidAccessor(name => $"قيمة «{name}» غير صالحة");
        binding.SetNonPropertyUnknownValueIsInvalidAccessor(() => "القيمة غير صالحة");
    }

    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        foreach (var rule in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
        {
            var hasOwnText = !string.IsNullOrEmpty(rule.ErrorMessage) &&
                rule.ErrorMessage != EmailDefault &&
                rule.ErrorMessage != PhoneDefault;
            if (!hasOwnText && rule.ErrorMessageResourceName == null)
                rule.ErrorMessage = Describe(rule);
        }
    }

    // {0} is the name the input declares through [Display].
    private static string Describe(ValidationAttribute rule) => rule switch
    {
        RequiredAttribute => "حقل «{0}» مطلوب",
        EmailAddressAttribute => "أدخل بريدًا إلكترونيًا صحيحًا",
        PhoneAttribute => "أدخل رقم هاتف صحيحًا",
        StringLengthAttribute { MinimumLength: > 0 } length =>
            $"حقل «{{0}}» يجب أن يكون بين {Number(length.MinimumLength)} و{Number(length.MaximumLength)} حرفًا",
        StringLengthAttribute length => $"حقل «{{0}}» يجب ألا يتجاوز {Number(length.MaximumLength)} حرفًا",
        MinLengthAttribute length => $"حقل «{{0}}» يجب ألا يقل عن {Number(length.Length)} أحرف",
        MaxLengthAttribute length => $"حقل «{{0}}» يجب ألا يتجاوز {Number(length.Length)} حرفًا",
        RangeAttribute { Maximum: int.MaxValue, Minimum: int minimum } =>
            $"قيمة «{{0}}» يجب ألا تقل عن {Number(minimum)}",
        RangeAttribute { Minimum: int minimum, Maximum: int maximum } =>
            $"قيمة «{{0}}» يجب أن تكون بين {Number(minimum)} و{Number(maximum)}",
        CompareAttribute => "القيمتان غير متطابقتين",
        _ => "قيمة «{0}» غير صالحة"
    };

    private static string Number(int value) => ArabicNumerals.Format(value);
}
