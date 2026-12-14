using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace SinavAnaliz.Web.Altyapi;

public static class EnumUzantilari
{
    /// <summary>Enum değerinin [Display(Name = ...)] adı; yoksa kendi adı.</summary>
    public static string GetDisplayName(this Enum deger) =>
        deger.GetType().GetMember(deger.ToString()).FirstOrDefault()?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? deger.ToString();
}
