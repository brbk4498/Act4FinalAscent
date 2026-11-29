namespace Act4Placeholder;

public sealed class LinkedShadowFool : Phase4LinkedShadow
{
    public override int BaseLinkedShadowHp => 80;
    protected override string ShadowVisualsPath => "res://scenes/creature_visuals/fool.tscn";
    protected override string StartingMoveStateId => "BUFF";
    protected override int BaseMultiDamage => 4;
    protected override int MultiHits => 3;
    protected override int BaseHeavyDamage => 10;
}
