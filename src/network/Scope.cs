using System;

namespace Lambda.Network;

public enum Scope {
  Min = 0,
  None = Min,
  Function = 1,
  Case = 2,
  Forall = 3,
  Matchin = 4,
  Max = Matchin
}

public static class ScopeExtension {
  public static string GetCode(this Scope scope) {
    return scope.ToString().ToLower();
  }
  public static Scope FromCode(string code, Scope def = Scope.Function) {
    if (!Enum.TryParse<Scope>(code, true, out Scope result)) {
      result = def;
    }
    return result;
  }
}