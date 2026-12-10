namespace CleanBean.Site.Constants;

/// <summary>The backoffice "Café" section (the staff inbox) and who may see it.</summary>
public static class CafeSection
{
    /// <summary>The section's alias, the same string as in App_Plugins/CleanBeanCafe/umbraco-package.json.</summary>
    public const string Alias = "CleanBean.Section.Cafe";

    /// <summary>The user group that gets the section. Admins get it too.</summary>
    public const string StaffGroupAlias = "cafeStaff";
    public const string StaffGroupName = "Café staff";
}
