using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Application;

/// <summary>
/// What the check of a create against the catalogue found: the plan and the template to create from, or the refusal.
/// Exactly one of the two is set.
/// </summary>
/// <param name="Plan">The plan, or <see langword="null"/> for a refusal.</param>
/// <param name="Template">The template, or <see langword="null"/> for a refusal.</param>
/// <param name="Refusal">The refusal, or <see langword="null"/> when the create may go ahead.</param>
internal sealed record UpCloudCatalogueCheck(UpCloudPlan? Plan, UpCloudTemplate? Template, PanelRefusalReason? Refusal)
{
    /// <summary>
    /// Builds the answer of a check that passed.
    /// </summary>
    /// <param name="plan">The plan.</param>
    /// <param name="template">The template.</param>
    /// <returns>The check.</returns>
    public static UpCloudCatalogueCheck Accept(UpCloudPlan plan, UpCloudTemplate template)
    {
        return new UpCloudCatalogueCheck(plan, template, null);
    }

    /// <summary>
    /// Builds the answer of a check that refused the create.
    /// </summary>
    /// <param name="reason">Why.</param>
    /// <returns>The check.</returns>
    public static UpCloudCatalogueCheck Refuse(PanelRefusalReason reason)
    {
        return new UpCloudCatalogueCheck(null, null, reason);
    }
}
