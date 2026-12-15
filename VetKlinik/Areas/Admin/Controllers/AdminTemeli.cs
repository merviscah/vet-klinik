using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Controllers;
using VetKlinik.Guvenlik;

namespace VetKlinik.Areas.Admin.Controllers;

/// <summary>Admin panelindeki bütün controller'lar bundan türer; yetki tek yerde tanımlıdır.</summary>
[Area("Admin"), Authorize(Roles = Roller.Admin)]
public abstract class AdminTemeli : TemelController;
