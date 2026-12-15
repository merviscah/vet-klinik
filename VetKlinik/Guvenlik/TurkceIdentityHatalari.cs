using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Guvenlik;

public class TurkceIdentityHatalari : IdentityErrorDescriber
{
    public override IdentityError DuplicateEmail(string email) => new() { Code = nameof(DuplicateEmail), Description = "Bu e-posta adresiyle kayıtlı bir hesap var." };
    // Kullanıcı adı = e-posta olduğundan aynı hatayı iki kez göstermemek için aynı metin döner.
    public override IdentityError DuplicateUserName(string userName) => new() { Code = nameof(DuplicateUserName), Description = "Bu e-posta adresiyle kayıtlı bir hesap var." };
    public override IdentityError InvalidEmail(string? email) => new() { Code = nameof(InvalidEmail), Description = "Geçerli bir e-posta adresi girin." };
    public override IdentityError InvalidUserName(string? userName) => new() { Code = nameof(InvalidUserName), Description = "E-posta adresinde Türkçe karakter veya boşluk kullanılamaz." };
    public override IdentityError PasswordTooShort(int length) => new() { Code = nameof(PasswordTooShort), Description = $"Şifre en az {length} karakter olmalı." };
}
