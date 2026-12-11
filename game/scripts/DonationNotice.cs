using Godot;
using Hollowfall.Core.Donation;

namespace Hollowfall.Game;

/// <summary>
/// A small corner card with the project's support links. Not a modal: the game keeps running and the card goes away on one press.
/// The rules and storage live in Core; this only shows the card and writes the choice back.
/// </summary>
public partial class DonationNotice : CanvasLayer
{
    /// <summary>Where the notice remembers what it has shown; set by the game before the node enters the tree.</summary>
    public string StatePath { get; set; } = "";

    private Hollowfall.Core.Donation.DonationState _state = Hollowfall.Core.Donation.DonationNotice.Empty;
    private PanelContainer _card = null!;

    public override void _Ready()
    {
        Layer = 15;
        long now = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        _state = Hollowfall.Core.Donation.DonationNotice.RecordLaunch(Hollowfall.Core.Donation.DonationNotice.Load(StatePath), now);
        bool show = Hollowfall.Core.Donation.DonationNotice.ShouldShow(_state, now);
        if (show) _state = Hollowfall.Core.Donation.DonationNotice.MarkShown(_state, now);
        Hollowfall.Core.Donation.DonationNotice.TrySave(_state, StatePath);
        if (show) Build();
    }

    private void Build()
    {
        _card = new PanelContainer { Name = "DonationCard", MouseFilter = Control.MouseFilterEnum.Stop };
        _card.AnchorLeft = 1; _card.AnchorRight = 1; _card.AnchorTop = 1; _card.AnchorBottom = 1;
        _card.OffsetLeft = -340; _card.OffsetRight = -16; _card.OffsetTop = -190; _card.OffsetBottom = -16;
        AddChild(_card);

        var column = new VBoxContainer();
        _card.AddChild(column);
        column.AddChild(new Label
        {
            Text = "Enjoying Hollowfall? It's free and open source. If you'd like to help keep it going, you can support development.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        column.AddChild(new Label { Text = "The links are in the README under Support." });

        var row = new HBoxContainer();
        column.AddChild(row);
        var never = new Button { Text = "Don't show again" };
        never.Pressed += () =>
        {
            _state = Hollowfall.Core.Donation.DonationNotice.OptOut(_state);
            Hollowfall.Core.Donation.DonationNotice.TrySave(_state, StatePath);
            _card.Hide();
        };
        row.AddChild(never);
        var dismiss = new Button { Text = "Dismiss" };
        dismiss.Pressed += () => _card.Hide();
        row.AddChild(dismiss);
    }
}
