using Vintagestory.API.Common;

namespace Lambda.BlockEntities;

public static class WalkBehaviorExtension {
  public delegate void BlockEntityBehaviorDelegate(BlockEntityBehavior behavior,
                                                   ref EnumHandling handling);

  public delegate void
  BlockEntityBehaviorDelegate<T>(BlockEntityBehavior behavior, ref T result,
                                 ref EnumHandling handling);

  /// <summary>
  /// Walk the behaviors on the block entity, and return whether the default
  /// action should be run.
  /// </summary>
  /// <param name="blockEntity">the block entity to traverse</param>
  /// <param name="initialResult">the value to initialize the result in the
  /// state</param>
  /// <param name="callBehavior">delegate to run on every behavior
  /// on the block entity (unless handled says to end the traversal
  /// early)</param> <returns>the result of the behaviors</returns>
  public static BehaviorResult<T>
  WalkBlockBehaviors<T>(this BlockEntity blockEntity, T initialResult,
                        BlockEntityBehaviorDelegate<T> callBehavior) {
    BehaviorResult<T> state = new(initialResult);
    foreach (BlockEntityBehavior behavior in blockEntity.Behaviors) {
      EnumHandling behaviorHandled = EnumHandling.PassThrough;
      T tempResult = state.Result;
      callBehavior(behavior, ref tempResult, ref behaviorHandled);
      if (behaviorHandled != EnumHandling.PassThrough) {
        state.Handled = behaviorHandled;
        state.Result = tempResult;
      }
      if (behaviorHandled == EnumHandling.PreventSubsequent) {
        return state;
      }
    }
    return state;
  }

  /// <summary>
  /// Walk the behaviors on the block entity, and return whether the default
  /// action should be run.
  /// </summary>
  /// <param name="blockEntity">the block entity to traverse</param>
  /// <param name="initialResult">the value to initialize the result in the
  /// state</param>
  /// <param name="callBehavior">delegate to run on every behavior
  /// on the block entity (unless handled says to end the traversal
  /// early)</param> <returns>true if the default behavior should be
  /// run</returns>
  public static bool
  WalkBlockBehaviors(this BlockEntity blockEntity,
                     BlockEntityBehaviorDelegate callBehavior) {
    EnumHandling handled = EnumHandling.PassThrough;
    foreach (BlockEntityBehavior behavior in blockEntity.Behaviors) {
      EnumHandling behaviorHandled = EnumHandling.PassThrough;
      callBehavior(behavior, ref behaviorHandled);
      if (behaviorHandled != EnumHandling.PassThrough) {
        handled = behaviorHandled;
      }
      if (behaviorHandled == EnumHandling.PreventSubsequent) {
        return false;
      }
    }
    return handled == EnumHandling.Handled ||
           handled == EnumHandling.PassThrough;
  }
}
