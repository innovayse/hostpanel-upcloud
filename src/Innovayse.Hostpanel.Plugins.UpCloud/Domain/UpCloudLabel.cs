namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain;

/// <summary>
/// One label of an UpCloud server, a key and a value.
/// </summary>
/// <param name="Key">The key of the label.</param>
/// <param name="Value">The value of the label; empty when it has none.</param>
public sealed record UpCloudLabel(string Key, string Value);
