// Fork addition (2026-12-17, DeepSeek ds1214): hosts one reusable card per supported game.
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;

namespace Y700Switch2V60Viiper;

public partial class NsLayoutModView : System.Windows.Controls.UserControl
{
    private readonly List<GameModCardView> cards = new();

    public IReadOnlyList<GameModCardView> GameCards => cards;
    public bool IsOperationBusy => cards.Any(card => card.IsOperationBusy);

    public NsLayoutModView()
    {
        InitializeComponent();
        foreach (GameModProfile profile in GameModProfiles.All)
        {
            var card = new GameModCardView(profile);
            cards.Add(card);
            GameCardsHost.Children.Add(card);
        }
    }
}
