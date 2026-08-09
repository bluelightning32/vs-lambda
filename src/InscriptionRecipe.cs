using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Util;

namespace Lambda;

public class PuzzleCheck : IByteSerializable {
  public string Name;
  public string Description;
  public string Check;

  public void ToBytes(BinaryWriter writer) {
    writer.Write(Name);
    writer.Write(Description);
    writer.Write(Check);
  }

  public void FromBytes(BinaryReader reader, IWorldAccessor resolver) {
    Name = reader.ReadString();
    Description = reader.ReadString();
    Check = reader.ReadString();
  }
}

public class InscriptionRecipe : RecipeBase, IByteSerializable {
  public AssetLocation Description;
  public string[] PuzzleImports = Array.Empty<string>();
  public string PuzzleType;
  public AssetLocation Label;
  // The names of the parameters. If this is empty, then all of the parameters
  // are simply called 'parameter_<location>'.
  public string[] Parameters;
  public PuzzleCheck[] PuzzleChecks;
  public float ProcessTime = 1;
  public CraftingRecipeIngredient Ingredient;

  public override IEnumerable<IRecipeIngredient>
      RecipeIngredients => [Ingredient];

  public JsonItemStack Output;

  public override IRecipeOutput RecipeOutput => Output;

  public InscriptionRecipe() {}

  // Clones the `Ingredients` and `Output` but references the remaining fields.
  // This must clone the output, because `LoadGenericRecipe` calls this, then
  // proceeds to modify the output.
  public override InscriptionRecipe Clone() {
    return new InscriptionRecipe {
      RecipeId = RecipeId,
      Ingredient = Ingredient.Clone(),
      Output = Output.Clone(),
      Name = Name,
      Enabled = Enabled,
      Description = Description,
      PuzzleImports = PuzzleImports,
      PuzzleType = PuzzleType,
      Label = Label,
      PuzzleChecks = PuzzleChecks,
      ProcessTime = ProcessTime,
    };
  }

  private static List<String> GetWildcardValues<T>(AssetLocation wildcard,
                                                   string[] allowedVariants,
                                                   string[] skipVariants,
                                                   IList<T> objects)
      where T : CollectibleObject {
    Debug.Assert(wildcard.IsWildCard);
    List<string> result = new();
    foreach (CollectibleObject o in objects) {
      if (!WildcardUtil.Match(wildcard, o.Code)) {
        continue;
      }
      string codepart = WildcardUtil.GetWildcardValue(wildcard, o.Code);
      if (allowedVariants != null && !allowedVariants.Contains(codepart)) {
        continue;
      }
      if (skipVariants != null && skipVariants.Contains(codepart)) {
        continue;
      }
      result.Add(codepart);
    }
    return result;
  }

  protected override Dictionary<string, HashSet<string>>
  GetNameToCodeMapping(IWorldAccessor world) {
    Dictionary<string, HashSet<string>> result = new();
    if (Ingredient.MatchingType == EnumRecipeMatchType.Exact) {
      return result;
    }
    List<string> values =
        Ingredient.Type == EnumItemClass.Block
            ? GetWildcardValues(Ingredient.Code, Ingredient.AllowedVariants,
                                Ingredient.SkipVariants, world.Blocks)
            : GetWildcardValues(Ingredient.Code, Ingredient.AllowedVariants,
                                Ingredient.SkipVariants, world.Items);
    result[Ingredient.Name ?? "input"] = values.ToHashSet();
    return result;
  }

  public override bool Resolve(IWorldAccessor world,
                               string sourceForErrorLogging) {
    Description ??= new AssetLocation(Name.Domain, $"recipe-{Name.Path}-desc");
    return Ingredient.Resolve(world, sourceForErrorLogging) &&
           Output.Resolve(world, sourceForErrorLogging);
  }

  public override void ToBytes(BinaryWriter writer) {
    base.ToBytes(writer);

    writer.Write(RecipeId);
    Ingredient.ToBytes(writer);
    Output.ToBytes(writer);
    writer.Write(Description.ToShortString());
    writer.WriteArray(PuzzleImports);
    writer.Write(PuzzleType);
    writer.Write(Label?.ToShortString() ?? "");
    writer.Write(PuzzleChecks.Length);
    foreach (PuzzleCheck check in PuzzleChecks) {
      check.ToBytes(writer);
    }
  }

  public override void FromBytes(BinaryReader reader, IWorldAccessor resolver) {
    base.FromBytes(reader, resolver);

    RecipeId = reader.ReadInt32();
    Ingredient = new();
    Ingredient.FromBytes(reader, resolver);
    Output = new();
    Output.FromBytes(reader, resolver.ClassRegistry);
    Output.Resolve(resolver, "FromBytes");
    Description = new AssetLocation(reader.ReadString());
    PuzzleImports = reader.ReadStringArray();
    PuzzleType = reader.ReadString();
    string label = reader.ReadString();
    if (label.Length > 0) {
      Label = new AssetLocation(label);
    } else {
      Label = null;
    }
    PuzzleChecks = new PuzzleCheck[reader.ReadInt32()];
    for (int i = 0; i < PuzzleChecks.Length; ++i) {
      PuzzleChecks[i] = new PuzzleCheck();
      PuzzleChecks[i].FromBytes(reader, resolver);
    }
  }
}
