using System;
using System.Collections.Generic;

using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace Lambda.BlockEntities;

/// <summary>
/// Interface that BlockEntityCharcoalPit will call on behaviors.
/// </summary>
public interface ICharcoalPitBehavior {
  /// <summary>
  /// Converts the pit into firewood
  /// </summary>
  /// <param name="pit">the pit getting converted</param>
  /// <param name="pitEfficiency">the overall efficiency of the pit. The
  /// behavior can modify this to change the efficiency of subsequent behaviors
  /// and the default conversion.</param> <returns>controls whether subsequent
  /// behaviors and the default conversion should be called</returns>
  public EnumHandling ConvertPit(BehaviorizedCharcoalPit pit,
                                 ref float pitEfficiency) {
    return EnumHandling.PassThrough;
  }

  /// <summary>
  /// Alters the holes found in the charcoal pit
  /// </summary>
  /// <param name="pit">The entity of the pit being queried</param>
  /// <param name="holes">the holes found so far. The behavior can update this.
  /// The first behavior gets the holes found by the block entity. Subsequent
  /// behaviors get the result from the prior behavior.</param> <returns>true if
  /// subsequent behaviors should be checked.</returns>
  public bool FindHolesInPit(BehaviorizedCharcoalPit pit,
                             HashSet<BlockPos> holes) {
    return true;
  }
}

/// <summary>
/// Replacement for BlockEntityCharcoalPit that calls behaviors for the charcoal
/// pit logic.
/// </summary>
public class BehaviorizedCharcoalPit : BlockEntityCharcoalPit {
  protected override void ConvertPit() {
    float efficiency = PitEfficiency;
    bool runDefault = this.WalkBlockBehaviors(
        (BlockEntityBehavior behavior, ref EnumHandling handling) => {
          if (behavior is ICharcoalPitBehavior charcoalBehavior) {
            handling = charcoalBehavior.ConvertPit(this, ref efficiency);
          }
        });
    if (runDefault) {
      float originalEfficiency = PitEfficiency;
      PitEfficiency = efficiency;
      base.ConvertPit();
      PitEfficiency = originalEfficiency;
    }
  }

  protected override HashSet<BlockPos> FindHolesInPit() {
    HashSet<BlockPos> holes = base.FindHolesInPit();
    this.WalkBlockBehaviors(
        (BlockEntityBehavior behavior, ref EnumHandling handling) => {
          if (behavior is ICharcoalPitBehavior charcoalBehavior) {
            if (!charcoalBehavior.FindHolesInPit(this, holes)) {
              handling = EnumHandling.PreventSubsequent;
            }
          }
        });
    return holes;
  }

  public new bool WalkPit(
      Action<BlockPos> bAction,
      ActionBoolReturn<BlockPos, BlockPos, BlockFacing, IWorldChunk> nAction) {
    return base.WalkPit(bAction, nAction);
  }

  public ActionBoolReturn<BlockPos, BlockPos, BlockFacing, IWorldChunk>
      IsFirewoodPile {
    get { return defaultCheckAction; }
  }
}