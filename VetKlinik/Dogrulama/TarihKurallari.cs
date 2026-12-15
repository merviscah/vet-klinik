using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VetKlinik.Dogrulama;

// Bu iki kural sunucuda IsValid ile, tarayıcıda data-val-* öznitelikleri üzerinden
// wwwroot/js/dogrulama.js içindeki jQuery Validation adaptörleriyle çalışır.

/// <summary>Tarih bugünden ileri olamaz.</summary>
public class GelecekOlamazAttribute : ValidationAttribute, IClientModelValidator
{
    public override bool IsValid(object? value) =>
        value is not DateOnly tarih || tarih <= DateOnly.FromDateTime(DateTime.Today);

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes["data-val"] = "true";
        context.Attributes["data-val-gelecekolamaz"] = ErrorMessage ?? "Tarih gelecekte olamaz.";
    }
}

/// <summary>Tarih, formdaki başka bir tarihten sonra olmalıdır.</summary>
public class SonraOlmaliAttribute(string digerAlan) : ValidationAttribute, IClientModelValidator
{
    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        var diger = context.ObjectType.GetProperty(digerAlan)?.GetValue(context.ObjectInstance);
        return value is DateOnly tarih && diger is DateOnly once && tarih <= once
            ? new ValidationResult(ErrorMessage, [context.MemberName!])
            : ValidationResult.Success;
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes["data-val"] = "true";
        context.Attributes["data-val-sonraolmali"] = ErrorMessage ?? "Tarih daha sonra olmalı.";
        context.Attributes["data-val-sonraolmali-diger"] = digerAlan;
    }
}
