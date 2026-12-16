using System.Collections.Generic;

using Lambda.BlockEntities;

using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;

namespace Lambda.BlockEntityBehaviors;

// TODO
#pragma warning disable RCS1213

// Monitors for block replacement.
public class SealedCharcoalPit(BlockEntity blockentity) : BlockEntityBehavior
(blockentity), ICharcoalPitBehavior {
  private float _minEfficiencyMult = 1.0f;
  /// <summary>
  /// The maximum to multiply the pit efficiency by. The number of firewood logs
  /// in each stack is multiplied by min(1,0, rand(0.50, 1.0) * efficiencyMult).
  /// So using an efficiencyMult of 2.0 ensures that the stack always gets the
  /// maximum charcoal.
  /// </summary>
  private float _maxEfficiencyMult = 2.0f;
  private AssetLocation[] _sealedDecors = [];

  public override void Initialize(ICoreAPI api, JsonObject properties) {
    base.Initialize(api, properties);
    _minEfficiencyMult =
        properties["minEfficiencyMult"].AsFloat(_minEfficiencyMult);
    _maxEfficiencyMult =
        properties["maxEfficiencyMult"].AsFloat(_maxEfficiencyMult);
    _sealedDecors = properties["sealedDecors"].AsArray<AssetLocation>([]);
  }

  public EnumHandling ConvertPit(BehaviorizedCharcoalPit pit,
                                 ref float pitEfficiency) {
    int borderFaces = 0;
    int sealedBorderFaces = 0;
    HashSet<BlockPos> discoveredPiles = [];
    pit.WalkPit((BlockPos pos) => {
      (int deltaFaces, int deltaSealed) =
          GetBlockBorders(pit, pos, discoveredPiles);
      borderFaces += deltaFaces;
      sealedBorderFaces += deltaSealed;
    }, pit.IsFirewoodPile);
    float efficiencyMult =
        _minEfficiencyMult + (_maxEfficiencyMult - _minEfficiencyMult) *
                                 sealedBorderFaces / borderFaces;
    CoreSystem.GetInstance(Api).Mod.Logger.Debug(
        "Converting charcoal block at {0}. {1} out of {2} faces were sealed. " +
            "Multiplying the pit efficiency by {3}",
        Pos, sealedBorderFaces, borderFaces, efficiencyMult);
    pitEfficiency *= efficiencyMult;
    return EnumHandling.Handled;
  }

  private (int, int) GetBlockBorders(BehaviorizedCharcoalPit pit, BlockPos pos,
                                     HashSet<BlockPos> discoveredPiles) {
    int borderFaces = 0;
    int sealedBorderFaces = 0;
    foreach (BlockFacing facing in BlockFacing.ALLFACES) {
      BlockPos consider = pos.AddCopy(facing);
      if (discoveredPiles.Contains(consider)) {
        continue;
      }
      IWorldChunk chunk = Api.World.BlockAccessor.GetChunkAtBlockPos(consider);
      if (pit.IsFirewoodPile(pos, consider, facing, chunk) ||
          consider == pit.Pos) {
        discoveredPiles.Add(consider);
        continue;
      }
      ++borderFaces;
      Block decor = Api.World.BlockAccessor.GetDecor(
          consider, (int)new DecorBits(facing.Opposite));
      if (decor != null) {
        foreach (AssetLocation sealedDecor in _sealedDecors) {
          // The `needle` parameter to Match is the one that can contain a
          // wildcard.
          if (WildcardUtil.Match(sealedDecor, decor.Code)) {
            ++sealedBorderFaces;
            break;
          }
        }
      }
    }
    return (borderFaces, sealedBorderFaces);
  }
}
