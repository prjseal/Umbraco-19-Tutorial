namespace CleanBean.Site.Constants;

/// <summary>
/// The fixed option sets the usual order form renders. The view builds its
/// selects from these and the controller checks against them, so the two
/// can't drift apart.
/// </summary>
public static class UsualOrderOptions
{
    public static readonly string[] Milk = ["Whole", "Oat", "Almond", "None"];

    public static readonly string[] Size = ["Regular", "Large"];
}
