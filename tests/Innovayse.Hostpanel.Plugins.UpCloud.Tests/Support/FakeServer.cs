namespace Innovayse.Hostpanel.Plugins.UpCloud.Tests.Support;

/// <summary>
/// One server the fake UpCloud holds. Every value is synthetic.
/// </summary>
internal sealed class FakeServer
{
    /// <summary>
    /// Gets the UUID of the server.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// Gets or sets the host name.
    /// </summary>
    public required string Hostname { get; set; }

    /// <summary>
    /// Gets or sets the state word the server is in.
    /// </summary>
    public string State { get; set; } = "started";

    /// <summary>
    /// Gets or sets the state word reads show while <see cref="StaleReads"/> is above zero: the state from before the
    /// last change.
    /// </summary>
    public string? PreviousState { get; set; }

    /// <summary>
    /// Gets or sets how many more reads show <see cref="PreviousState"/> and <see cref="PreviousPlan"/>.
    /// </summary>
    public int StaleReads { get; set; }

    /// <summary>
    /// Gets or sets the plan name.
    /// </summary>
    public string Plan { get; set; } = "1xCPU-2GB";

    /// <summary>
    /// Gets or sets the plan reads show while <see cref="StaleReads"/> is above zero.
    /// </summary>
    public string? PreviousPlan { get; set; }

    /// <summary>
    /// Gets or sets the zone id.
    /// </summary>
    public string Zone { get; set; } = "de-fra1";

    /// <summary>
    /// Gets or sets the number of cores.
    /// </summary>
    public int Cores { get; set; } = 1;

    /// <summary>
    /// Gets or sets the memory in MiB.
    /// </summary>
    public int MemoryMebibytes { get; set; } = 2048;

    /// <summary>
    /// Gets or sets the disk size in GiB.
    /// </summary>
    public int DiskGibibytes { get; set; } = 50;

    /// <summary>
    /// The UUID of the disk every server starts with; synthetic.
    /// </summary>
    public static readonly Guid FirstDisk = new("01d4fcd4-e446-433b-8a9c-551a1284952e");

    /// <summary>
    /// Gets the UUIDs of the disks, in order; the first carries <see cref="DiskGibibytes"/>, any other is listed empty.
    /// </summary>
    public List<Guid> DiskIds { get; } = [FirstDisk];

    /// <summary>
    /// Gets the bodies of the rebuilds the server accepted, in order.
    /// </summary>
    public List<string> Rebuilds { get; } = [];

    /// <summary>
    /// Gets or sets the public IPv4 address, from the documentation range.
    /// </summary>
    public string Ipv4 { get; set; } = "192.0.2.10";

    /// <summary>
    /// Gets or sets the public IPv6 address, from the documentation range.
    /// </summary>
    public string Ipv6 { get; set; } = "2001:db8::10";

    /// <summary>
    /// Gets the labels, key and value.
    /// </summary>
    public List<KeyValuePair<string, string>> Labels { get; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether the remote access is on.
    /// </summary>
    public bool RemoteAccessEnabled { get; set; }

    /// <summary>
    /// Gets or sets the remote access kind word.
    /// </summary>
    public string RemoteAccessType { get; set; } = "vnc";

    /// <summary>
    /// Gets or sets the remote access host.
    /// </summary>
    public string RemoteAccessHost { get; set; } = "fi-hel1.vnc.example.test";

    /// <summary>
    /// Gets or sets the remote access port, shown as text as the documentation does.
    /// </summary>
    public string RemoteAccessPort { get; set; } = "3000";

    /// <summary>
    /// Gets or sets the remote access password, which the platform shows in the details; synthetic.
    /// </summary>
    public string RemoteAccessPassword { get; set; } = "aabbccdd";

    /// <summary>
    /// Gets the stop types the server was stopped with, in order.
    /// </summary>
    public List<string> Stops { get; } = [];

    /// <summary>
    /// Reads the state word and the plan as the next read shows them, and counts the read.
    /// </summary>
    /// <returns>The state word and the plan name.</returns>
    public (string State, string Plan) Read()
    {
        if (StaleReads > 0)
        {
            StaleReads--;
            return (PreviousState ?? State, PreviousPlan ?? Plan);
        }

        return (State, Plan);
    }

    /// <summary>
    /// Changes the state and the plan, showing the old ones to the next reads.
    /// </summary>
    /// <param name="state">The new state word.</param>
    /// <param name="plan">The new plan name.</param>
    /// <param name="staleReads">How many reads show the old values.</param>
    public void Change(string state, string plan, int staleReads)
    {
        PreviousState = State;
        PreviousPlan = Plan;
        State = state;
        Plan = plan;
        StaleReads = staleReads;
    }
}
