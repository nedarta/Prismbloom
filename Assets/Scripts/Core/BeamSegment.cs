namespace Prismbloom.Core
{
    /// <summary>One straight piece of a beam, from a cell centre to the next cell centre.</summary>
    public readonly struct BeamSegment
    {
        public readonly GridPos From;
        public readonly GridPos To;
        public readonly BeamColor Color;

        public BeamSegment(GridPos from, GridPos to, BeamColor color)
        {
            From = from;
            To = to;
            Color = color;
        }

        public override string ToString() => From + "->" + To + " " + BeamColors.ShortName(Color);
    }

    /// <summary>Final state of one bud after a solve.</summary>
    public readonly struct BudStatus
    {
        public readonly GridPos Pos;
        public readonly BeamColor Required;
        public readonly BeamColor Received;

        public BudStatus(GridPos pos, BeamColor required, BeamColor received)
        {
            Pos = pos;
            Required = required;
            Received = received;
        }

        public bool Lit => Required != BeamColor.None && Received == Required;

        public override string ToString() => Pos + " need " + BeamColors.ShortName(Required) + " got " + BeamColors.ShortName(Received);
    }
}
