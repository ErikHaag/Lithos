using Quintessential;
using Quintessential.Components;
using Quintessential.Serialization;

namespace Lithos.Components;

public class TipAdder(Identifier tipId) : IPuzzleComponent
{
    public static readonly Identifier Id = LithosMod.Instance.GetIdentifier("tip_adder");

    Identifier IComponentBase<Puzzle>.Id => Id;

    private Puzzle host = null;
    private readonly Identifier TipId = tipId;

    private static readonly Codec<IPuzzleComponent> CODEC = Codec<IPuzzleComponent>.Create(
        Codecs.ID.Seal("TipId", static (IPuzzleComponent c) => ((TipAdder)c).TipId),
        static (id) => new TipAdder(id)
    );

    internal static void Register()
    {
        Puzzle.RegisterComponent(Id, CODEC);
    }

    void IComponent<Puzzle>.OnBind(Puzzle self)
    {
        host = self;
    }

    internal void ApplyTip()
    {
        if (!LApi.RegisteredTips.TryGetValue(TipId, out Tip tip))
        {
            LithosMod.Instance.Log.Warn($"Puzzle {host.puzzleId} has unknown tip id {TipId}. (check your spelling?)");
            return;
        }
        host.puzzleTip = tip;
    }

    void IComponent<Puzzle>.OnUnbind(Puzzle self)
    {
        host = null;
    }
}
