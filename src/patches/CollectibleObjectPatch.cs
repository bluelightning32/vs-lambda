using HarmonyLib;

using Vintagestory.API.Common;

namespace Lambda.Patches;

interface ICraftingBehavior {
  bool SatisfiesAsIngredient(ItemStack inputStack, IRecipeBase gridRecipe,
                             IRecipeIngredient ingredient,
                             ref EnumHandling handled);
}

#pragma warning disable IDE1006

[HarmonyPatch(typeof(CollectibleObject))]
// Changes CollectibleObject to call its behaviors in MatchesForCrafting. This
// is used for a behavior that verifies an attribute is not present.
static class CollectibleObjectPatch {
  [HarmonyPrefix]
  [HarmonyPatch("MatchesForCrafting")]
  public static bool SatisfiesAsIngredientPrefix(ref bool __result,
                                                 CollectibleObject __instance,
                                                 ItemStack inputStack,
                                                 IRecipeBase recipe,
                                                 IRecipeIngredient ingredient) {
    bool runDefault = true;
    foreach (CollectibleBehavior behavior in __instance.CollectibleBehaviors) {
      if (behavior is ICraftingBehavior craftingBehavior) {
        EnumHandling behaviorHandled = EnumHandling.PassThrough;
        bool behaviorResult = craftingBehavior.SatisfiesAsIngredient(
            inputStack, recipe, ingredient, ref behaviorHandled);
        if (behaviorHandled != EnumHandling.PassThrough) {
          if (behaviorHandled == EnumHandling.PreventSubsequent) {
            // Return true to skip the default behavior.
            return false;
          }
          __result = behaviorResult;
          if (behaviorHandled == EnumHandling.PreventDefault) {
            runDefault = false;
          }
        }
      }
    }
    return runDefault;
  }
}

#pragma warning restore IDE1006
