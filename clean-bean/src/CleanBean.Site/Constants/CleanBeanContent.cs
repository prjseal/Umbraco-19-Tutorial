namespace CleanBean.Site.Constants;

/// <summary>
/// Content keys the code needs. Each one comes from that page's uSync file
/// (uSync/v19/Content), so every clone of the repository has the same keys.
/// </summary>
public static class CleanBeanContent
{
    public static readonly Guid HomePage = new("203dfdb0-112f-439b-8bbf-cd4b36bd8129");
    public static readonly Guid LoginPage = new("7eec42b4-1b77-47b7-80ff-7f345685667d");
    public static readonly Guid DashboardPage = new("573b6468-a6da-4481-8cbb-cb37bf56f7f4");
    public static readonly Guid MessagesPage = new("d5d6d38c-c0bc-4a84-87eb-1590381b26c5");
    public static readonly Guid UsualOrderPage = new("ad05a98e-9f32-4b1a-89b9-9363ed0330d3");
    public static readonly Guid PlaceOrderPage = new("0f574669-9911-4c1a-acdf-514ebeb86b20");
    public static readonly Guid ResetPasswordPage = new("3bc75e02-50fc-4c9f-8509-2f245adc2583");

    /// <summary>Member group gating the member area; role name == group name.</summary>
    public const string CustomersGroup = "Customers";

    /// <summary>The stock member type's alias. Registration creates plain Members.</summary>
    public const string MemberTypeAlias = "Member";
}
